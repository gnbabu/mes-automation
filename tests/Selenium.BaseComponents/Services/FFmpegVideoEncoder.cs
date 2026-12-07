using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Selenium.BaseComponents.Services
{
    public sealed class FFmpegVideoEncoder : IAsyncDisposable
    {
        private readonly Process _process;
        private readonly Task _errorReaderTask;
        private readonly StringBuilder _errorOutput = new();
        private readonly object _errorLock = new();

        private bool _completed;
        private bool _failed;
        private bool _disposed;

        public FFmpegVideoEncoder(
            string ffmpegPath,
            string outputPath,
            int frameRate)
        {
            if (!File.Exists(ffmpegPath))
            {
                throw new FileNotFoundException(
                    "FFmpeg executable was not found.",
                    ffmpegPath);
            }

            if (frameRate <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(frameRate));
            }

            Directory.CreateDirectory(
                Path.GetDirectoryName(
                    Path.GetFullPath(outputPath))!);

            var startInfo = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardError = true
            };

            startInfo.ArgumentList.Add("-y");

            startInfo.ArgumentList.Add("-hide_banner");

            startInfo.ArgumentList.Add("-loglevel");
            startInfo.ArgumentList.Add("warning");

            startInfo.ArgumentList.Add("-f");
            startInfo.ArgumentList.Add("image2pipe");

            startInfo.ArgumentList.Add("-framerate");
            startInfo.ArgumentList.Add(
                frameRate.ToString(
                    CultureInfo.InvariantCulture));

            startInfo.ArgumentList.Add("-vcodec");
            startInfo.ArgumentList.Add("mjpeg");

            startInfo.ArgumentList.Add("-i");
            startInfo.ArgumentList.Add("pipe:0");

            startInfo.ArgumentList.Add("-vf");
            startInfo.ArgumentList.Add("pad=ceil(iw/2)*2:ceil(ih/2)*2");

            startInfo.ArgumentList.Add("-c:v");
            startInfo.ArgumentList.Add("libx264");

            startInfo.ArgumentList.Add("-pix_fmt");
            startInfo.ArgumentList.Add("yuv420p");

            startInfo.ArgumentList.Add("-movflags");
            startInfo.ArgumentList.Add("+faststart");

            startInfo.ArgumentList.Add(outputPath);

            _process = Process.Start(startInfo)
                ?? throw new InvalidOperationException(
                    "Unable to start FFmpeg.");

            _errorReaderTask = ReadErrorsAsync();
        }

        private async Task ReadErrorsAsync()
        {
            try
            {
                while (true)
                {
                    var line =
                        await _process.StandardError.ReadLineAsync();

                    if (line == null)
                        break;

                    lock (_errorLock)
                    {
                        _errorOutput.AppendLine(line);

                        // Keep the most recent diagnostic output.
                        if (_errorOutput.Length > 16000)
                        {
                            _errorOutput.Remove(
                                0,
                                _errorOutput.Length - 16000);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"FFmpeg diagnostic reader failed: {ex.Message}");
            }
        }

        private string GetErrorOutput()
        {
            lock (_errorLock)
            {
                return _errorOutput.ToString();
            }
        }

        public async Task WriteFrameAsync(
            byte[] jpegFrame,
            CancellationToken cancellationToken = default)
        {
            if (_completed || _disposed)
            {
                throw new InvalidOperationException(
                    "Video encoding has already completed.");
            }

            if (_failed)
            {
                throw new InvalidOperationException(
                    "FFmpeg encoding has already failed.");
            }

            ArgumentNullException.ThrowIfNull(jpegFrame);

            if (jpegFrame.Length == 0)
                return;

            if (_process.HasExited)
            {
                _failed = true;

                await _errorReaderTask;

                throw new InvalidOperationException(
                    $"FFmpeg exited unexpectedly. " +
                    $"ExitCode={_process.ExitCode}. " +
                    $"Error={GetErrorOutput()}");
            }

            try
            {
                await _process.StandardInput.BaseStream.WriteAsync(
                    jpegFrame,
                    cancellationToken);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is ObjectDisposedException)
            {
                _failed = true;

                if (!_process.HasExited)
                {
                    try
                    {
                        await _process.WaitForExitAsync(
                            cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                }

                await _errorReaderTask;

                throw new InvalidOperationException(
                    $"FFmpeg rejected the video frame. " +
                    $"ExitCode={_process.ExitCode}. " +
                    $"Error={GetErrorOutput()}",
                    ex);
            }
        }

        public async Task CompleteAsync(
            CancellationToken cancellationToken = default)
        {
            if (_completed)
                return;

            _completed = true;

            if (_failed)
            {
                throw new InvalidOperationException(
                    "Cannot finalize video because FFmpeg failed. " +
                    GetErrorOutput());
            }

            if (!_process.HasExited)
            {
                await _process.StandardInput.BaseStream.FlushAsync(
                    cancellationToken);

                _process.StandardInput.Close();
            }

            await _process.WaitForExitAsync(cancellationToken);

            await _errorReaderTask;

            if (_process.ExitCode != 0)
            {
                _failed = true;

                throw new InvalidOperationException(
                    $"FFmpeg failed. " +
                    $"ExitCode={_process.ExitCode}. " +
                    $"Error={GetErrorOutput()}");
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            _disposed = true;

            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                }

                await _process.WaitForExitAsync();

                await _errorReaderTask;
            }
            finally
            {
                _process.Dispose();
            }
        }
    }
}