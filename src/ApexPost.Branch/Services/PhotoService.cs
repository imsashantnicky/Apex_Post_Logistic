using ApexPost.Branch.Models;
using Microsoft.Maui.Graphics.Platform;

namespace ApexPost.Branch.Services;

/// <summary>Takes or picks the photo of a parcel and saves a small version in the intake folder.</summary>
public static class PhotoService
{
    private const int FullQuality = 100;

    /// <summary>Gets one photo.</summary>
    /// <param name="useCamera">True to take it with the camera, false to pick an image file.</param>
    /// <param name="keepOriginal">
    /// True to save the full-size original too. The small version is then made from that same photo here and not by
    /// MediaPicker, which hands over only one of the two.
    /// </param>
    /// <returns>The saved photo, or null when the user cancelled.</returns>
    public static async Task<IntakePhoto?> GetAsync(bool useCamera, bool keepOriginal)
    {
        var options = keepOriginal
            ? new MediaPickerOptions { CompressionQuality = FullQuality }
            : new MediaPickerOptions
            {
                MaximumWidth = IntakeSettings.MaximumPhotoPixels,
                MaximumHeight = IntakeSettings.MaximumPhotoPixels,
                CompressionQuality = IntakeSettings.PhotoQuality,
                RotateImage = true,
            };
        var result = useCamera
            ? await MediaPicker.Default.CapturePhotoAsync(options)
            : (await MediaPicker.Default.PickPhotosAsync(options)).FirstOrDefault();
        if (result is null)
        {
            return null;
        }

        Directory.CreateDirectory(IntakeService.Folder);
        var name = Guid.NewGuid().ToString("N");
        if (!keepOriginal)
        {
            var fileName = name + Path.GetExtension(result.FileName);
            return new IntakePhoto(fileName, await SaveAsync(result, fileName), OriginalBytes: null);
        }

        var originalName = $"{name}-original{Path.GetExtension(result.FileName)}";
        var originalBytes = await SaveAsync(result, originalName);
        return new IntakePhoto($"{name}.jpg", await ShrinkAsync(originalName, $"{name}.jpg"), originalBytes);
    }

    /// <summary>Deletes a photo that is not wanted.</summary>
    /// <param name="fileName">Its name.</param>
    public static void Delete(string fileName) => File.Delete(PathOf(fileName));

    private static async Task<long> SaveAsync(FileResult result, string fileName)
    {
        await using var source = await result.OpenReadAsync();
        await using var target = File.Create(PathOf(fileName));
        await source.CopyToAsync(target);
        return target.Length;
    }

    private static async Task<long> ShrinkAsync(string originalName, string fileName)
    {
        await using var source = File.OpenRead(PathOf(originalName));
        using var original = new PlatformImageLoadingService().FromStream(source);
        using var small = original.Downsize(IntakeSettings.MaximumPhotoPixels);
        await using var target = File.Create(PathOf(fileName));
        await small.SaveAsync(target, ImageFormat.Jpeg, IntakeSettings.PhotoQuality / (float)FullQuality);
        return target.Length;
    }

    private static string PathOf(string fileName) => Path.Combine(IntakeService.Folder, fileName);
}
