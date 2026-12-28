using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>Keeps the intakes in one JSON file on this device, next to their photos.</summary>
public sealed class IntakeStore : IDisposable
{
    private const string FileName = "intakes.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>The folder of the file and the photos.</summary>
    public static string Folder { get; } = Path.Combine(FileSystem.AppDataDirectory, "intake");

    private static string FilePath => Path.Combine(Folder, FileName);

    /// <summary>The full path of a photo.</summary>
    /// <param name="photoFile">Its name; null for no photo.</param>
    public static string? PathOf(string? photoFile) => photoFile is null ? null : Path.Combine(Folder, photoFile);

    /// <summary>
    /// Adds an intake. Deletes the photos that no intake uses, such as one of a cancelled intake, and the expired ones.
    /// </summary>
    /// <param name="intake">The intake.</param>
    public async Task AddAsync(IntakeRecord intake)
    {
        await _gate.WaitAsync();
        try
        {
            List<IntakeRecord> intakes = [.. await ReadAsync(), intake];
            await WriteAsync(intakes);
            DeleteUnusedPhotos(intakes);
            DeleteExpiredPhotos(intakes);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Deletes the photos older than <see cref="IntakeSettings.PhotoRetentionDays"/>. The intakes stay as they are; the
    /// pages show the placeholder for a photo that is gone.
    /// </summary>
    public async Task DeleteExpiredPhotosAsync()
    {
        await _gate.WaitAsync();
        try
        {
            DeleteExpiredPhotos(await ReadAsync());
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The latest intake of a parcel.</summary>
    /// <param name="trackingNumber">The parcel.</param>
    /// <returns>Null when it was never received on this device.</returns>
    public async Task<IntakeRecord?> GetLatestAsync(string trackingNumber)
    {
        await _gate.WaitAsync();
        try
        {
            return (await ReadAsync())
                .Where(intake => intake.TrackingNumber == trackingNumber)
                .MaxBy(intake => intake.ReceivedAtUtc);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The intakes of one day, the earliest first.</summary>
    /// <param name="day">The day, in the time zone of this device.</param>
    /// <returns>An empty list when nothing was received that day.</returns>
    public async Task<IReadOnlyList<IntakeRecord>> GetOfDayAsync(DateOnly day)
    {
        await _gate.WaitAsync();
        try
        {
            return [.. (await ReadAsync())
                .Where(intake => DateOnly.FromDateTime(intake.ReceivedAtUtc.ToLocalTime()) == day)
                .OrderBy(intake => intake.ReceivedAtUtc)];
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    private static async Task<List<IntakeRecord>> ReadAsync()
    {
        if (!File.Exists(FilePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(FilePath);
        return await JsonSerializer.DeserializeAsync<List<IntakeRecord>>(stream, Json) ?? [];
    }

    // Writes a second file and then swaps, so a crash in between can't leave half a file.
    private static async Task WriteAsync(List<IntakeRecord> intakes)
    {
        Directory.CreateDirectory(Folder);
        var temporary = FilePath + ".tmp";
        await using (var stream = File.Create(temporary))
        {
            await JsonSerializer.SerializeAsync(stream, intakes, Json);
        }

        File.Move(temporary, FilePath, overwrite: true);
    }

    private static void DeleteUnusedPhotos(List<IntakeRecord> intakes)
    {
        var used = intakes.Select(intake => intake.PhotoFile).Append(FileName).ToHashSet();
        foreach (var path in Directory.EnumerateFiles(Folder).Where(path => !used.Contains(Path.GetFileName(path))))
        {
            File.Delete(path);
        }
    }

    private static void DeleteExpiredPhotos(List<IntakeRecord> intakes)
    {
        var oldest = DateTime.UtcNow.AddDays(-IntakeSettings.PhotoRetentionDays);
        var expired = intakes
            .Where(intake => intake.ReceivedAtUtc < oldest)
            .Select(intake => PathOf(intake.PhotoFile))
            .Where(File.Exists)
            .OfType<string>();
        foreach (var path in expired)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException exception)
            {
                // Windows keeps a photo that is on the screen; the next start tries again.
                Trace.TraceWarning($"An expired photo was not deleted: {exception.Message}");
            }
        }
    }
}
