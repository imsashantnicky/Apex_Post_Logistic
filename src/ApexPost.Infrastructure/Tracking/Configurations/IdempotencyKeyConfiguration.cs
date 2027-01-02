using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApexPost.Infrastructure.Tracking.Configurations;

/// <summary>
/// The IdempotencyKeys table. The primary key (Key, Owner) is the unique index that lets only one of two requests with
/// the same key run. Keys are compared byte by byte (BIN2), so upper and lower case are different keys.
/// </summary>
internal sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKeyRecord>
{
    public const string TableName = "IdempotencyKeys";
    private const string ExactCollation = "Latin1_General_100_BIN2";

    public void Configure(EntityTypeBuilder<IdempotencyKeyRecord> builder)
    {
        builder.ToTable(TableName);
        builder.HasKey(record => new { record.Key, record.Owner });
        builder.Property(record => record.Key).HasMaxLength(IdempotencyKeyRecord.KeyLength).IsUnicode(false)
            .UseCollation(ExactCollation);
        builder.Property(record => record.Owner).HasMaxLength(IdempotencyKeyRecord.OwnerLength)
            .UseCollation(ExactCollation);
        builder.Property(record => record.Method).HasMaxLength(IdempotencyKeyRecord.MethodLength).IsUnicode(false);
        builder.Property(record => record.Path).HasMaxLength(IdempotencyKeyRecord.PathLength);
        builder.Property(record => record.DeviceId).HasMaxLength(IdempotencyKeyRecord.DeviceIdLength)
            .IsUnicode(false);
        builder.Property(record => record.ContentType).HasMaxLength(IdempotencyKeyRecord.ContentTypeLength)
            .IsUnicode(false);
        builder.Property(record => record.Location).HasMaxLength(IdempotencyKeyRecord.LocationLength);
    }
}
