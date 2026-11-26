using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HepsiburadaOrderService.DBContext;
using HepsiburadaOrderService.Models.HepsiburadaContext;
using HepsiburadaOrderService.Models.HepsiburadaModels;
using HepsiburadaOrderService.Options;
using HepsiburadaOrderService.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HepsiburadaOrderService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IHepsiburadaOrderClient _orderClient;
        private readonly IDbContextFactory<HepsiburadaDBContext> _dbContextFactory;
        private readonly HepsiburadaApiOptions _options;

        public Worker(
            ILogger<Worker> logger,
            IHepsiburadaOrderClient orderClient,
            IDbContextFactory<HepsiburadaDBContext> dbContextFactory,
            IOptions<HepsiburadaApiOptions> options)
        {
            _logger = logger;
            _orderClient = orderClient;
            _dbContextFactory = dbContextFactory;
            _options = options.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await using (var initContext = await _dbContextFactory.CreateDbContextAsync(stoppingToken))
            {
                await initContext.Database.EnsureCreatedAsync(stoppingToken);
            }

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.PollIntervalSeconds));

            do
            {
                try
                {
                    await ProcessOrdersAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while polling or persisting Hepsiburada orders.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        public async Task ProcessOrdersAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Polling Hepsiburada orders at: {Time}", DateTimeOffset.UtcNow);

            IReadOnlyList<HepsiburadaOrderContext> orders = await _orderClient.GetOrdersAsync(cancellationToken);
            if (orders.Count == 0)
            {
                return;
            }

            await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            foreach (HepsiburadaOrderContext content in orders)
            {
                if (!dbContext.HepsiburadaOrders.Any(a => a.customerId == content.customerId))
                {
                    var merchantTotalPrice = new HepsiburadaMerchantTotalPriceModel
                    {
                        currency = content.items[0].merchantTotalPrice.currency,
                        amount = content.items[0].merchantTotalPrice.amount,
                    };
                    dbContext.Add(merchantTotalPrice);
                    _ = dbContext.SaveChanges();

                    var commission = new HepsiburadaCommissionModel
                    {
                        currency = content.items[0].commission.currency,
                        amount = content.items[0].commission.amount
                    };
                    dbContext.Add(commission);
                    _ = dbContext.SaveChanges();

                    var merchantUnitPrice = new HepsiburadaMerchantUnitPriceModel
                    {
                        currency = content.items[0].merchantUnitPrice.currency,
                        amount = content.items[0].merchantUnitPrice.amount
                    };
                    dbContext.Add(merchantUnitPrice);
                    _ = dbContext.SaveChanges();

                    var price = new HepsiburadaPriceModel
                    {
                        currency = content.items[0].price.currency,
                        amount = content.items[0].price.amount
                    };
                    dbContext.Add(price);
                    _ = dbContext.SaveChanges();

                    var totalHBDiscount = new HepsiburadaTotalHBDiscountModel
                    {
                        currency = content.items[0].totalHBDiscount.currency,
                        amount = content.items[0].totalHBDiscount.amount
                    };
                    dbContext.Add(totalHBDiscount);
                    _ = dbContext.SaveChanges();

                    var totalPrice = new HepsiburadaTotalPriceModel
                    {
                        currency = content.items[0].totalPrice.currency,
                        amount = content.items[0].totalPrice.amount
                    };
                    dbContext.Add(totalPrice);
                    _ = dbContext.SaveChanges();

                    var unitHBDiscount = new HepsiburadaUnitHBDiscountModel
                    {
                        currency = content.items[0].unitHBDiscount.currency,
                        amount = content.items[0].unitHBDiscount.amount
                    };
                    dbContext.Add(unitHBDiscount);
                    _ = dbContext.SaveChanges();

                    var items = new HepsiburadaItemModel
                    {
                        lineItemId = content.items[0].lineItemId,
                        merchantId = content.items[0].merchantId,
                        hbSku = content.items[0].hbSku,
                        merchantSku = content.items[0].merchantSku,
                        quantity = content.items[0].quantity,
                        vat = content.items[0].vat,
                        cargoPaymentInfo = content.items[0].cargoPaymentInfo,
                        customizedText01 = content.items[0].customizedText01,
                        customizedText02 = content.items[0].customizedText02,
                        customizedText03 = content.items[0].customizedText03,
                        customizedText04 = content.items[0].customizedText04,
                        productName = content.items[0].productName,
                        orderNumber = content.items[0].orderNumber,
                        orderDate = content.items[0].orderDate,
                        deliveryType = content.items[0].deliveryType,
                        customerDelivery = content.items[0].customerDelivery,
                        pickupTime = content.items[0].pickupTime,
                        gtip = content.items[0].gtip,
                        weight = content.items[0].weight,
                        vatRate = content.items[0].vatRate
                    };
                    dbContext.Add(items);
                    _ = dbContext.SaveChanges();

                    var orderEntity = new HepsiburadaOrdersModel
                    {
                        id = content.id,
                        status = content.status,
                        customerId = content.customerId,
                        orderDate = content.orderDate,
                        dueDate = content.dueDate,
                        barcode = content.barcode,
                        packageNumber = content.packageNumber,
                        cargoCompany = content.cargoCompany,
                        shippingAddressDetail = content.shippingAddressDetail,
                        recipientName = content.recipientName,
                        shippingCountryCode = content.shippingCountryCode,
                        shippingDistrict = content.shippingDistrict,
                        shippingTown = content.shippingTown,
                        shippingCity = content.shippingCity,
                        email = content.email,
                        phoneNumber = content.phoneNumber,
                        companyName = content.companyName,
                        billingAddress = content.billingAddress,
                        billingCity = content.billingCity,
                        billingTown = content.billingTown,
                        billingDistrict = content.billingDistrict,
                        taxOffice = content.taxOffice,
                        taxNumber = content.taxNumber,
                        identityNo = content.identityNo,
                        shippingTotalPrice = content.shippingTotalPrice,
                        customsTotalPrice = content.customsTotalPrice,
                    };
                    dbContext.Add(orderEntity);
                    _ = dbContext.SaveChanges();
                }
            }
        }
    }
}
