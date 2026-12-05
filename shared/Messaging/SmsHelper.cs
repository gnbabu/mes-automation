using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Net.Http.Json;

namespace Shared.Messaging
{
    public sealed class SmsHelper : ISmsHelper
    {
        private readonly ISIMQRepository _repo;
        private readonly SmsOptions _options;
        private readonly ILogger<SmsHelper> _logger;
        private readonly HttpClient _httpClient;

        private const string DefaultSmsSubject = "Text Message";

        public SmsHelper(
            ISIMQRepository repo,
            IOptions<SmsOptions> options,
            HttpClient httpClient,
            ILogger<SmsHelper> logger)
        {
            _repo = repo;
            _options = options.Value;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task TrySendProviderSmsAsync(
            string regId,
            string smsMessage,
            CancellationToken ct)
        {
            try
            {
                var smsInfo = await ResolveSmsInfoAsync(regId, smsMessage, ct);
                if (smsInfo is null)
                    return;

                var result = await SendSmsAsync(smsInfo, ct);

                await PersistSmsResultAsync(
                    regId: regId,
                    phone: smsInfo.mobile_number,
                    smsMessage: smsInfo.message,
                    subject: DefaultSmsSubject,
                    result: result,
                    ct: ct);
            }
            catch (Exception ex)
            {
                // Legacy behavior: swallow, log, continue
                _logger.LogError(
                    ex,
                    "SMS failure ignored. RegId={RegId}",
                    regId);
            }
        }

        private async Task<SmsInfo?> ResolveSmsInfoAsync(
            string regId,
            string smsMessage,
            CancellationToken ct)
        {
            var phones = await _repo.GetProviderPhonesAsync(regId, ct);

            foreach (var phone in phones)
            {
                if (phone.CanText && !string.IsNullOrWhiteSpace(phone.Number))
                {
                    var sms = new SmsInfo
                    {
                        mobile_number = phone.Number,
                        message = smsMessage
                    };

                    // Legacy TestSMSEnabled behavior
                    if (_options.TestSmsEnabled)
                    {
                        sms.mobile_number = _options.TestSmsMobileNumber;
                    }

                    return sms;
                }
            }

            return null;
        }

        /// <summary>
        /// Sends the SMS via the external messaging API.
        /// Replaces legacy Methods.SMSAsync.
        /// </summary>
        private async Task<SmsResult> SendSmsAsync(
            SmsInfo sms,
            CancellationToken ct)
        {
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("X-Apikey", _options.ApiKey);

            var response = await _httpClient.PutAsJsonAsync(
                _options.EndpointUrl,
                sms,
                ct);

            if (!response.IsSuccessStatusCode)
            {
                return new SmsResult
                {
                    success = false,
                    message = await response.Content.ReadAsStringAsync(ct)
                };
            }

            var serviceResult =
                await response.Content.ReadFromJsonAsync<SmsServiceResult>(ct);

            return new SmsResult
            {
                success = serviceResult?.status_code is "MPCE0000" or "MPCE4001",
                message = serviceResult?.ToString() ?? "Unknown SMS response"
            };
        }

        /// <summary>
        /// Persists the SMS attempt into the database (sp_insertSMS).
        /// </summary>
        private async Task PersistSmsResultAsync(
            string regId,
            string phone,
            string smsMessage,
            string subject,
            SmsResult result,
            CancellationToken ct)
        {
            await _repo.InsertSmsAuditAsync(
                regId: regId,
                phone: phone,
                body: smsMessage,
                subject: subject,
                result: result.message,
                ct: ct);
        }
    }
}