using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using HepsiburadaOrderService.Context;
using HepsiburadaOrderService.DBContext;
using HepsiburadaOrderService.Models.HepsiburadaContext;
using HepsiburadaOrderService.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HepsiburadaOrderService.Tests
{
    internal sealed class SqliteInMemoryDbContextFactory : IDbContextFactory<HepsiburadaDBContext>, IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<HepsiburadaDBContext> _options;

        public SqliteInMemoryDbContextFactory()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
            _options = new DbContextOptionsBuilder<HepsiburadaDBContext>()
                .UseSqlite(_connection)
                .Options;

            using var context = new HepsiburadaDBContext(_options);
            context.Database.EnsureCreated();
        }

        public HepsiburadaDBContext CreateDbContext() => new(_options);

        public Task<HepsiburadaDBContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new HepsiburadaDBContext(_options));

        public ValueTask DisposeAsync() => _connection.DisposeAsync();
    }

    internal sealed class StubOrderClient : IHepsiburadaOrderClient
    {
        private readonly Queue<IReadOnlyList<HepsiburadaOrderContext>> _responses = new();

        public void Enqueue(params HepsiburadaOrderContext[] orders) => _responses.Enqueue(orders);

        public Task<IReadOnlyList<HepsiburadaOrderContext>> GetOrdersAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_responses.Count > 0
                ? _responses.Dequeue()
                : Array.Empty<HepsiburadaOrderContext>());
        }
    }

    internal sealed class QueueHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, int, HttpResponseMessage> _responder;
        public int CallCount { get; private set; }

        public QueueHttpMessageHandler(Func<HttpRequestMessage, int, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(_responder(request, CallCount));
        }
    }

    internal static class OrderTestData
    {
        public static HepsiburadaOrderContext CreateOrder(string packageNumber, string customerId, int itemCount = 1)
        {
            var items = new List<Item>();
            for (int i = 1; i <= itemCount; i++)
            {
                items.Add(new Item
                {
                    lineItemId = $"{packageNumber}-line-{i}",
                    merchantId = "merchant-1",
                    hbSku = $"HB-{i}",
                    merchantSku = $"MSKU-{i}",
                    quantity = i,
                    vat = 18.0,
                    vatRate = 18,
                    productName = $"Product {i}",
                    orderNumber = $"ORD-{packageNumber}",
                    orderDate = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    price = new Price { currency = "TRY", amount = 100.0 * i },
                    totalPrice = new TotalPrice { currency = "TRY", amount = 100.0 * i },
                    commission = new Commission { currency = "TRY", amount = 10.0f * i },
                    unitHBDiscount = new UnitHBDiscount { currency = "TRY", amount = 5.0 },
                    totalHBDiscount = new TotalHBDiscount { currency = "TRY", amount = 5.0 * i },
                    merchantUnitPrice = new MerchantUnitPrice { currency = "TRY", amount = 95.0 * i },
                    merchantTotalPrice = new MerchantTotalPrice { currency = "TRY", amount = 95.0 * i }
                });
            }

            return new HepsiburadaOrderContext
            {
                id = $"id-{packageNumber}",
                status = "Open",
                customerId = customerId,
                orderDate = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                dueDate = new DateTime(2026, 1, 3, 12, 0, 0, DateTimeKind.Utc),
                barcode = $"BC-{packageNumber}",
                packageNumber = packageNumber,
                cargoCompany = "HepsiJET",
                recipientName = "Test Customer",
                items = items
            };
        }
    }
}
