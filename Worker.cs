using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HepsiburadaOrderService.Context;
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

            var packageNumbers = orders
                .Select(o => o.packageNumber)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var existingPackageNumbers = (await dbContext.HepsiburadaOrders
                .Where(o => packageNumbers.Contains(o.packageNumber))
                .Select(o => o.packageNumber)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.Ordinal);

            var newOrders = new List<HepsiburadaOrderContext>();
            foreach (HepsiburadaOrderContext content in orders)
            {
                if (string.IsNullOrWhiteSpace(content.packageNumber))
                {
                    _logger.LogWarning("Skipping order {OrderId} with missing packageNumber.", content.id);
                    continue;
                }

                if (existingPackageNumbers.Add(content.packageNumber))
                {
                    newOrders.Add(content);
                }
            }

            if (newOrders.Count == 0)
            {
                return;
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            foreach (HepsiburadaOrderContext content in newOrders)
            {
                StageOrderEntities(content, dbContext);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private static void StageOrderEntities(HepsiburadaOrderContext content, HepsiburadaDBContext dbContext)
        {
            if (content.items is not null)
            {
                foreach (Item item in content.items)
                {
                    StageItemEntities(item, dbContext);
                }
            }

            dbContext.Add(new HepsiburadaOrdersModel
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
                customsTotalPrice = content.customsTotalPrice
            });
        }

        private static void StageItemEntities(Item item, HepsiburadaDBContext dbContext)
        {
            if (item.merchantTotalPrice is not null)
            {
                dbContext.Add(new HepsiburadaMerchantTotalPriceModel
                {
                    currency = item.merchantTotalPrice.currency,
                    amount = item.merchantTotalPrice.amount
                });
            }

            if (item.commission is not null)
            {
                dbContext.Add(new HepsiburadaCommissionModel
                {
                    currency = item.commission.currency,
                    amount = item.commission.amount
                });
            }

            if (item.merchantUnitPrice is not null)
            {
                dbContext.Add(new HepsiburadaMerchantUnitPriceModel
                {
                    currency = item.merchantUnitPrice.currency,
                    amount = item.merchantUnitPrice.amount
                });
            }

            if (item.price is not null)
            {
                dbContext.Add(new HepsiburadaPriceModel
                {
                    currency = item.price.currency,
                    amount = item.price.amount
                });
            }

            if (item.totalHBDiscount is not null)
            {
                dbContext.Add(new HepsiburadaTotalHBDiscountModel
                {
                    currency = item.totalHBDiscount.currency,
                    amount = item.totalHBDiscount.amount
                });
            }

            if (item.totalPrice is not null)
            {
                dbContext.Add(new HepsiburadaTotalPriceModel
                {
                    currency = item.totalPrice.currency,
                    amount = item.totalPrice.amount
                });
            }

            if (item.unitHBDiscount is not null)
            {
                dbContext.Add(new HepsiburadaUnitHBDiscountModel
                {
                    currency = item.unitHBDiscount.currency,
                    amount = item.unitHBDiscount.amount
                });
            }

            dbContext.Add(new HepsiburadaItemModel
            {
                lineItemId = item.lineItemId,
                merchantId = item.merchantId,
                hbSku = item.hbSku,
                merchantSku = item.merchantSku,
                quantity = item.quantity,
                vat = item.vat,
                cargoPaymentInfo = item.cargoPaymentInfo,
                customizedText01 = item.customizedText01,
                customizedText02 = item.customizedText02,
                customizedText03 = item.customizedText03,
                customizedText04 = item.customizedText04,
                productName = item.productName,
                orderNumber = item.orderNumber,
                orderDate = item.orderDate,
                deliveryType = item.deliveryType,
                customerDelivery = item.customerDelivery,
                pickupTime = item.pickupTime,
                gtip = item.gtip,
                weight = item.weight,
                vatRate = item.vatRate
            });
        }
    }
}
