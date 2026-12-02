using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Interfaces;

public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(AppUser user);
}
