using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System.Text.Json;

namespace Shared.Common
{
    public static class RabbitMQConsumer
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

        /// <summary>
        /// Retrieves a single metadata message from the queue.
        /// Returns null if the queue is empty.
        /// </summary>
        public static async Task<MqIngestMetadata?> RetrieveMetadataAsync(
            IRabbitMqClient client,
            string exchange,
            string routingKey,
            CancellationToken ct = default)
        {
            // 1) Create a channel (no confirms needed for consumers)
            await using var ch = await client.CreateChannelAsync(ct: ct);

            // 2) Ensure topology (idempotent) – same pattern as publisher
            await client.DeclareExchangeAsync(
                ch,
                exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                ct);

            var queueName = routingKey; // same convention as publisher
            await client.DeclareQueueAsync(
                ch,
                queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                ct);

            await client.BindQueueAsync(
                ch,
                queueName,
                exchange,
                routingKey,
                ct);

            // 3) Retrieve ONE message
            var result = await ch.BasicGetAsync(
                queue: queueName,
                autoAck: false,
                cancellationToken: ct);

            // 4) Queue empty
            if (result is null)
                return null;

            try
            {
                // 5) Deserialize body
                var meta = JsonSerializer.Deserialize<MqIngestMetadata>(
                    result.Body.Span,
                    JsonOpts);

                if (meta is null)
                    throw new InvalidOperationException("Failed to deserialize MqIngestMetadata.");

                // 6) Ack message
                await ch.BasicAckAsync(
                    deliveryTag: result.DeliveryTag,
                    multiple: false,
                    cancellationToken: ct);

                return meta;
            }
            catch
            {
                // 7) On failure, requeue message
                await ch.BasicNackAsync(
                    deliveryTag: result.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: ct);

                throw;
            }
        }

        public static async Task StartMetadataConsumerAsync(
                    IRabbitMqClient client,
                    string exchange,
                    string routingKey,
                    ushort prefetchCount,
                    Func<MqIngestMetadata, CancellationToken, Task> onMessageAsync,
                    CancellationToken ct)
        {
            // ✅ v7-correct channel creation
            var channel = await client.CreateChannelAsync(
                enablesPublisherConfirms: false,
                ct: ct);

            // ✅ Dispose channel on shutdown → unacked messages requeued
            ct.Register(() =>
            {
                try { channel.Dispose(); }
                catch { }
            });

            // Topology (once)
            await client.DeclareExchangeAsync(
                channel,
                exchange,
                ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                ct);

            var queueName = routingKey;

            await client.DeclareQueueAsync(
                channel,
                queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                ct);

            await client.BindQueueAsync(
                channel,
                queueName,
                exchange,
                routingKey,
                ct);

            // ✅ Prefetch (backpressure)
            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: prefetchCount,
                global: false,
                cancellationToken: ct);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (_, ea) =>
            {
                try
                {
                    var meta = JsonSerializer.Deserialize<MqIngestMetadata>(
                        ea.Body.Span,
                        JsonOpts)
                        ?? throw new InvalidOperationException(
                            "Failed to deserialize MqIngestMetadata.");

                    await onMessageAsync(meta, ct);

                    await channel.BasicAckAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        cancellationToken: ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    // Graceful shutdown → requeue
                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        CancellationToken.None);
                }
                catch
                {
                    // Processing failure → requeue
                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        ct);
                }
            };

            // ✅ THIS IS THE KEY LINE (v7)
            await channel.BasicConsumeAsync(
                queue: queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: ct);
        }

        public static async Task<T?> RetrieveMetadataAsync<T>(
                IRabbitMqClient client,
                string exchange,
                string routingKey,
                JsonSerializerOptions? jsonOptions = null,
                CancellationToken ct = default)
                where T : class
        {
            // 1) Create a channel
            await using var ch = await client.CreateChannelAsync(ct: ct);

            // 2) Ensure topology (idempotent)
            await client.DeclareExchangeAsync(ch, exchange,
                type: ExchangeType.Topic, durable: true, autoDelete: false, ct);

            var queueName = routingKey;
            await client.DeclareQueueAsync(ch, queueName,
                durable: true, exclusive: false, autoDelete: false, ct);

            await client.BindQueueAsync(ch, queueName, exchange, routingKey, ct);

            // 3) Retrieve ONE message
            var result = await ch.BasicGetAsync(queueName, autoAck: false, cancellationToken: ct);

            if (result is null)
                return null;

            try
            {
                // 4) Deserialize body to T
                var opts = jsonOptions ?? JsonOpts;
                var payload = JsonSerializer.Deserialize<T>(result.Body.Span, opts);

                if (payload is null)
                    throw new InvalidOperationException($"Failed to deserialize message to {typeof(T).Name}.");

                // 5) Ack message
                await ch.BasicAckAsync(result.DeliveryTag, multiple: false, cancellationToken: ct);

                return payload;
            }
            catch
            {
                // 6) Nack + requeue on failure (or set requeue:false if poison)
                await ch.BasicNackAsync(result.DeliveryTag, multiple: false, requeue: true, cancellationToken: ct);
                throw;
            }
        }

        public static async Task StartConsumerAsync<T>(
            IRabbitMqClient client,
            string exchange,
            string routingKey,
            ushort prefetchCount,
            Func<T, CancellationToken, Task> onMessageAsync,
            CancellationToken ct)
            where T : class
        {
            var channel = await client.CreateChannelAsync(
                enablesPublisherConfirms: false,
                ct: ct);

            ct.Register(() =>
            {
                try
                {
                    channel.Dispose();
                }
                catch
                {
                }
            });

            await client.DeclareExchangeAsync(
                channel,
                exchange,
                ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                ct);

            var queueName = routingKey;

            await client.DeclareQueueAsync(
                channel,
                queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                ct);

            await client.BindQueueAsync(
                channel,
                queueName,
                exchange,
                routingKey,
                ct);

            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: prefetchCount,
                global: false,
                cancellationToken: ct);

            var consumer =
                new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (_, ea) =>
            {
                try
                {
                    var payload =
                        JsonSerializer.Deserialize<T>(
                            ea.Body.Span,
                            JsonOpts)
                        ?? throw new InvalidOperationException(
                            $"Failed to deserialize {typeof(T).Name}");

                    await onMessageAsync(payload, ct);

                    await channel.BasicAckAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        cancellationToken: ct);
                }
                catch (OperationCanceledException)
                    when (ct.IsCancellationRequested)
                {
                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        CancellationToken.None);
                }
                catch
                {
                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        ct);
                }
            };

            await channel.BasicConsumeAsync(
                queue: queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: ct);
        }

    }
}