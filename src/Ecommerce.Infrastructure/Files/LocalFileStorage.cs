using Ecommerce.Application.Common;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Files;

/// <summary>
/// Where uploaded files live. RootPath: the folder on the server's disk (Storage:UploadsPath; default "uploads"
/// beside the app). RequestPath: the URL path the API serves them from. PublicBaseUrl (Storage:PublicBaseUrl,
/// optional): saved addresses start with it instead of RequestPath, for example when files move behind a CDN.
/// </summary>
public sealed record FileStorageOptions(string RootPath, string RequestPath, string? PublicBaseUrl)
{
    public const string DefaultRequestPath = "/uploads";
    public string AddressPrefix => (PublicBaseUrl ?? RequestPath).TrimEnd('/');
}

/// <summary>Saves files in a folder on the API server's disk; the API serves that folder at RequestPath.</summary>
public sealed class LocalFileStorage(FileStorageOptions options, ILogger<LocalFileStorage> logger) : IFileStorage
{
    public async Task<string> SaveAsync(byte[] content, string folder, string extension, CancellationToken ct)
    {
        var parts = folder.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(p => !p.All(char.IsAsciiLetterOrDigit)))
            throw new ArgumentException("Folder must be letters and digits separated by '/'.", nameof(folder));
        if (extension is not (".jpg" or ".png" or ".webp"))
            throw new ArgumentException("Unsupported extension.", nameof(extension));

        var directory = Path.Combine([options.RootPath, .. parts]);
        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension; // never the uploaded file's own name
        await using (var file = new FileStream(Path.Combine(directory, name), FileMode.CreateNew, FileAccess.Write,
                         FileShare.None, 81920, useAsync: true))
            await file.WriteAsync(content, ct);
        return $"{options.AddressPrefix}/{string.Join('/', parts)}/{name}";
    }

    public Task DeleteAsync(string address, CancellationToken ct)
    {
        var prefix = options.AddressPrefix + "/";
        if (!address.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return Task.CompletedTask;
        var root = Path.GetFullPath(options.RootPath);
        var path = Path.GetFullPath(Path.Combine(root, address[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask; // outside the uploads folder: never touch it
        try
        {
            File.Delete(path);
        }
        catch (IOException e)
        {
            logger.LogWarning(e, "Could not delete uploaded file {Address}", address);
        }
        return Task.CompletedTask;
    }
}
