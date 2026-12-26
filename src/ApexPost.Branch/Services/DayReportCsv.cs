using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>Writes a day report as CSV.</summary>
public static class DayReportCsv
{
    private const string Header = "time,trackingNumber,condition,location,photo";

    /// <summary>The name of the file, for example "ApexPost-day-report-20260131.csv".</summary>
    /// <param name="report">The report.</param>
    public static string FileNameOf(DayReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return string.Create(CultureInfo.InvariantCulture, $"ApexPost-day-report-{report.Day:yyyyMMdd}.csv");
    }

    /// <summary>Writes the header and one row per intake. The stream stays open.</summary>
    /// <param name="report">The report.</param>
    /// <param name="stream">Where to write.</param>
    public static async Task WriteAsync(DayReport report, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(report);
        await using var writer = new StreamWriter(stream, leaveOpen: true);
        await writer.WriteLineAsync(Header);
        foreach (var intake in report.Intakes)
        {
            await writer.WriteLineAsync(RowOf(intake));
        }
    }

    // The invariant culture keeps the decimal point, whatever the language of the device. The coordinates are in quotes
    // because there is a comma between them; no other field can contain one.
    private static string RowOf(IntakeRecord intake)
    {
        var culture = CultureInfo.InvariantCulture;
        var time = intake.ReceivedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", culture);
        var location = intake.Location is { } place
            ? string.Create(culture, $"\"{place.Latitude:F6}, {place.Longitude:F6}\"")
            : string.Empty;
        var photo = intake.PhotoFile is null ? "no" : "yes";
        return string.Join(',', time, intake.TrackingNumber, intake.Condition, location, photo);
    }
}
