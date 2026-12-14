namespace Ecommerce.Application.Common;

/// <summary>
/// Stores uploaded files (such as product images) and returns the address saved in the database.
/// The address is what the frontend shows: a path under the API (for example /uploads/products/5/x.jpg) or a full
/// URL when a public base address is configured.
/// </summary>
public interface IFileStorage
{
    /// <summary>Saves the bytes under a new random name in folder and returns its address.</summary>
    Task<string> SaveAsync(byte[] content, string folder, string extension, CancellationToken ct);

    /// <summary>Deletes a file saved by this storage. Addresses it did not create (old links) are ignored.</summary>
    Task DeleteAsync(string address, CancellationToken ct);
}

/// <summary>Image types accepted for upload, recognised from the file's first bytes (not its name).</summary>
public static class ImageFiles
{
    public const int MaxBytes = 5 * 1024 * 1024;

    /// <summary>The file extension for a JPEG, PNG or WebP image, or null for anything else.</summary>
    public static string? Extension(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return ".jpg";
        if (data.Length >= 8 && data[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }
}
