using System;
using HepsiburadaOrderService.DBContext;
using HepsiburadaOrderService.Options;
using HepsiburadaOrderService.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace HepsiburadaOrderService
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddOptions<HepsiburadaApiOptions>()
                        .Bind(hostContext.Configuration.GetSection(HepsiburadaApiOptions.SectionName))
                        .ValidateDataAnnotations()
                        .ValidateOnStart();

                    string connectionString = hostContext.Configuration.GetConnectionString("HepsiburadaDb")
                        ?? "Data Source=hepsiburada.db";
                    services.AddDbContextFactory<HepsiburadaDBContext>(options =>
                        options.UseSqlite(connectionString));

                    services.AddHttpClient<IHepsiburadaOrderClient, HepsiburadaOrderClient>((sp, client) =>
                    {
                        var apiOptions = sp.GetRequiredService<IOptions<HepsiburadaApiOptions>>().Value;
                        client.BaseAddress = new Uri(apiOptions.BaseUrl.TrimEnd('/') + "/");
                        client.Timeout = TimeSpan.FromSeconds(30);
                    })
                    .AddStandardResilienceHandler();

                    services.AddHostedService<Worker>();
                });
    }
}
