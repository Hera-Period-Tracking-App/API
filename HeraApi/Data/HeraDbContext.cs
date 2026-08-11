using HeraApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HeraApi.Data;

public sealed class HeraDbContext(DbContextOptions<HeraDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<EncryptedSyncRecord> EncryptedSyncRecords => Set<EncryptedSyncRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .HasMaxLength(64)
                .ValueGeneratedNever();
            entity.Property(x => x.Email)
                .HasColumnName("email")
                .HasMaxLength(320)
                .IsRequired();
            entity.Property(x => x.PasswordHash)
                .HasColumnName("password_hash")
                .HasColumnType("text")
                .HasMaxLength(512)
                .IsRequired();
            entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
            entity.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");

            entity.HasIndex(x => x.Email)
                .IsUnique();
        });

        modelBuilder.Entity<EncryptedSyncRecord>(entity =>
        {
            entity.ToTable("EncryptedSyncRecords");

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId)
                .HasColumnName("user_id")
                .HasMaxLength(64);
            entity.Property(x => x.EntityType)
                .HasColumnName("entity_type")
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(x => x.EntityId)
                .HasColumnName("entity_id")
                .HasMaxLength(128);
            entity.Property(x => x.Ciphertext)
                .HasColumnName("ciphertext")
                .HasColumnType("text");
            entity.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            entity.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
            entity.Property(x => x.ReceivedAtUtc).HasColumnName("received_at_utc");
            entity.Property(x => x.OriginDeviceId)
                .HasColumnName("origin_device_id")
                .HasMaxLength(128);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.UserId, x.EntityType, x.EntityId })
                .IsUnique();
        });
    }
}
