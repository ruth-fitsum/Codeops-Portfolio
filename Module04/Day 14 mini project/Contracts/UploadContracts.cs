namespace Day14UploadStorage.Contracts;

public enum UploadCategory
{
    MenuPhoto,
    DeliveryConfirmation
}

public sealed record StoredFileResult(
    string StorageKey,
    string DisplayName,
    string ContentType,
    long SizeBytes
);

public sealed record FileStreamResultItem(
    Stream Content,
    string ContentType,
    string DisplayName,
    long SizeBytes
);

public sealed record UploadError(string Code, string Message, int StatusCode);

public sealed record UploadOutcome<T>(T? Value, UploadError? Error)
{
    public bool IsSuccess => Error is null && Value is not null;

    public static UploadOutcome<T> Ok(T value) => new(value, null);

    public static UploadOutcome<T> Fail(string code, string message, int statusCode)
        => new(default, new UploadError(code, message, statusCode));
}

public interface IFileStorage
{
    Task<UploadOutcome<StoredFileResult>> SaveAsync(
        Stream sourceStream,
        string originalFileName,
        string? declaredContentType,
        UploadCategory category,
        string? existingStorageKeyToReplace,
        CancellationToken cancellationToken = default);

    Task<UploadOutcome<FileStreamResultItem>> OpenReadAsync(
        string storageKey,
        string displayName,
        string contentType,
        CancellationToken cancellationToken = default);

    Task DeleteIfExistsAsync(
        string? storageKey,
        CancellationToken cancellationToken = default);
}
