using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HepsiburadaOrderService.Models.HepsiburadaContext;
using HepsiburadaOrderService.Options;
using HepsiburadaOrderService.Utils;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HepsiburadaOrderService.Services
{
    public sealed class HepsiburadaOrderClient : IHepsiburadaOrderClient
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient _httpClient;
        private readonly HepsiburadaApiOptions _options;
        private readonly ILogger<HepsiburadaOrderClient> _logger;

        public HepsiburadaOrderClient(
            HttpClient httpClient,
            IOptions<HepsiburadaApiOptions> options,
            ILogger<HepsiburadaOrderClient> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<IReadOnlyList<HepsiburadaOrderContext>> GetOrdersAsync(CancellationToken cancellationToken = default)
        {
            string token = TokenManager.GetToken($"{_options.Username}:{_options.Password}");
            string relativePath = $"packages/merchantid/{Uri.EscapeDataString(_options.MerchantId)}?timespan={_options.TimespanHours}";
            Uri requestUri = _httpClient.BaseAddress is not null
                ? new Uri(relativePath, UriKind.Relative)
                : new Uri($"{_options.BaseUrl.TrimEnd('/')}/{relativePath}", UriKind.Absolute);

            using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogDebug("Hepsiburada API returned an empty response body.");
                return Array.Empty<HepsiburadaOrderContext>();
            }

            List<HepsiburadaOrderContext> orders = JsonSerializer.Deserialize<List<HepsiburadaOrderContext>>(content, SerializerOptions);
            return orders ?? (IReadOnlyList<HepsiburadaOrderContext>)Array.Empty<HepsiburadaOrderContext>();
        }
    }
}
