using Microsoft.EntityFrameworkCore;
using Oralink.Models;

namespace Oralink.Services
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<PatientFiles> PatientFiles { get; set; }
        public DbSet<PatientImages> PatientImages { get; set; } 
        public DbSet<DeadlineSettings> DeadlineSettings { get; set; }

        public DbSet<Notification> Notifications { get; set; }
        public DbSet<PasswordResetOtp> PasswordResetOtps { get; set; }


        public DbSet<TreatmentStep> TreatmentSteps { get; set; }

        public DbSet<ArchivedFile> ArchivedFiles { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)



{
    modelBuilder.Entity<User>().HasKey(u => u.Id);
    modelBuilder.Entity<PatientFiles>().HasKey(p => p.FileId);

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

    // Add this:
    modelBuilder.Entity<PatientImages>()
        .HasOne(i => i.PatientFile)
        .WithMany(f => f.PatientImages)
        .HasForeignKey(i => i.FileId)
        .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DeadlineSettings>().HasData(new DeadlineSettings
            {
                Id = 1,
                IsEnabled = false,
                DeadlineDate = null
            });
            //--------//
            modelBuilder.Entity<TreatmentStep>()
    .HasOne(t => t.PatientFile)
    .WithMany(f => f.TreatmentSteps)
    .HasForeignKey(t => t.FileId)
    .OnDelete(DeleteBehavior.Cascade);
            //--------//

            //------//
            modelBuilder.Entity<TreatmentStep>()
    .Property(t => t.Date)
    .HasConversion(
        v => v.ToDateTime(TimeOnly.MinValue),
        v => DateOnly.FromDateTime(v)
    );
        }
    }
}