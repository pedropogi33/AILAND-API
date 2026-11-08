using AILAND.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Data
{
    public class AilandDbContext : DbContext
    {
        public AilandDbContext(DbContextOptions<AilandDbContext> options)
            : base(options)
        {
        }

        public DbSet<SoilReading> SoilReadings { get; set; }
        public DbSet<Crop> Crops { get; set; }
        public DbSet<Recommendation> Recommendations { get; set; }
        public DbSet<UserMaster> UserMasters { get; set; }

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

                // Mappings for merged hardware columns
                entity.Property(e => e.DeviceID).HasMaxLength(100);
                entity.Property(e => e.DeviceName).HasMaxLength(150);
            });
        }
    }
}