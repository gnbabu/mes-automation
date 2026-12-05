using RabbitMQ.Client;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System.Text;
using System.Text.Json;

namespace Shared.Common
{
    public static class RabbitMQPublisher // name as you like
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        /// <summary>
        /// Publishes a metadata-only message with publisher confirms enabled.
        /// </summary>
        public static async Task PublishMetadataAsync(
            IRabbitMqClient client,
            string exchange,
            string routingKey,
            MqIngestMetadata meta,
            CancellationToken ct = default)
        {
            // 1) Create a channel with confirms
            await using var ch = await client.CreateChannelAsync(enablesPublisherConfirms: true, ct);

            // 2) Ensure topology (idempotent)
            await client.DeclareExchangeAsync(ch, exchange, type: ExchangeType.Topic, durable: true, autoDelete: false, ct);
            var queueName = routingKey; // or a configured queue
            await client.DeclareQueueAsync(ch, queueName, durable: true, exclusive: false, autoDelete: false, ct);
            await client.BindQueueAsync(ch, queueName, exchange, routingKey, ct);

            // 3) Build metadata-only body
            var bodyBytes = JsonSerializer.SerializeToUtf8Bytes(meta, JsonOpts);
            var epochSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            // 4) Basic properties (v7 BasicProperties)
            var props = new BasicProperties
            {
                MessageId = meta.MessageId.ToString(),
                CorrelationId = meta.CorrelationId?.ToString(),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent, // 2 = persistent
                Type = "message_ingested",               // event type (free-form)
                Timestamp = new AmqpTimestamp(epochSeconds),
                Headers = new Dictionary<string, object?>
                {
                    ["x-source-system"] = meta.SourceSystem,
                    ["x-source-file"] = meta.SourceFile,
                    ["x-s3-bucket"] = meta.Bucket,
                    ["x-s3-key"] = meta.Key,
                    ["x-s3-version-id"] = meta.VersionId,
                    ["x-content-sha256"] = meta.Sha256,
                    ["x-content-type"] = meta.ContentType,
                    ["x-size-bytes"] = meta.SizeBytes
                }
            };

            // 5) Publish with confirms; throws if nacked (tracking is enabled by the channel)
            await client.PublishWithConfirmAsync(
                ch,
                exchange: exchange,
                routingKey: routingKey,
                body: bodyBytes,
                props: props,
                mandatory: false,
                ct: ct);
        }

        public static async Task PublishEndDateMetadataAsync(
            IRabbitMqClient client,
            string exchange,      // "provider.main.ex"
            string routingKey,    // "provider.register"
            EndDateMQMetadata meta,
            CancellationToken ct = default)
        {
            await using var ch =
                await client.CreateChannelAsync(enablesPublisherConfirms: true, ct);

            var bodyBytes = JsonSerializer.SerializeToUtf8Bytes(meta, JsonOpts);
            var epochSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var props = new BasicProperties
            {
                MessageId = meta.registrationId.ToString(),
                CorrelationId = meta.providerregistrationloadId?.ToString(),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Type = "message_ingested",
                Timestamp = new AmqpTimestamp(epochSeconds),
                Headers = new Dictionary<string, object?>
                {
                    ["x-registrationId"] = meta.registrationId,
                    ["x-providerregistrationloadId"] = meta.providerregistrationloadId
                }
            };

            await client.PublishWithConfirmAsync(
                ch,
                exchange: exchange,
                routingKey: routingKey,
                body: bodyBytes,
                props: props,
                mandatory: true,   // detect unroutable messages
                ct: ct);
        }

        public static async Task PublishExecutionQueuedAsync(
            IRabbitMqClient client,
            string exchange,
            string routingKey,
            ExecutionQueuedMessage message,
            CancellationToken ct = default)
        {
            await using var ch =
                await client.CreateChannelAsync(
                    enablesPublisherConfirms: true,
                    ct);

            var bodyBytes =
                JsonSerializer.SerializeToUtf8Bytes(
                    message,
                    JsonOpts);

            var epochSeconds =
                DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var props = new BasicProperties
            {
                MessageId = message.MessageId.ToString(),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Type = "execution_queued",
                Timestamp = new AmqpTimestamp(epochSeconds),

                Headers = new Dictionary<string, object?>
                {
                    ["x-execution-id"] = message.ExecutionId
                }
            };

            await client.PublishWithConfirmAsync(
                ch,
                exchange,
                routingKey,
                bodyBytes,
                props,
                false,
                ct);
        }

        public static async Task PublishTestSuiteUploadedAsync(
            IRabbitMqClient client,
            string exchange,
            string routingKey,
            TestSuiteUploadedMessage message,
            CancellationToken ct = default)
        {
            await using var ch =
                await client.CreateChannelAsync(
                    enablesPublisherConfirms: true,
                    ct);

            var bodyBytes =
                JsonSerializer.SerializeToUtf8Bytes(
                    message,
                    JsonOpts);

            var epochSeconds =
                DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var props = new BasicProperties
            {
                MessageId = message.MessageId.ToString(),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Type = "testsuite_uploaded",
                Timestamp = new AmqpTimestamp(epochSeconds),

                Headers = new Dictionary<string, object?>
                {
                    ["x-testsuite-id"] = message.TestSuiteId,
                    ["x-document-id"] = message.DocumentId,
                    ["x-testsuite-name"] = message.TestSuiteName,
                    ["x-version"] = message.Version
                }
            };

            await client.PublishWithConfirmAsync(
                ch,
                exchange,
                routingKey,
                bodyBytes,
                props,
                false,
                ct);
        }

    }
}
