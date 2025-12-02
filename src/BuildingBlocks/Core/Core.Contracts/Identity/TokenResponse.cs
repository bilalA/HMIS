namespace Core.Contracts.Identity;

public sealed record TokenResponse(string AccessToken, DateTime ExpiresAtUtc);
