using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApexPost.Infrastructure.Tracking.Configurations;

/// <summary>The RefreshTokens table: found by the hash of a token, and ended by its family.</summary>
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshTokenRecord>
{
    public const string TableName = "RefreshTokens";

    public void Configure(EntityTypeBuilder<RefreshTokenRecord> builder)
    {
        builder.ToTable(TableName);
        builder.HasKey(record => record.TokenHash);
        builder.Property(record => record.TokenHash).HasMaxLength(SHA256.HashSizeInBytes).IsFixedLength();
        builder.Property(record => record.Username).HasMaxLength(RefreshTokenRecord.UsernameLength);
        builder.HasIndex(record => record.FamilyId).HasDatabaseName("IX_RefreshTokens_FamilyId");
    }
}
