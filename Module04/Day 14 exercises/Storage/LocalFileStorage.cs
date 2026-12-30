using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace AddisEats.Api.Storage;

public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    // Defaults to a folder outside the project root (../AddisEatsStorage)
    public string RootPath { get; set; } = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "AddisEatsStorage"));
}

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly ILogger<LocalFileStorage> _logger;
    private static readonly ConcurrentDictionary<string, string> _originalNames = new(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly Dictionary<string, string[]> ExtensionContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ["image/jpeg"],
        [".jpeg"] = ["image/jpeg"],
        [".png"] = ["image/png"],
        [".webp"] = ["image/webp"]
    };

    public LocalFileStorage(IConfiguration configuration, ILogger<LocalFileStorage> logger)
    {
        _logger = logger;
        var configuredPath = configuration[$"{FileStorageOptions.SectionName}:RootPath"];
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            _rootPath = Path.GetFullPath(configuredPath);
        }
        else
        {
            // Place storage outside the project directory
            var projectDir = Directory.GetCurrentDirectory();
            _rootPath = Path.GetFullPath(Path.Combine(projectDir, "..", "AddisEatsStorage"));
        }
    }

    public static bool HasValidMagicBytes(Stream stream, string extension, out string detectedContentType)
    {
        detectedContentType = "application/octet-stream";
        if (!stream.CanSeek)
        {
            return false;
        }

        var originalPosition = stream.Position;
        try
        {
            stream.Position = 0;
            Span<byte> header = stackalloc byte[16];
            var bytesRead = stream.Read(header);
            if (bytesRead < 4)
            {
                return false;
            }

            var ext = extension.ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg")
            {
                // JPEG starts with FF D8 FF
                if (bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                {
                    detectedContentType = "image/jpeg";
                    return true;
                }
                return false;
            }

            if (ext == ".png")
            {
                // PNG signature: 89 50 4E 47 0D 0A 1A 0A
                if (bytesRead >= 8 &&
                    header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                    header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
                {
                    detectedContentType = "image/png";
                    return true;
                }
                return false;
            }

            if (ext == ".webp")
            {
                // RIFF....WEBP
                if (bytesRead >= 12 &&
                    header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                    header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P')
                {
                    detectedContentType = "image/webp";
                    return true;
                }
                return false;
            }

            return false;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }

    public static bool IsExtensionAllowed(string extension) => AllowedExtensions.Contains(extension);

    public static bool IsDeclaredContentTypeAllowed(string extension, string declaredContentType)
    {
        if (!ExtensionContentTypes.TryGetValue(extension, out var allowedTypes))
        {
            return false;
        }

        return allowedTypes.Any(t => string.Equals(t, declaredContentType, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<StoredFileMetadata> SaveAsync(
        string bucket,
        Stream content,
        string originalFileName,
        string declaredContentType,
        string? existingStoredFileName = null,
        CancellationToken cancellationToken = default)
    {
        var safeBucket = SanitizeSegment(bucket);
        var bucketDir = Path.GetFullPath(Path.Combine(_rootPath, safeBucket));
        EnsureUnderRoot(bucketDir, _rootPath);
        Directory.CreateDirectory(bucketDir);

        var safeOriginalName = Path.GetFileName(originalFileName);
        var ext = Path.GetExtension(safeOriginalName).ToLowerInvariant();
        var storedFileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.GetFullPath(Path.Combine(bucketDir, storedFileName));
        EnsureUnderRoot(fullPath, bucketDir);

        // Rewind stream before reading so full bytes are written to disk
        if (content.CanSeek)
        {
            content.Position = 0;
        }

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);
        await fileStream.FlushAsync(cancellationToken);

        var fileInfo = new FileInfo(fullPath);
        _originalNames[$"{safeBucket}/{storedFileName}"] = safeOriginalName;

        if (!string.IsNullOrWhiteSpace(existingStoredFileName))
        {
            await DeleteAsync(safeBucket, existingStoredFileName, cancellationToken);
        }

        _logger.LogInformation(
            "Stored file {StoredFileName} in bucket {Bucket} ({SizeBytes} bytes).",
            storedFileName, safeBucket, fileInfo.Length);

        return new StoredFileMetadata(
            Bucket: safeBucket,
            StoredFileName: storedFileName,
            OriginalFileName: safeOriginalName,
            ContentType: declaredContentType,
            SizeBytes: fileInfo.Length,
            RelativePath: Path.Combine(safeBucket, storedFileName));
    }

    public Task<(Stream Content, string ContentType, string DownloadFileName)?> OpenReadAsync(
        string bucket,
        string storedFileName,
        CancellationToken cancellationToken = default)
    {
        var safeBucket = SanitizeSegment(bucket);
        var safeFileName = Path.GetFileName(storedFileName);
        if (!Regex.IsMatch(safeFileName, "^[a-f0-9]{32}\.(jpg|jpeg|png|webp)$", RegexOptions.IgnoreCase))
        {
            return Task.FromResult<(Stream, string, string)?>(null);
        }

        var bucketDir = Path.GetFullPath(Path.Combine(_rootPath, safeBucket));
        var fullPath = Path.GetFullPath(Path.Combine(bucketDir, safeFileName));
        EnsureUnderRoot(fullPath, bucketDir);

        if (!File.Exists(fullPath))
        {
            return Task.FromResult<(Stream, string, string)?>(null);
        }

        var ext = Path.GetExtension(safeFileName).ToLowerInvariant();
        var contentType = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        var originalName = _originalNames.TryGetValue($"{safeBucket}/{safeFileName}", out var orig)
            ? orig
            : safeFileName;

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<(Stream, string, string)?>((stream, contentType, originalName));
    }

    public Task<bool> DeleteAsync(
        string bucket,
        string storedFileName,
        CancellationToken cancellationToken = default)
    {
        var safeBucket = SanitizeSegment(bucket);
        var safeFileName = Path.GetFileName(storedFileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            return Task.FromResult(false);
        }

        var bucketDir = Path.GetFullPath(Path.Combine(_rootPath, safeBucket));
        var fullPath = Path.GetFullPath(Path.Combine(bucketDir, safeFileName));
        EnsureUnderRoot(fullPath, bucketDir);

        _originalNames.TryRemove($"{safeBucket}/{safeFileName}", out _);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted previous file {StoredFileName} from bucket {Bucket}.", safeFileName, safeBucket);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    private static string SanitizeSegment(string value)
    {
        var cleaned = Regex.Replace(value ?? "", "[^A-Za-z0-9_-]", "");
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new ArgumentException("Invalid storage segment.", nameof(value));
        }
        return cleaned;
    }

    private static void EnsureUnderRoot(string candidatePath, string rootPath)
    {
        var normalizedRoot = rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? rootPath
            : rootPath + Path.DirectorySeparatorChar;
        if (!candidatePath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Path escapes configured storage root.");
        }
    }
}
