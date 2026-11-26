using System.Collections.Generic;
using HepsiburadaOrderService.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace HepsiburadaOrderService.Tests
{
    public sealed class OptionsValidationTests
    {
        [Fact]
        public void ValidateOnStart_MissingCredentials_ThrowsOptionsValidationException()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["HepsiburadaApi:BaseUrl"] = "https://oms-external.hepsiburada.com",
                    ["HepsiburadaApi:Username"] = "",
                    ["HepsiburadaApi:Password"] = "",
                    ["HepsiburadaApi:MerchantId"] = ""
                })
                .Build();

            using IHost host = Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services.AddOptions<HepsiburadaApiOptions>()
                        .Bind(config.GetSection(HepsiburadaApiOptions.SectionName))
                        .ValidateDataAnnotations()
                        .ValidateOnStart();
                })
                .Build();

            Assert.Throws<OptionsValidationException>(() => host.Start());
        }
    }
}
