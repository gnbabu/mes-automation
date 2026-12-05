using IBM.WMQ;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Options;
using System.Collections;
using System.Text;

namespace Shared.Data.Repositories
{
    public sealed class IBMMqClientRepository : IBMMqClient, IAsyncDisposable
    {
        private readonly ILogger<IBMMqClientRepository> _log;
        private readonly IBMMqOptions _opt;

        private MQQueueManager? _qm;

        private const int MaxReconnectAttempts = 5;

        public IBMMqClientRepository(
            ILogger<IBMMqClientRepository> log,
            IOptions<IBMMqOptions> opt)
        {
            _log = log;
            _opt = opt.Value;
        }

        public Task ConnectAsync(
            string mqUser,
            string mqPass,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_qm is not null && _qm.IsConnected)
                return Task.CompletedTask;

            var props = new Hashtable
            {
                { MQC.CHANNEL_PROPERTY, _opt.Channel },
                { MQC.HOST_NAME_PROPERTY, _opt.Host },
                { MQC.PORT_PROPERTY, _opt.Port },
                { MQC.TRANSPORT_PROPERTY, MQC.TRANSPORT_MQSERIES_MANAGED }
            };

            if (!string.IsNullOrWhiteSpace(_opt.CipherSpec))
                props[MQC.SSL_CIPHER_SPEC_PROPERTY] = _opt.CipherSpec;

            var store = string.IsNullOrWhiteSpace(_opt.CertificateStore)
                ? "SYSTEM"
                : _opt.CertificateStore;

            props[MQC.SSL_CERT_STORE_PROPERTY] = "*" + store;

            if (!string.IsNullOrWhiteSpace(_opt.CertificateLabel))
                MQEnvironment.CertificateLabel = _opt.CertificateLabel;

            if (_opt.EnableMQCSP &&
                !string.IsNullOrWhiteSpace(mqUser) &&
                !string.IsNullOrWhiteSpace(mqPass))
            {
                props[MQC.USER_ID_PROPERTY] = mqUser;
                props[MQC.PASSWORD_PROPERTY] = mqPass;
                props[MQC.USE_MQCSP_AUTHENTICATION_PROPERTY] = true;
            }

            _qm = new MQQueueManager(_opt.QueueManager, props);

            _log.LogInformation(
                "Connected to MQ {QM}@{Host}:{Port}",
                _opt.QueueManager,
                _opt.Host,
                _opt.Port);

            return Task.CompletedTask;
        }

        public async Task<IReadOnlyList<string>> DrainQueueAsync(
            string queueName,
            string mqUser,
            string mqPass,
            CancellationToken ct)
        {
            await ConnectAsync(mqUser, mqPass, ct);

            var results = new List<string>();
            MQQueue? queue = null;

            try
            {
                queue = OpenQueue(queueName);

                _log.LogInformation(
                    "Opened MQ queue {Queue}",
                    queueName);

                while (!ct.IsCancellationRequested)
                {
                    try
                    {
                        var msg = new MQMessage
                        {
                            Format = MQC.MQFMT_STRING,
                            CharacterSet = Encoding.UTF8.CodePage
                        };

                        var gmo = new MQGetMessageOptions
                        {
                            Options =
                                MQC.MQGMO_NO_WAIT |
                                MQC.MQGMO_FAIL_IF_QUIESCING
                        };

                        queue.Get(msg, gmo);

                        var payload =
                            msg.ReadString(msg.MessageLength);

                        results.Add(payload);
                    }
                    catch (MQException ex)
                        when (ex.Reason == MQC.MQRC_NO_MSG_AVAILABLE)
                    {
                        // Queue drained
                        break;
                    }
                    catch (MQException ex)
                        when (IsReconnectable(ex))
                    {
                        _log.LogWarning(
                            ex,
                            "MQ connection lost. CompCode={CompCode}, Reason={Reason}",
                            ex.CompCode,
                            ex.Reason);

                        queue = await ReconnectQueueAsync(
                            queue,
                            queueName,
                            mqUser,
                            mqPass,
                            ct);
                    }
                }
            }
            finally
            {
                try
                {
                    queue?.Close();
                }
                catch
                {
                }

                _log.LogInformation(
                    "Closed MQ queue {Queue}",
                    queueName);
            }

            return results;
        }

        private async Task<MQQueue> ReconnectQueueAsync(
            MQQueue? queue,
            string queueName,
            string mqUser,
            string mqPass,
            CancellationToken ct)
        {
            try
            {
                queue?.Close();
            }
            catch
            {
            }

            try
            {
                _qm?.Disconnect();
            }
            catch
            {
            }

            queue = null;
            _qm = null;

            for (int attempt = 1;
                 attempt <= MaxReconnectAttempts;
                 attempt++)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    _log.LogWarning(
                        "MQ reconnect attempt {Attempt} of {MaxAttempts}",
                        attempt,
                        MaxReconnectAttempts);

                    await ConnectAsync(
                        mqUser,
                        mqPass,
                        ct);

                    var reopenedQueue =
                        OpenQueue(queueName);

                    _log.LogInformation(
                        "MQ reconnect successful");

                    return reopenedQueue;
                }
                catch (MQException ex)
                {
                    if (attempt == MaxReconnectAttempts)
                    {
                        _log.LogError(
                            ex,
                            "MQ reconnect failed after {Attempts} attempts",
                            attempt);

                        throw;
                    }

                    var delaySeconds =
                        (int)Math.Pow(2, attempt);

                    _log.LogWarning(
                        ex,
                        "Reconnect attempt {Attempt} failed. Waiting {Delay}s.",
                        attempt,
                        delaySeconds);

                    await Task.Delay(
                        TimeSpan.FromSeconds(delaySeconds),
                        ct);
                }
            }

            throw new InvalidOperationException(
                "MQ reconnect failed unexpectedly.");
        }

        private MQQueue OpenQueue(string queueName)
        {
            return _qm!.AccessQueue(
                queueName,
                MQC.MQOO_INPUT_AS_Q_DEF |
                MQC.MQOO_FAIL_IF_QUIESCING);
        }

        private static bool IsReconnectable(MQException ex)
        {
            return ex.Reason == MQC.MQRC_CONNECTION_BROKEN ||    // 2009
                   ex.Reason == MQC.MQRC_Q_MGR_NOT_AVAILABLE;   // 2059
        }

        public ValueTask DisposeAsync()
        {
            try
            {
                _qm?.Disconnect();
            }
            catch
            {
            }
            finally
            {
                _qm = null;
            }

            return ValueTask.CompletedTask;
        }
    }
}