using ApexPost.Domain.Tracking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApexPost.Infrastructure.Tracking.Configurations;

/// <summary>
/// The Intakes table: append-only history. It keeps the tracking number instead of a foreign key, so an intake stays
/// when its shipment is deleted, which is still possible while that shipment is Created.
/// </summary>
internal sealed class ParcelIntakeConfiguration : IEntityTypeConfiguration<ParcelIntake>
{
    public const string TableName = "Intakes";
    public const string TrackingNumberIndex = "IX_Intakes_TrackingNumber_CapturedAtUtc";

    public void Configure(EntityTypeBuilder<ParcelIntake> builder)
    {
        builder.ToTable(TableName, table =>
        {
            table.HasCheckConstraint("CK_Intakes_Condition", TrackingColumns.In<IntakeCondition>("Condition"));
            table.HasCheckConstraint(
                "CK_Intakes_Location",
                "([Latitude] IS NULL AND [Longitude] IS NULL) OR " +
                "([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND " +
                "[Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180)");
            table.HasCheckConstraint("CK_Intakes_AccuracyMetres", "[AccuracyMetres] >= 0");
        });
        builder.HasKey(intake => intake.Id);
        builder.Property(intake => intake.Id).ValueGeneratedNever();
        builder.Ignore(intake => intake.Version);

        builder.Property(intake => intake.TrackingNumber)
            .HasMaxLength(TrackingFormats.TrackingNumberLength).IsUnicode(false);
        builder.HasIndex(intake => new { intake.TrackingNumber, intake.CapturedAtUtc })
            .HasDatabaseName(TrackingNumberIndex);

        builder.Property(intake => intake.Condition).AsEnumText();
        builder.Property(intake => intake.Notes).HasMaxLength(ParcelIntake.NotesLength);
        builder.Property(intake => intake.Latitude);
        builder.Property(intake => intake.Longitude);
        builder.Property(intake => intake.AccuracyMetres);
        builder.Property(intake => intake.CapturedAtUtc);
        builder.Property(intake => intake.DeviceId);
        builder.Property(intake => intake.CreatedAtUtc);
    }
}
