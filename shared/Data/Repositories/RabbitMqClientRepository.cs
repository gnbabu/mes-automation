using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Data.Interfaces;
using Shared.Options;


namespace Shared.Data.Repositories
{
    /// <summary>
    /// RabbitMQ client wrapper for v7 API:
    /// - Async connection & channel creation (TAP).
    /// - Publisher confirms enabled via CreateChannelOptions.
    /// - Correct v7 signatures for Queue/Exchange declare (passive before token).
    /// - Publish via generic BasicPublishAsync<TProperties> with ReadOnlyMemory<byte>.
    /// </summary>
    public sealed class RabbitMqClientRepository : IRabbitMqClient, IDisposable, IAsyncDisposable
    {
        private readonly ILogger<RabbitMqClientRepository> _logger;
        private readonly RabbitMqOptions _options;
        private IConnection? _connection;
        private readonly ISecretsManagerHelper _secrets;

        public RabbitMqClientRepository(
            IOptions<RabbitMqOptions> options,
            ISecretsManagerHelper secrets,
            ILogger<RabbitMqClientRepository> logger)
        {
            _logger = logger;
            _options = options.Value;
            _secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
        }

        public IConnection? Connection => _connection;

        private async Task<IConnection> GetConnectionAsync(
            CancellationToken cancellationToken = default)
        {
            if (_connection?.IsOpen == true)
            {
                return _connection;
            }

            _connection = await CreateConnectionAsync(
                _options,
                _secrets,
                cancellationToken);

            return _connection;
        }

        /// <summary>
        /// Create a channel. Set <paramref name="enablesPublisherConfirms"/> to true to enable publisher confirms
        /// and built-in confirmation tracking on the channel.
        /// </summary>
        public async Task<IChannel> CreateChannelAsync(
            bool enablesPublisherConfirms = false,
            CancellationToken ct = default)
        {
            // v7: CreateChannelOptions requires explicit booleans; no parameterless ctor.
            var options = enablesPublisherConfirms
                ? new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true)
                : new CreateChannelOptions(
                    publisherConfirmationsEnabled: false,
                    publisherConfirmationTrackingEnabled: false);

            var connection = await GetConnectionAsync(ct);

            return await connection.CreateChannelAsync(
                options,
                ct);
        }

        /// <summary>
        /// Declare a queue using v7 signature where 'passive' precedes the CancellationToken.
        /// </summary>
        public async Task DeclareQueueAsync(
            IChannel ch,
            string queue,
            bool durable = true,
            bool exclusive = false,
            bool autoDelete = false,
            CancellationToken ct = default)
        {
            // Signature: QueueDeclareAsync(channel, name, durable, exclusive, autoDelete, args, passive, ct)
            await ch.QueueDeclareAsync(queue, durable, exclusive, autoDelete,
                                       arguments: null,
                                       passive: false,
                                       noWait: false,
                                       ct);
        }

        /// <summary>
        /// Declare an exchange using v7 signature where 'passive' precedes the CancellationToken.
        /// </summary>
        public async Task DeclareExchangeAsync(
            IChannel ch,
            string exchange,
            string type = ExchangeType.Direct,
            bool durable = true,
            bool autoDelete = false,
            CancellationToken ct = default)
        {
            // Signature: ExchangeDeclareAsync(channel, name, type, durable, autoDelete, args, passive, ct)
            await ch.ExchangeDeclareAsync(exchange, type, durable, autoDelete,
                                          arguments: null,
                                          passive: false,
                                          noWait: false,
                                          ct);
        }

        /// <summary>
        /// Bind a queue to an exchange with routing key.
        /// </summary>
        public async Task BindQueueAsync(
            IChannel ch,
            string queue,
            string exchange,
            string routingKey,
            CancellationToken ct = default)
        {
            // Signature: QueueBindAsync(channel, queue, exchange, routingKey, args, ct)
            await ch.QueueBindAsync(queue, exchange, routingKey, arguments: null, noWait: false, ct);
        }

        /// <summary>
        /// Publish without confirms.
        /// </summary>
        public async Task PublishAsync(
            IChannel ch,
            string exchange,
            string routingKey,
            ReadOnlyMemory<byte> body,
            BasicProperties? props = null,
            bool mandatory = false,
            CancellationToken ct = default)
        {
            // v7: BasicProperties created via 'new'; implements required interfaces for generic publish.
            props ??= new BasicProperties();

            // Generic overload: BasicPublishAsync<TProperties>(exchange, routingKey, mandatory, basicProperties, body, ct)
            await ch.BasicPublishAsync(exchange, routingKey, mandatory, props, body, ct);
        }

        /// <summary>
        /// Publish with confirms — channel must be created with confirms enabled (<see cref="CreateChannelAsync"/>).
        /// When publisher confirmation tracking is enabled, the client throws on nack/mandatory return.
        /// </summary>
        public async Task PublishWithConfirmAsync(
            IChannel ch,
            string exchange,
            string routingKey,
            ReadOnlyMemory<byte> body,
            BasicProperties? props = null,
            bool mandatory = false,
            CancellationToken ct = default)
        {
            props ??= new BasicProperties();

            await ch.BasicPublishAsync(exchange, routingKey, mandatory, props, body, ct);
        }

        /// <summary>
        /// Create a long-lived connection per host (recommended), using async v7 API.
        /// </summary>
        private static async Task<IConnection> CreateConnectionAsync(
            RabbitMqOptions opts,
            ISecretsManagerHelper secrets,
            CancellationToken cancellationToken = default)
        {

            if (opts is null) throw new ArgumentNullException(nameof(opts));

            if (string.IsNullOrWhiteSpace(opts.HostName))
                throw new ArgumentException("RabbitMQ HostName is required when not using Uri.", nameof(opts.HostName));

            if (string.IsNullOrWhiteSpace(opts.UserName))
                throw new ArgumentException("RabbitMQ UserName is required when not using Uri.", nameof(opts.UserName));

            if (string.IsNullOrWhiteSpace(opts.Password))
                throw new ArgumentException("RabbitMQ Password is required when not using Uri.", nameof(opts.Password));

            string rmqUser;
            string rmqPass;
            if (opts.SecretsEnabled)
            {
                rmqUser = await secrets.GetValueAsync(opts.UserName, cancellationToken);
                rmqPass = await secrets.GetValueAsync(opts.Password, cancellationToken);

            }
            else
            {
                rmqUser = opts.UserName;
                rmqPass = opts.Password;
            }

            var factory = new ConnectionFactory
            {
                // Core recovery & heartbeat
                AutomaticRecoveryEnabled = opts.AutomaticRecoveryEnabled,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(
                    opts.NetworkRecoveryIntervalSeconds > 0 ? opts.NetworkRecoveryIntervalSeconds : 10),
                TopologyRecoveryEnabled = opts.TopologyRecoveryEnabled,
                RequestedHeartbeat = TimeSpan.FromSeconds(
                    opts.RequestedHeartbeatSeconds > 0 ? opts.RequestedHeartbeatSeconds : 60),

                // Connection identification
                ClientProvidedName = string.IsNullOrWhiteSpace(opts.ClientProvidedName)
                    ? "si-mq-worker" // sensible default if you want
                    : opts.ClientProvidedName,

                // Discrete connection pieces (NO Uri usage)
                HostName = opts.HostName,
                Port = (opts.Port is > 0 ? opts.Port : (opts.Tls.Enabled ? 5671 : 5672)),
                VirtualHost = string.IsNullOrWhiteSpace(opts.VirtualHost) ? "/" : opts.VirtualHost,
                UserName = rmqUser,
                Password = rmqPass
            };

            // TLS / amqps
            if (opts.Tls.Enabled)
            {
                factory.Ssl = new SslOption
                {
                    Enabled = true,
                    // Prefer Tls12+; set Tls13 if broker supports it
                    Version = System.Security.Authentication.SslProtocols.Tls12,
                    ServerName = !string.IsNullOrWhiteSpace(opts.Tls.ServerName)
                        ? opts.Tls.ServerName
                        : opts.HostName,
                    CheckCertificateRevocation = opts.Tls.CheckCertificateRevocation
                };

                // Optional client certificate
                if (!string.IsNullOrWhiteSpace(opts.Tls.CertPath))
                {
                    factory.Ssl.CertPath = opts.Tls.CertPath;
                    factory.Ssl.CertPassphrase = opts.Tls.CertPassphrase;
                }

                // Optional policy relaxation (use sparingly; tighten in prod)
                factory.Ssl.AcceptablePolicyErrors = opts.Tls.AcceptablePolicyErrors;
            }

            // Create connection
            return await factory.CreateConnectionAsync(cancellationToken);
        }

        // ---------- Disposal ----------
        // v7 exposes Close/Abort via IConnectionExtensions (async). Avoid Close().
        public void Dispose()
        {
            try
            {
                _connection?.CloseAsync(TimeSpan.FromSeconds(5))
                    .GetAwaiter()
                    .GetResult();
            }
            catch
            {
                _connection?.AbortAsync()
                    .GetAwaiter()
                    .GetResult();
            }

            _connection?.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            if (_connection is null)
                return;

            try
            {
                await _connection.CloseAsync(TimeSpan.FromSeconds(5));
            }
            catch
            {
                await _connection.AbortAsync();
            }

            await _connection.DisposeAsync();
        }

        public async Task HealthCheckAsync()
        {
            var connection =
                await GetConnectionAsync();

            await using var channel =
                await connection.CreateChannelAsync();

            await DeclareExchangeAsync(
                channel,
                _options.Exchange,
                ExchangeType.Topic);

            if (!string.IsNullOrWhiteSpace(_options.AutomationRoutingKey))
            {
                await DeclareQueueAsync(
                    channel,
                    _options.AutomationRoutingKey);

                await BindQueueAsync(
                    channel,
                    _options.AutomationRoutingKey,
                    _options.Exchange,
                    _options.AutomationRoutingKey);
            }
        }
    }
}