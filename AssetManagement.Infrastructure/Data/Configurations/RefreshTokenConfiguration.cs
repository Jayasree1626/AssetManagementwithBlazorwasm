using AssetManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

public sealed class RefreshTokenConfiguration
    : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(
        EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(token => token.Id);

        builder.Property(token => token.UserId)
            .IsRequired();

        builder.Property(token => token.TokenHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.HasIndex(token => token.TokenHash)
            .IsUnique();

        builder.Property(token => token.ReplacedByTokenHash)
            .HasMaxLength(64);

        builder.Property(token => token.CreatedByIp)
            .HasMaxLength(45);

        builder.Property(token => token.RevokedByIp)
            .HasMaxLength(45);

        builder.Property(token => token.RevocationReason)
            .HasMaxLength(200);

        builder.Ignore(token => token.IsExpired);
        builder.Ignore(token => token.IsRevoked);
        builder.Ignore(token => token.IsActive);

        builder.HasOne(token => token.User)
            .WithMany(user => user.RefreshTokens)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}