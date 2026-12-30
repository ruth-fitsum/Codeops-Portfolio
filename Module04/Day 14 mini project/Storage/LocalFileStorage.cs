using System.Text;
using Day14UploadStorage.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Day14UploadStorage.Storage;

public sealed class StorageOptions
{
    public string RootPath { get; set; } = string.Empty;
    public long MaxMenuPhotoBytes { get; set; } = 5 * 1024 * 1024;
    public long MaxDeliveryConfirmationBytes { get; set; } = 10 * 1024 * 1024;
}

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly StorageOptions _options;
    private readonly ILogger<LocalFileStorage> _logger;

    private static readonly Dictionary<string, (string ContentType, byte[][] Signatures)> AllowedFormats =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = ("image/jpeg", [new byte[] { 0xFF, 0xD8, 0xFF }]),
            [".jpeg"] = ("image/jpeg", [new byte[] { 0xFF, 0xD8, 0xFF }]),
            [".png"] = ("image/png", [new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }]),
            [".webp"] = ("image/webp", [Encoding.ASCII.GetBytes("RIFF")]),
            [".pdf"] = ("application/pdf", [Encoding.ASCII.GetBytes("%PDF-")])
        };

    public LocalFileStorage(
        IOptions<StorageOptions> options,
        IWebHostEnvironment env,
        ILogger<LocalFileStorage> logger)
    {
        _options = options.Value;
        _logger = logger;

        var fullRoot = Path.GetFullPath(_options.RootPath);
        if (!string.IsNullOrWhiteSpace(env.WebRootPath))
        {
            var fullWebRoot = Path.GetFullPath(env.WebRootPath);
            if (fullRoot.StartsWith(fullWebRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Upload storage cannot be inside wwwroot.");
            }
        }

        _rootPath = fullRoot;
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<UploadOutcome<StoredFileResult>> SaveAsync(
        Stream sourceStream,
        string originalFileName,
        string? declaredContentType,
        UploadCategory category,
        string? existingStorageKeyToReplace,
        CancellationToken cancellationToken = default)
    {
        if (sourceStream is null || !sourceStream.CanRead)
        {
            return UploadOutcome<StoredFileResult>.Fail(
                "UPLOAD_EMPTY_FILE", "File stream is missing or unreadable.", StatusCodes.Status400BadRequest);
        }

        var maxBytes = category == UploadCategory.MenuPhoto
            ? _options.MaxMenuPhotoBytes
            : _options.MaxDeliveryConfirmationBytes;

        await using var buffer = new MemoryStream();
        var readBuffer = new byte[81920];
        long totalRead = 0;
        int bytesRead;

        while ((bytesRead = await sourceStream.ReadAsync(readBuffer.AsMemory(0, readBuffer.Length), cancellationToken)) > 0)
        {
            totalRead += bytesRead;
            if (totalRead > maxBytes)
            {
                return UploadOutcome<StoredFileResult>.Fail(
                    "UPLOAD_SIZE_EXCEEDED",
                    $"File exceeds maximum allowed size of {maxBytes} bytes.",
                    StatusCodes.Status413PayloadTooLarge);
            }
            await buffer.WriteAsync(readBuffer.AsMemory(0, bytesRead), cancellationToken);
        }

        if (totalRead == 0)
        {
            return UploadOutcome<StoredFileResult>.Fail(
                "UPLOAD_EMPTY_FILE", "Uploaded file is empty.", StatusCodes.Status400BadRequest);
        }

        var safeDisplayName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeDisplayName))
        {
            safeDisplayName = "upload";
        }

        var ext = Path.GetExtension(safeDisplayName).ToLowerInvariant();
        if (!IsExtensionAllowed(ext, category) || !AllowedFormats.TryGetValue(ext, out var formatRule))
        {
            return UploadOutcome<StoredFileResult>.Fail(
                "UPLOAD_INVALID_EXTENSION", "File extension is not allowed for this upload.", StatusCodes.Status415UnsupportedMediaType);
        }

        if (!string.IsNullOrWhiteSpace(declaredContentType) &&
            !string.Equals(declaredContentType.Split(';')[0].Trim(), formatRule.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            return UploadOutcome<StoredFileResult>.Fail(
                "UPLOAD_INVALID_CONTENT_TYPE", "Content type does not match file format.", StatusCodes.Status415UnsupportedMediaType);
        }

        // Rewind stream before reading file header signature
        buffer.Position = 0;
        var headerLen = formatRule.Signatures.Max(s => s.Length);
        var header = new byte[headerLen];
        var headerRead = await buffer.ReadAsync(header.AsMemory(0, headerLen), cancellationToken);

        if (!MatchesSignature(ext, header.AsSpan(0, headerRead), formatRule.Signatures))
        {
            return UploadOutcome<StoredFileResult>.Fail(
                "UPLOAD_SIGNATURE_MISMATCH", "File content does not match its expected signature.", StatusCodes.Status422UnprocessableEntity);
        }

        // Rewind stream before writing to disk; use GUID filename (never client filename)
        buffer.Position = 0;
        var subfolder = category == UploadCategory.MenuPhoto ? "menu-photos" : "delivery-confirmations";
        var guidName = $"{Guid.NewGuid():N}{ext}";
        var storageKey = $"{subfolder}/{guidName}";
        var targetPath = ResolveSafePath(storageKey);

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

        try
        {
            await using (var fileStream = new FileStream(
                targetPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await buffer.CopyToAsync(fileStream, cancellationToken);
                await fileStream.FlushAsync(cancellationToken);
            }

            if (!string.IsNullOrWhiteSpace(existingStorageKeyToReplace) &&
                !string.Equals(existingStorageKeyToReplace, storageKey, StringComparison.OrdinalIgnoreCase))
            {
                await DeleteIfExistsAsync(existingStorageKeyToReplace, cancellationToken);
            }

            return UploadOutcome<StoredFileResult>.Ok(new StoredFileResult(
                StorageKey: storageKey,
                DisplayName: safeDisplayName,
                ContentType: formatRule.ContentType,
                SizeBytes: totalRead));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist upload for category {Category}", category);
            await DeleteIfExistsAsync(storageKey, CancellationToken.None);
            return UploadOutcome<StoredFileResult>.Fail(
                "STORAGE_FAILURE", "Unable to store uploaded file.", StatusCodes.Status500InternalServerError);
        }
    }

    public Task<UploadOutcome<FileStreamResultItem>> OpenReadAsync(
        string storageKey,
        string displayName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fullPath = ResolveSafePath(storageKey);
            if (!File.Exists(fullPath))
            {
                return Task.FromResult(UploadOutcome<FileStreamResultItem>.Fail(
                    "FILE_NOT_FOUND", "Requested file was not found.", StatusCodes.Status404NotFound));
            }

            var stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);

            return Task.FromResult(UploadOutcome<FileStreamResultItem>.Ok(
                new FileStreamResultItem(stream, contentType, displayName, stream.Length)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open stored file");
            return Task.FromResult(UploadOutcome<FileStreamResultItem>.Fail(
                "STORAGE_FAILURE", "Unable to retrieve file.", StatusCodes.Status500InternalServerError));
        }
    }

    public Task DeleteIfExistsAsync(string? storageKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            return Task.CompletedTask;
        }

        try
        {
            var fullPath = ResolveSafePath(storageKey);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete previous file");
        }

        return Task.CompletedTask;
    }

    private static bool IsExtensionAllowed(string ext, UploadCategory category) =>
        category switch
        {
            UploadCategory.MenuPhoto => ext is ".jpg" or ".jpeg" or ".png" or ".webp",
            UploadCategory.DeliveryConfirmation => ext is ".jpg" or ".jpeg" or ".png" or ".pdf",
            _ => false
        };

    private static bool MatchesSignature(string ext, ReadOnlySpan<byte> header, byte[][] signatures)
    {
        foreach (var sig in signatures)
        {
            if (header.Length >= sig.Length && header[..sig.Length].SequenceEqual(sig))
            {
                if (ext == ".webp")
                {
                    return header.Length >= 12 && header.Slice(8, 4).SequenceEqual("WEBP"u8);
                }
                return true;
            }
        }
        return false;
    }

    private string ResolveSafePath(string storageKey)
    {
        var normalized = storageKey.Replace('\\', '/').TrimStart('/');
        var candidate = Path.GetFullPath(Path.Combine(_rootPath, normalized));
        var rootWithSep = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;

        if (!candidate.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Invalid storage path.");
        }

        return candidate;
    }
}
