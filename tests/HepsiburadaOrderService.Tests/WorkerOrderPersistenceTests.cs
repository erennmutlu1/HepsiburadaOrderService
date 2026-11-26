using System.Threading.Tasks;
using HepsiburadaOrderService.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace HepsiburadaOrderService.Tests
{
    public sealed class WorkerOrderPersistenceTests
    {
        private static Worker CreateWorker(StubOrderClient client, SqliteInMemoryDbContextFactory dbFactory)
        {
            var options = OptionsFactory.Create(new HepsiburadaApiOptions
            {
                BaseUrl = "https://oms-external.hepsiburada.com",
                Username = "u",
                Password = "p",
                MerchantId = "m"
            });

            return new Worker(NullLogger<Worker>.Instance, client, dbFactory, options);
        }

        [Fact]
        public async Task ProcessOrdersAsync_PersistsSingleOrderAndItem()
        {
            await using var dbFactory = new SqliteInMemoryDbContextFactory();
            var client = new StubOrderClient();
            client.Enqueue(OrderTestData.CreateOrder("PKG-100", "CUST-1", itemCount: 1));
            var worker = CreateWorker(client, dbFactory);

            await worker.ProcessOrdersAsync();

            await using var db = await dbFactory.CreateDbContextAsync();
            Assert.Equal(1, await db.HepsiburadaOrders.CountAsync());
            Assert.Equal(1, await db.HepsiburadaItems.CountAsync());
            Assert.Equal(1, await db.HepsiburadaPrices.CountAsync());
        }

        [Fact]
        public async Task ProcessOrdersAsync_ReturningCustomerSecondOrder_PersistsBothOrders()
        {
            await using var dbFactory = new SqliteInMemoryDbContextFactory();
            var client = new StubOrderClient();
            client.Enqueue(OrderTestData.CreateOrder("PKG-101", "CUST-RETURNING", itemCount: 1));
            client.Enqueue(OrderTestData.CreateOrder("PKG-102", "CUST-RETURNING", itemCount: 1));
            var worker = CreateWorker(client, dbFactory);

            await worker.ProcessOrdersAsync();
            await worker.ProcessOrdersAsync();

            await using var db = await dbFactory.CreateDbContextAsync();
            Assert.Equal(2, await db.HepsiburadaOrders.CountAsync());
            Assert.Equal(2, await db.HepsiburadaItems.CountAsync());
        }

        [Fact]
        public async Task ProcessOrdersAsync_MultiItemOrder_PersistsAllThreeItemsAtomically()
        {
            await using var dbFactory = new SqliteInMemoryDbContextFactory();
            var client = new StubOrderClient();
            client.Enqueue(OrderTestData.CreateOrder("PKG-MULTI", "CUST-2", itemCount: 3));
            var worker = CreateWorker(client, dbFactory);

            await worker.ProcessOrdersAsync();

            await using var db = await dbFactory.CreateDbContextAsync();
            Assert.Equal(1, await db.HepsiburadaOrders.CountAsync());
            Assert.Equal(3, await db.HepsiburadaItems.CountAsync());
            Assert.Equal(3, await db.HepsiburadaPrices.CountAsync());
            Assert.Equal(3, await db.HepsiburadaCommissions.CountAsync());
            Assert.Equal(3, await db.HepsiburadaMerchantTotalPrices.CountAsync());
        }

        [Fact]
        public async Task ProcessOrdersAsync_DuplicatePackageNumber_IsIdempotentAcrossAndWithinPolls()
        {
            await using var dbFactory = new SqliteInMemoryDbContextFactory();
            var client = new StubOrderClient();
            client.Enqueue(
                OrderTestData.CreateOrder("PKG-DUP", "CUST-3", itemCount: 2),
                OrderTestData.CreateOrder("PKG-DUP", "CUST-3", itemCount: 2));
            client.Enqueue(OrderTestData.CreateOrder("PKG-DUP", "CUST-3", itemCount: 2));
            var worker = CreateWorker(client, dbFactory);

            await worker.ProcessOrdersAsync();
            await worker.ProcessOrdersAsync();

            await using var db = await dbFactory.CreateDbContextAsync();
            Assert.Equal(1, await db.HepsiburadaOrders.CountAsync());
            Assert.Equal(2, await db.HepsiburadaItems.CountAsync());
        }

        [Fact]
        public async Task ProcessOrdersAsync_EmptyOrderList_DoesNothing()
        {
            await using var dbFactory = new SqliteInMemoryDbContextFactory();
            var client = new StubOrderClient();
            var worker = CreateWorker(client, dbFactory);

            await worker.ProcessOrdersAsync();

            await using var db = await dbFactory.CreateDbContextAsync();
            Assert.Equal(0, await db.HepsiburadaOrders.CountAsync());
            Assert.Equal(0, await db.HepsiburadaItems.CountAsync());
        }
    }
}
