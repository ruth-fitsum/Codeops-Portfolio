namespace AddisEats.Api.DTOs;

public sealed record PhotoUploadResponse(
    int Id,
    string StoredFileName,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string ReadUrl);
