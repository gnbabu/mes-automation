using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using static Shared.Data.Constants.AppConstants;

namespace Shared.Helpers
{

    public sealed class OnBaseClient : IOnBaseClient
    {
        private readonly HttpClient _http;
        private readonly OnBaseOptions _options;
        private readonly ILogger<OnBaseClient> _logger;
        private readonly AsyncRetryPolicy _retry;

        public OnBaseClient(HttpClient http, IOptions<OnBaseOptions> options, ILogger<OnBaseClient> logger)
        {
            _http = http;
            _options = options.Value;
            _logger = logger;

            _http.Timeout = _options.HttpTimeout;

            _retry = Policy
                .Handle<HttpRequestException>()
                .Or<TaskCanceledException>()
                .WaitAndRetryAsync(_options.RetryCount,
                    attempt => TimeSpan.FromSeconds(Math.Pow(_options.RetryBackoffSeconds, attempt)));
        }

        public async Task<OnBaseResponse> UploadXmlAsync(string fileName, string xmlPayload, CancellationToken ct)
        {
            if (_options.InterfaceTesting)
            {
                _logger.LogInformation("OnBase InterfaceTesting enabled. Skipping upload for {FileName}", fileName);
                // simulate success
                return new OnBaseResponse
                {
                    RequestID = Path.GetFileNameWithoutExtension(fileName),
                    Result = OnBaseConstants.Success,
                    ErrorMessage = "",
                    OnBaseDocumentID = "0"
                };
            }

            var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(xmlPayload));
            // emulate UploadFile: attach as a file field
            content.Add(fileContent, OnBaseConstants.MultipartFileFieldName, fileName);

            return await _retry.ExecuteAsync(async () =>
            {
                using var resp = await _http.PostAsync(_options.UploadHandlerUrl, content, ct);
                resp.EnsureSuccessStatusCode();
                var responseBytes = await resp.Content.ReadAsByteArrayAsync(ct);

                var xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(System.Text.Encoding.UTF8.GetString(responseBytes));

                string result = xmlDoc.GetElementsByTagName("Result")[0]?.InnerText ?? string.Empty;
                string error = xmlDoc.GetElementsByTagName("ErrorMessage")[0]?.InnerText ?? string.Empty;
                string reqId = xmlDoc.GetElementsByTagName("RequestID")[0]?.InnerText ?? string.Empty;
                string obId = xmlDoc.GetElementsByTagName("OnBaseDocumentID")[0]?.InnerText ?? string.Empty;

                var parsed = new OnBaseResponse { Result = result, ErrorMessage = error, RequestID = reqId, OnBaseDocumentID = obId };

                if (!parsed.IsSuccess)
                {
                    _logger.LogError("OnBase upload failed (Result={Result}, Error={Error}, RequestID={ReqId}) for file {FileName}",
                        parsed.Result, parsed.ErrorMessage, parsed.RequestID, fileName);
                    throw new InvalidOperationException($"OnBase upload failed: {parsed.Result} - {parsed.ErrorMessage}");
                }

                _logger.LogInformation("{FileName} uploaded to OnBase. RequestID={ReqId}, OnBaseDocumentID={ObId}",
                    fileName, parsed.RequestID, parsed.OnBaseDocumentID);

                return parsed;
            });
        }
    }

}
