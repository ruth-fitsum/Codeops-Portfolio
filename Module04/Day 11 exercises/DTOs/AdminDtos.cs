namespace AddisEats.Api.DTOs;

/// <summary>Successful response from the protected administrative dashboard.</summary>
/// <param name="Message">Confirmation message; example Admin dashboard reached.</param>
public sealed record AdminDashboardResponse(string Message);
