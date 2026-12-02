namespace TaskManagement.Application.DTOs;

public sealed record RegisterRequest(string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record UserResponse(Guid Id, string Email, DateTimeOffset CreatedAt);
public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAt, UserResponse User);
