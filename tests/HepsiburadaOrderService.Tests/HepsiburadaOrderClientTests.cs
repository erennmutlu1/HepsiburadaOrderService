using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using HepsiburadaOrderService.Options;
using HepsiburadaOrderService.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace HepsiburadaOrderService.Tests
{
    public sealed class HepsiburadaOrderClientTests
    {
        [Theory]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        public async Task GetOrdersAsync_TransientHttpFailure_RecoversViaResilienceHandler(HttpStatusCode transientStatus)
        {
            const string payload = """
                [
                  {
                    "id": "ord-1",
                    "status": "Open",
                    "customerId": "cust-1",
                    "packageNumber": "PKG-RETRY",
                    "items": []
                  }
                ]
                """;

            var handler = new QueueHttpMessageHandler((_, attempt) =>
            {
                if (attempt <= 2)
                {
                    return new HttpResponseMessage(transientStatus);
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
            });

            var services = new ServiceCollection();
            services.AddLogging();
            services.Configure<HepsiburadaApiOptions>(o =>
            {
                o.BaseUrl = "https://oms-external.hepsiburada.com";
                o.Username = "user";
                o.Password = "pass";
                o.MerchantId = "merchant-1";
            });
            services.AddHttpClient<IHepsiburadaOrderClient, HepsiburadaOrderClient>(client =>
            {
                client.BaseAddress = new Uri("https://oms-external.hepsiburada.com/");
            })
            .ConfigurePrimaryHttpMessageHandler(() => handler)
            .AddStandardResilienceHandler();

            await using var provider = services.BuildServiceProvider();
            var client = provider.GetRequiredService<IHepsiburadaOrderClient>();

            var orders = await client.GetOrdersAsync();

            Assert.Equal(3, handler.CallCount);
            Assert.Single(orders);
            Assert.Equal("PKG-RETRY", orders[0].packageNumber);
        }

        [Fact]
        public async Task GetOrdersAsync_MalformedJson_ThrowsJsonException()
        {
            var handler = new QueueHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{not valid json", Encoding.UTF8, "application/json")
            });

            var httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri("https://oms-external.hepsiburada.com/")
            };
            var options = OptionsFactory.Create(new HepsiburadaApiOptions
            {
                Username = "u",
                Password = "p",
                MerchantId = "m"
            });

            var client = new HepsiburadaOrderClient(httpClient, options, NullLogger<HepsiburadaOrderClient>.Instance);

            await Assert.ThrowsAsync<JsonException>(() => client.GetOrdersAsync());
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("")]
        public async Task GetOrdersAsync_EmptyListOrBody_ReturnsEmpty(string body)
        {
            var handler = new QueueHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });

            var httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri("https://oms-external.hepsiburada.com/")
            };
            var options = OptionsFactory.Create(new HepsiburadaApiOptions
            {
                Username = "u",
                Password = "p",
                MerchantId = "m"
            });

            var client = new HepsiburadaOrderClient(httpClient, options, NullLogger<HepsiburadaOrderClient>.Instance);
            var orders = await client.GetOrdersAsync();

            Assert.Empty(orders);
        }
    }
}
