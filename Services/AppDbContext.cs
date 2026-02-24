using Microsoft.EntityFrameworkCore;
using Oralink.Models;

namespace Oralink.Services
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<PatientFiles> PatientFiles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // تعريف Primary Keys
            modelBuilder.Entity<User>().HasKey(u => u.Id);
            modelBuilder.Entity<PatientFiles>().HasKey(p => p.FileId);

            // إذا أردت التعامل مع DateOnly في SQL Server
            modelBuilder.Entity<PatientFiles>()
                .Property(p => p.BirthDate)
                .HasConversion(
                    v => v.HasValue ? v.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
                    v => v.HasValue ? DateOnly.FromDateTime(v.Value) : (DateOnly?)null
                );

            modelBuilder.Entity<PatientFiles>()
                .Property(p => p.LastVisit)
                .HasConversion(
                    v => v.HasValue ? v.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
                    v => v.HasValue ? DateOnly.FromDateTime(v.Value) : (DateOnly?)null
                );
        }
    }
}