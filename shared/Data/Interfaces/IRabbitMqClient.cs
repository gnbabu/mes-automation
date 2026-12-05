using System.Threading;
using System.Threading.Tasks;
using RabbitMQ.Client;


namespace Shared.Data.Interfaces
{

    public interface IRabbitMqClient
    {
        IConnection Connection { get; }

        /// <summary>Create a channel. Set enablesPublisherConfirms=true to turn on confirms.</summary>
        Task<IChannel> CreateChannelAsync(bool enablesPublisherConfirms = false, CancellationToken ct = default);

        // Topology helpers
        Task DeclareQueueAsync(IChannel ch, string queue,
                               bool durable = true, bool exclusive = false, bool autoDelete = false,
                               CancellationToken ct = default);

        Task DeclareExchangeAsync(IChannel ch, string exchange, string type = ExchangeType.Direct,
                                  bool durable = true, bool autoDelete = false,
                                  CancellationToken ct = default);

        Task BindQueueAsync(IChannel ch, string queue, string exchange, string routingKey,
                            CancellationToken ct = default);

        // Publish helpers
        Task PublishAsync(IChannel ch, string exchange, string routingKey,
                          ReadOnlyMemory<byte> body, BasicProperties? props = null,
                          bool mandatory = false, CancellationToken ct = default);

        Task PublishWithConfirmAsync(IChannel ch, string exchange, string routingKey,
                                     ReadOnlyMemory<byte> body, BasicProperties? props = null,
                                     bool mandatory = false, CancellationToken ct = default);

        Task HealthCheckAsync();
    }
}