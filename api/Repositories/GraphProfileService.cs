using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.Identity.Client;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AutomationAPI.Repositories
{
    public sealed class GraphProfileService
    : IGraphProfileService
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public GraphProfileService(
            IConfiguration configuration,
            HttpClient httpClient)
        {
            _configuration = configuration;
            _httpClient = httpClient;
        }

        public async Task<GraphUserProfile?> GetCurrentUserAsync(
            string entraAccessToken,
            CancellationToken cancellationToken)
        {
            var tenantId =
                _configuration["AzureAd:TenantId"]
                ?? throw new InvalidOperationException(
                    "AzureAd:TenantId is not configured.");

            var clientId =
                _configuration["AzureAd:ClientId"]
                ?? throw new InvalidOperationException(
                    "AzureAd:ClientId is not configured.");

            var clientSecret =
                _configuration["AzureAd:ClientSecret"]
                ?? throw new InvalidOperationException(
                    "AzureAd:ClientSecret is not configured.");

            var confidentialClient =
                ConfidentialClientApplicationBuilder
                    .Create(clientId)
                    .WithClientSecret(clientSecret)
                    .WithAuthority(
                        $"https://login.microsoftonline.com/{tenantId}")
                    .Build();

            var userAssertion =
                new UserAssertion(
                    entraAccessToken);

            var tokenResult =
                await confidentialClient
                    .AcquireTokenOnBehalfOf(
                        new[]
                        {
                        "https://graph.microsoft.com/User.Read"
                        },
                        userAssertion)
                    .ExecuteAsync(
                        cancellationToken);

            using var request =
                new HttpRequestMessage(
                    HttpMethod.Get,
                    "https://graph.microsoft.com/v1.0/me" +
                    "?$select=" +
                    "id," +
                    "displayName," +
                    "employeeId," +
                    "userPrincipalName," +
                    "mail," +
                    "givenName," +
                    "surname");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    tokenResult.AccessToken);

            using var response =
                await _httpClient.SendAsync(
                    request,
                    cancellationToken);

            response.EnsureSuccessStatusCode();

            var content =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            return JsonSerializer.Deserialize<GraphUserProfile>(
                content,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }
    }

}