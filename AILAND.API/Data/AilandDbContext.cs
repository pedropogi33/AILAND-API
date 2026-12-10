using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AILAND.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AILAND.API.Data
{
    public class AilandDbContext : DbContext
    {
        private static readonly TimeZoneInfo PhTimeZone = GetPhilippineTimeZone();

        public AilandDbContext(DbContextOptions<AilandDbContext> options)
            : base(options)
        {
        }

        public DbSet<SoilReading> SoilReadings { get; set; }
        public DbSet<Crop> Crops { get; set; }
        public DbSet<Recommendation> Recommendations { get; set; }
        public DbSet<UserMaster> UserMasters { get; set; }
        public DbSet<Notifications> Notifications { get; set; }

        public override int SaveChanges()
        {
            ApplyPhilippineTimestamps();
            return base.SaveChanges();
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyPhilippineTimestamps();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyPhilippineTimestamps();
            return base.SaveChangesAsync(cancellationToken);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            ApplyPhilippineTimestamps();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private static TimeZoneInfo GetPhilippineTimeZone()
        {
            string[] candidateIds =
            {
                "Singapore Standard Time",
                "Asia/Manila",
                "Taipei Standard Time"
            };

            foreach (var id in candidateIds)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {

                }
                catch (InvalidTimeZoneException)
                {
                
                }
            }

            return TimeZoneInfo.CreateCustomTimeZone(
                "PHT",
                TimeSpan.FromHours(8),
                "Philippine Standard Time",
                "Philippine Standard Time");
        }

        private void ApplyPhilippineTimestamps()
        {
            var nowPh = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PhTimeZone);

        
            string[] createdNames =
            {
                "CreatedAt",
                "CreatedDate",
                "DateCreated",
                "Timestamp",
                "RecordedAt",
                "ReadingDate"
            };

            string[] updatedNames =
            {
                "UpdatedAt",
                "UpdatedDate",
                "DateUpdated",
                "ModifiedAt"
            };

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Added)
                {
       
                    SetDateProperty(entry, new[] { "ReadingDate" }, nowPh, forceOverwrite: true);

           
                    SetDateProperty(
                        entry,
                        createdNames.Where(n => !n.Equals("ReadingDate", StringComparison.OrdinalIgnoreCase)).ToArray(),
                        nowPh,
                        forceOverwrite: false);
                }
                else if (entry.State == EntityState.Modified)
                {
                    SetDateProperty(entry, updatedNames, nowPh, forceOverwrite: true);
                }
            }
        }

        private static void SetDateProperty(
            EntityEntry entry,
            string[] names,
            DateTime value,
            bool forceOverwrite)
        {
            foreach (var name in names)
            {
                var prop = entry.Properties.FirstOrDefault(p =>
                    p.Metadata.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

                if (prop != null &&
                    (prop.Metadata.ClrType == typeof(DateTime) || prop.Metadata.ClrType == typeof(DateTime?)))
                {
                    bool isEmpty = prop.CurrentValue == null ||
                                   (prop.CurrentValue is DateTime dt && dt == default);

                    if (forceOverwrite || isEmpty)
                    {
                        prop.CurrentValue = value;
                    }
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<SoilReading>()
                .Property(x => x.DeviceId)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<Crop>()
                .Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<Recommendation>()
                .Property(x => x.CropName)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<Recommendation>()
                .HasOne(x => x.SoilReading)
                .WithMany()
                .HasForeignKey(x => x.SoilReadingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserMaster>(entity =>
            {
                entity.ToTable("tbl_UserMaster");
                entity.HasKey(e => e.ID);

                entity.Property(e => e.Username).HasColumnType("nchar(15)");
                entity.Property(e => e.Password).HasColumnType("nvarchar(500)");
                entity.Property(e => e.ContactNo).HasColumnType("nchar(15)");

                entity.Property(e => e.DeviceID).HasMaxLength(100);
                entity.Property(e => e.DeviceName).HasMaxLength(150);
            });

            modelBuilder.Entity<Notifications>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.DeviceId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Message).HasMaxLength(500).IsRequired();
                entity.Property(e => e.Icon).HasMaxLength(50);
                entity.Property(e => e.LevelClass).HasMaxLength(50);
            });
        }
    }
}