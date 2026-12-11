using Amino_Post_GR_DP_LiveSales.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Amino_Post_GR_DP_LiveSales
{
    public class AppDBContext : DbContext
    {
        public AppDBContext(DbContextOptions<AppDBContext> options) : base(options) { }
        public DbSet<BOSDP_LiveSales> BOSDP_LiveSales { get; set; }
        //public DbSet<AminoCSVLog> AminoCSVLog { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BOSDP_LiveSales>()
                .ToTable("BOSDP_LiveSales", "dbo")
                .HasKey(x => x.ID);
        }
    }
}
