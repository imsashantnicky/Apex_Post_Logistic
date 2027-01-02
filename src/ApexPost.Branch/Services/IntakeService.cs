using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApexPost.Branch.Data;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>Saves the intakes in the database and looks after their photos, which are files.</summary>
/// <param name="intakes">The saved intakes.</param>
/// <param name="outbox">Saves a new intake and sends it.</param>
/// <param name="folder">The folder of the photos.</param>
public sealed class IntakeService(IIntakeRepository intakes, OutboxService outbox, string folder) : IDisposable
{
    private const string OldFileName = "intakes.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _isMoved;

    /// <summary>The folder of the photos.</summary>
    public static string Folder => Path.Combine(FileSystem.AppDataDirectory, "intake");

    private string OldFile => Path.Combine(folder, OldFileName);

    /// <summary>The full path of a photo.</summary>
    /// <param name="photoFile">Its name; null for no photo.</param>
    public static string? PathOf(string? photoFile) => photoFile is null ? null : Path.Combine(Folder, photoFile);

    /// <summary>
    /// Adds an intake. Deletes the photos that no intake uses, such as one of a cancelled intake, and the expired ones.
    /// </summary>
    /// <param name="intake">The intake.</param>
    public async Task AddAsync(IntakeRecord intake)
    {
        await MoveOldFileAsync();
        await outbox.AddIntakeAsync(intake);
        var all = await intakes.GetAllAsync();
        DeleteUnusedPhotos(all);
        DeleteExpiredPhotos(all);
    }

    /// <summary>
    /// Deletes the photos older than <see cref="IntakeSettings.PhotoRetentionDays"/>. The intakes stay as they are; the
    /// pages show the placeholder for a photo that is gone.
    /// </summary>
    public async Task DeleteExpiredPhotosAsync()
    {
        await MoveOldFileAsync();
        DeleteExpiredPhotos(await intakes.GetAllAsync());
    }

    /// <summary>The latest intake of a parcel.</summary>
    /// <param name="trackingNumber">The parcel.</param>
    /// <returns>Null when it was never received on this device.</returns>
    public async Task<IntakeRecord?> GetLatestAsync(string trackingNumber)
    {
        await MoveOldFileAsync();
        var all = await intakes.GetOfParcelAsync(trackingNumber);
        return all.Count == 0 ? null : all[^1];
    }

    /// <summary>The intakes of one day, the earliest first.</summary>
    /// <param name="day">The day, in the time zone of this device.</param>
    /// <returns>An empty list when nothing was received that day.</returns>
    public async Task<IReadOnlyList<IntakeRecord>> GetOfDayAsync(DateOnly day)
    {
        await MoveOldFileAsync();
        return await intakes.GetBetweenAsync(StartOf(day), StartOf(day.AddDays(1)));
    }

    /// <summary>Calls back after an intake was saved, until the result is disposed.</summary>
    /// <param name="changed">What to do.</param>
    public IDisposable Watch(Action changed) => intakes.Watch(changed);

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    private static DateTime StartOf(DateOnly day) =>
        day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();

    // Week 9 kept the intakes in a JSON file. They get fixed ids, so when the app stops before the file is deleted, the
    // next start writes the same documents again and no intake twice. A file that can't be read stays where it is.
    private async Task MoveOldFileAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_isMoved)
            {
                return;
            }

            _isMoved = true;
            if (File.Exists(OldFile))
            {
                var old = await ReadOldFileAsync();
                await intakes.SaveAsync(old.Index().ToDictionary(item => $"week9-{item.Index}", item => item.Item));
                File.Delete(OldFile);
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"The intakes of Week 9 were not moved: {exception.GetType().Name}");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<IntakeRecord>> ReadOldFileAsync()
    {
        await using var stream = File.OpenRead(OldFile);
        return await JsonSerializer.DeserializeAsync<List<IntakeRecord>>(stream, Json) ?? [];
    }

    private void DeleteUnusedPhotos(IReadOnlyList<IntakeRecord> all)
    {
        // The photos of an old file that could not be read are still needed.
        if (!Directory.Exists(folder) || File.Exists(OldFile))
        {
            return;
        }

        var used = all.Select(intake => intake.PhotoFile).ToHashSet();
        foreach (var path in Directory.EnumerateFiles(folder).Where(path => !used.Contains(Path.GetFileName(path))))
        {
            File.Delete(path);
        }
    }

    private void DeleteExpiredPhotos(IReadOnlyList<IntakeRecord> all)
    {
        var oldest = DateTime.UtcNow.AddDays(-IntakeSettings.PhotoRetentionDays);
        var expired = all
            .Where(intake => intake.ReceivedAtUtc < oldest && intake.PhotoFile is not null)
            .Select(intake => Path.Combine(folder, intake.PhotoFile!))
            .Where(File.Exists);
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
