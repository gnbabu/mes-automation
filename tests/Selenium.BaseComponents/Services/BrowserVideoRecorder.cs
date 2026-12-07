using OpenQA.Selenium;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.IO;

namespace Selenium.BaseComponents.Services
{
    public sealed class BrowserVideoRecorder : IBrowserVideoRecorder
    {
        private ClientWebSocket? _webSocket;

        private readonly SemaphoreSlim _sendLock = new(1, 1);

        private int _commandId;
        private FFmpegVideoEncoder? _encoder;

        private volatile bool _encodingFailed;

        private string? _outputPath;

        private readonly SemaphoreSlim _frameLock = new(1, 1);

        private volatile bool _recording;
        private volatile bool _paused = true;

        private CancellationTokenSource? _receiveCts;
        private Task? _receiveTask;

        private const int MaxMessageBytes = 16 * 1024 * 1024;

        private bool _disposed;

        private readonly object _latestFrameLock = new();

        private byte[]? _latestSafeFrame;

        private CancellationTokenSource? _frameWriterCts;

        private Task? _frameWriterTask;

        private int _frameRate = 10;

        private long _frameGeneration;

        private async Task WriteFramesAtFixedRateAsync(
            CancellationToken cancellationToken)
        {
            var frameInterval = TimeSpan.FromSeconds(
                1.0 / _frameRate);

            using var timer = new PeriodicTimer(frameInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(
                    cancellationToken))
                {
                    if (!_recording || _encodingFailed)
                        break;

                    byte[]? frame;

                    lock (_latestFrameLock)
                    {
                        frame = _latestSafeFrame;
                    }

                    if (frame == null || _encoder == null)
                        continue;

                    await _frameLock.WaitAsync(
                        cancellationToken);

                    try
                    {
                        if (!_recording ||
                            _encodingFailed ||
                            _encoder == null)
                        {
                            break;
                        }

                        await _encoder.WriteFrameAsync(
                            frame,
                            cancellationToken);
                    }
                    finally
                    {
                        _frameLock.Release();
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Normal recording shutdown.
            }
            catch (Exception ex)
            {
                _encodingFailed = true;

                Console.WriteLine(
                    $"Video frame writer failed: {ex}");
            }
        }

        public async Task StartAsync(
            IWebDriver driver,
            string outputPath,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(driver);

            if (_recording)
                throw new InvalidOperationException(
                    "Recording is already active.");

            var settings = new SettingsReader();

            var ffmpegPath = settings.GetSetting(
                "VideoRecording:FFmpegPath");

            var frameRate = int.TryParse(
                settings.GetSetting("VideoRecording:FrameRate"),
                out var configuredRate)
                    ? configuredRate
                    : 10;

            if (frameRate < 1 || frameRate > 30)
            {
                throw new InvalidOperationException(
                    "VideoRecording:FrameRate must be between 1 and 30.");
            }

            _frameRate = frameRate;

            if (string.IsNullOrWhiteSpace(ffmpegPath))
                throw new InvalidOperationException(
                    "VideoRecording:FFmpegPath is missing.");

            _outputPath = Path.GetFullPath(outputPath);

            _encoder = new FFmpegVideoEncoder(
                ffmpegPath,
                _outputPath,
                frameRate);

            try
            {
                await ConnectDevToolsAsync(
                    driver,
                    cancellationToken);

                _receiveCts = new CancellationTokenSource();

                _encodingFailed = false;

                lock (_latestFrameLock)
                {
                    _latestSafeFrame = null;
                }

                _recording = true;
                _paused = true;

                _frameWriterCts = new CancellationTokenSource();

                _frameWriterTask = WriteFramesAtFixedRateAsync(
                    _frameWriterCts.Token);

                _receiveTask = ReceiveFramesAsync(
                    _receiveCts.Token);

                await SendCommandAsync(
                    "Page.startScreencast",
                    new
                    {
                        format = "jpeg",
                        quality = 75,
                        everyNthFrame = 1
                    },
                    cancellationToken);
            }
            catch
            {
                _recording = false;
                _paused = true;

                _frameWriterCts?.Cancel();

                if (_frameWriterTask != null)
                {
                    try
                    {
                        await _frameWriterTask;
                    }
                    catch
                    {
                        // Preserve the original initialization error.
                    }
                }

                _frameWriterCts?.Dispose();
                _frameWriterCts = null;
                _frameWriterTask = null;


                _receiveCts?.Cancel();

                _webSocket?.Dispose();
                _webSocket = null;

                if (_receiveTask != null)
                {
                    try
                    {
                        await _receiveTask;
                    }
                    catch
                    {
                        // Preserve original initialization error.
                    }
                }

                _receiveCts?.Dispose();
                _receiveCts = null;
                _receiveTask = null;

                if (_encoder != null)
                {
                    try
                    {
                        await _encoder.DisposeAsync();
                    }
                    catch
                    {
                        // Preserve original initialization error.
                    }

                    _encoder = null;
                }

                throw;
            }
        }

        private static async Task<Uri> GetDevToolsWebSocketUrlAsync(
            IWebDriver driver,
            CancellationToken cancellationToken)
        {
            if (driver is not IHasCapabilities capabilityDriver)
            {
                throw new NotSupportedException(
                    "WebDriver does not expose browser capabilities.");
            }

            var chromeOptions = capabilityDriver.Capabilities
                .GetCapability("goog:chromeOptions");

            if (chromeOptions == null)
            {
                chromeOptions = capabilityDriver.Capabilities
                    .GetCapability("ms:edgeOptions");
            }

            if (chromeOptions == null)
            {
                throw new InvalidOperationException(
                    "Chrome/Edge debugging capabilities are unavailable.");
            }

            using var optionsDocument = JsonDocument.Parse(
                JsonSerializer.Serialize(chromeOptions));

            if (!optionsDocument.RootElement.TryGetProperty(
                    "debuggerAddress",
                    out var addressElement))
            {
                throw new InvalidOperationException(
                    "Browser debuggerAddress was not returned.");
            }

            var debuggerAddress = addressElement.GetString();

            if (string.IsNullOrWhiteSpace(debuggerAddress))
            {
                throw new InvalidOperationException(
                    "Browser debugging address is empty.");
            }

            var address = new Uri($"http://{debuggerAddress}");

            if (!IsLoopbackHost(address.Host))
            {
                throw new InvalidOperationException(
                    $"Only loopback DevTools connections are allowed. Host={address.Host}");
            }

            using var httpClient = new HttpClient();

            using var response = await httpClient.GetAsync(
                new Uri(address, "/json/list"),
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(
                cancellationToken);

            using var document = JsonDocument.Parse(json);

            foreach (var target in document.RootElement.EnumerateArray())
            {
                if (!target.TryGetProperty("type", out var type) ||
                    type.GetString() != "page")
                {
                    continue;
                }

                if (!target.TryGetProperty(
                        "webSocketDebuggerUrl",
                        out var socketUrl))
                {
                    continue;
                }

                var url = socketUrl.GetString();

                if (!string.IsNullOrWhiteSpace(url))
                {
                    var uri = new Uri(url);

                    if (uri.Scheme != "ws" ||
                        !IsLoopbackHost(uri.Host) ||
                        uri.Port != address.Port)
                    {
                        throw new InvalidOperationException(
                            "Unexpected DevTools WebSocket endpoint.");
                    }

                    return uri;
                }
            }

            throw new InvalidOperationException(
                "No browser page target was found.");
        }

        private static bool IsLoopbackHost(string host)
        {
            if (string.Equals(
                host,
                "localhost",
                StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return System.Net.IPAddress.TryParse(
                host,
                out var ipAddress)
                && System.Net.IPAddress.IsLoopback(ipAddress);
        }

        private async Task ConnectDevToolsAsync(
            IWebDriver driver,
            CancellationToken cancellationToken)
        {
            var webSocketUrl =
                await GetDevToolsWebSocketUrlAsync(
                    driver,
                    cancellationToken);

            _webSocket = new ClientWebSocket();

            await _webSocket.ConnectAsync(
                webSocketUrl,
                cancellationToken);
        }

        private async Task SendCommandAsync(
    string method,
    object? parameters = null,
    CancellationToken cancellationToken = default)
        {
            if (_webSocket?.State != WebSocketState.Open)
            {
                throw new InvalidOperationException(
                    "DevTools WebSocket is not connected.");
            }

            var command = new
            {
                id = Interlocked.Increment(ref _commandId),
                method,
                @params = parameters ?? new { }
            };

            var json = JsonSerializer.Serialize(command);

            var bytes = Encoding.UTF8.GetBytes(json);

            await _sendLock.WaitAsync(cancellationToken);

            try
            {
                await _webSocket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    cancellationToken);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public void Pause()
        {
            lock (_latestFrameLock)
            {
                _paused = true;
                _frameGeneration++;
            }
        }

        public void Resume()
        {
            lock (_latestFrameLock)
            {
                if (_recording)
                {
                    _frameGeneration++;
                    _paused = false;
                }
            }
        }

        private async Task ProcessFrameAsync(
            JsonElement parameters,
            CancellationToken cancellationToken)
        {
            if (!parameters.TryGetProperty(
                "sessionId",
                out var sessionIdElement))
            {
                return;
            }

            var sessionId = sessionIdElement.GetInt32();

            try
            {
                if (!_recording || _paused || _encoder == null || _encodingFailed)
                    return;

                if (!parameters.TryGetProperty(
                    "data",
                    out var dataElement))
                {
                    return;
                }

                var imageData = dataElement.GetString();

                if (string.IsNullOrWhiteSpace(imageData))
                    return;

                var frame = Convert.FromBase64String(imageData);

                lock (_latestFrameLock)
                {
                    if (_recording &&
                        !_paused &&
                        !_encodingFailed)
                    {
                        _latestSafeFrame = frame;
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Recording is stopping.
            }
            catch (Exception ex)
            {
                if (!_encodingFailed)
                {
                    _encodingFailed = true;

                    Console.WriteLine(
                        $"Video encoding failed: {ex}");
                }
            }
            finally
            {
                /*
                 * Acknowledge every frame, including frames
                 * discarded while recording is paused.
                 */
                if (_webSocket?.State == WebSocketState.Open)
                {
                    try
                    {
                        await SendCommandAsync(
                            "Page.screencastFrameAck",
                            new { sessionId },
                            cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            $"CDP frame acknowledgment failed: {ex.Message}");
                    }
                }
            }
        }

        private async Task ReceiveFramesAsync(
            CancellationToken cancellationToken)
        {
            var buffer = new byte[64 * 1024];

            try
            {
                while (!cancellationToken.IsCancellationRequested &&
                       _webSocket?.State == WebSocketState.Open)
                {
                    using var messageStream = new MemoryStream();

                    WebSocketReceiveResult result;

                    do
                    {
                        result = await _webSocket.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            cancellationToken);

                        if (result.MessageType == WebSocketMessageType.Close)
                            return;

                        if (messageStream.Length + result.Count >
                            MaxMessageBytes)
                        {
                            throw new InvalidOperationException(
                                "CDP message exceeds maximum allowed size.");
                        }

                        messageStream.Write(
                            buffer,
                            0,
                            result.Count);

                    } while (!result.EndOfMessage);

                    if (result.MessageType != WebSocketMessageType.Text)
                        continue;

                    messageStream.Position = 0;

                    using var document = await JsonDocument.ParseAsync(
                        messageStream,
                        cancellationToken: cancellationToken);

                    var root = document.RootElement;

                    if (!root.TryGetProperty("method", out var method))
                        continue;

                    if (method.GetString() != "Page.screencastFrame")
                        continue;

                    if (!root.TryGetProperty("params", out var parameters))
                        continue;

                    await ProcessFrameAsync(
                        parameters,
                        cancellationToken);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Normal recording shutdown.
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"CDP receive loop failed: {ex}");
            }
        }

        public async Task<string?> StopAsync(CancellationToken cancellationToken = default)
        {
            if (!_recording)
                return null;

            _paused = true;
            _recording = false;

            try
            {
                if (_webSocket?.State == WebSocketState.Open)
                {
                    await SendCommandAsync(
                        "Page.stopScreencast",
                        new { },
                        cancellationToken);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Unable to stop CDP screencast: {ex.Message}");
            }
            finally
            {
                _receiveCts?.Cancel();

                _webSocket?.Dispose();
                _webSocket = null;

                if (_receiveTask != null)
                {
                    try
                    {
                        await _receiveTask;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            $"CDP receive task stopped with error: {ex.Message}");
                    }
                }

                _receiveCts?.Dispose();
                _receiveCts = null;
                _receiveTask = null;
            }

            _frameWriterCts?.Cancel();

            if (_frameWriterTask != null)
            {
                try
                {
                    await _frameWriterTask;
                }
                catch (OperationCanceledException)
                {
                    // Normal shutdown.
                }
            }

            _frameWriterCts?.Dispose();
            _frameWriterCts = null;
            _frameWriterTask = null;

            await _frameLock.WaitAsync(cancellationToken);

            try
            {
                if (_encoder != null)
                {
                    try
                    {
                        if (_encodingFailed)
                        {
                            throw new InvalidOperationException(
                                "Video recording failed during frame encoding.");
                        }

                        await _encoder.CompleteAsync(
                            cancellationToken);
                    }
                    finally
                    {
                        await _encoder.DisposeAsync();
                        _encoder = null;
                    }
                }
            }
            finally
            {
                _frameLock.Release();
            }

            return _outputPath;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            _disposed = true;

            try
            {
                if (_recording)
                {
                    await StopAsync();
                }
            }
            finally
            {
                _receiveCts?.Cancel();

                _webSocket?.Dispose();
                _webSocket = null;

                if (_receiveTask != null)
                {
                    try
                    {
                        await _receiveTask;
                    }
                    catch
                    {
                        // Best-effort cleanup.
                    }
                }

                _receiveCts?.Dispose();
                _receiveCts = null;
                _receiveTask = null;

                if (_encoder != null)
                {
                    await _encoder.DisposeAsync();
                    _encoder = null;
                }

                _sendLock.Dispose();
                _frameWriterCts?.Cancel();

                if (_frameWriterTask != null)
                {
                    try
                    {
                        await _frameWriterTask;
                    }
                    catch
                    {
                        // Best-effort cleanup.
                    }
                }

                _frameWriterCts?.Dispose();
                _frameWriterCts = null;
                _frameWriterTask = null;

                lock (_latestFrameLock)
                {
                    _latestSafeFrame = null;
                }
                _frameLock.Dispose();
            }
        }
    }
}