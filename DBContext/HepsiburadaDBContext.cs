using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HepsiburadaOrderService.Models.HepsiburadaModels;

namespace HepsiburadaOrderService.DBContext
{
    public class HepsiburadaDBContext : DbContext
    {
        public HepsiburadaDBContext()
        {
        }

        public HepsiburadaDBContext(DbContextOptions<HepsiburadaDBContext> options)
            : base(options)
        {
        }

        public DbSet<HepsiburadaOrdersModel> HepsiburadaOrders { get; set; }
        public DbSet<HepsiburadaItemModel>HepsiburadaItems { get; set; }
        public DbSet<HepsiburadaCommissionModel> HepsiburadaCommissions { get; set; }
        public DbSet<HepsiburadaMerchantTotalPriceModel> HepsiburadaMerchantTotalPrices { get; set; }
        public DbSet<HepsiburadaMerchantUnitPriceModel> HepsiburadaMerchantUnitPrices { get; set; }
        public DbSet<HepsiburadaPriceModel> HepsiburadaPrices { get; set; }
        public DbSet<HepsiburadaTotalHBDiscountModel> HepsiburadaTotalHBDiscounts { get; set; }
        public DbSet<HepsiburadaTotalPriceModel> HepsiburadaTotalPrices { get; set; }
        public DbSet<HepsiburadaUnitHBDiscountModel> HepsiburadaUnitHBDiscounts { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                _ = optionsBuilder.UseSqlite("Data Source=hepsiburada.db");
            }
        }

    }
}
