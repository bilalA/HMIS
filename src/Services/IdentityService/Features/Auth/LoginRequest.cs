namespace IdentityService.Features.Auth;

public sealed record LoginRequest(string Email, string Password);
