using AutoMapper;
using FluentValidation;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Application.Services;

public sealed class UserService(IUserRepository users, IPasswordService passwords, ITokenService tokens, IMapper mapper, IValidator<RegisterRequest> registerValidator, IValidator<LoginRequest> loginValidator) : IUserService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await users.GetByEmailAsync(normalizedEmail, cancellationToken) is not null)
            throw new ConflictException("An account with this email already exists.");

        var user = new AppUser(request.Email, passwords.Hash(request.Password), DateTimeOffset.UtcNow);
        await users.AddAsync(user, cancellationToken);
        await users.SaveChangesAsync(cancellationToken);
        return CreateAuthResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await users.GetByEmailAsync(request.Email.Trim().ToUpperInvariant(), cancellationToken);
        if (user is null || !passwords.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Email or password is incorrect.");
        return CreateAuthResponse(user);
    }

    public async Task<UserResponse> GetCurrentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User not found.");
        return mapper.Map<UserResponse>(user);
    }

    private AuthResponse CreateAuthResponse(AppUser user)
    {
        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, mapper.Map<UserResponse>(user));
    }
}
