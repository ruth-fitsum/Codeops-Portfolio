namespace AddisEats.Api.Storage;

public sealed record StoredFileMetadata(
    string Bucket,
    string StoredFileName,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string RelativePath);

public interface IFileStorage
{
    Task<StoredFileMetadata> SaveAsync(
        string bucket,
        Stream content,
        string originalFileName,
        string declaredContentType,
        string? existingStoredFileName = null,
        CancellationToken cancellationToken = default);

    Task<(Stream Content, string ContentType, string DownloadFileName)?> OpenReadAsync(
        string bucket,
        string storedFileName,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string bucket,
        string storedFileName,
        CancellationToken cancellationToken = default);
}
