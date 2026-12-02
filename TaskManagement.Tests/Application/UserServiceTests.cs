using AutoMapper;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Mapping;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Tests.Application;

public sealed class UserServiceTests
{
    [Fact]
    public async Task RegisterAsync_rejects_an_existing_email_case_insensitively()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(x => x.GetByEmailAsync("ALREADY@EXAMPLE.COM", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppUser("already@example.com", "hash", DateTimeOffset.UtcNow));
        var service = new UserService(users.Object, Mock.Of<IPasswordService>(), Mock.Of<ITokenService>(),
            new MapperConfiguration(config => config.AddProfile<TaskMappingProfile>(), NullLoggerFactory.Instance).CreateMapper(), new RegisterValidator(), new LoginValidator());

        var act = () => service.RegisterAsync(new RegisterRequest("Already@example.com", "Passw0rd!"), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        users.Verify(x => x.AddAsync(It.IsAny<AppUser>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_rejects_invalid_credentials_with_generic_message()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(x => x.GetByEmailAsync("USER@EXAMPLE.COM", It.IsAny<CancellationToken>())).ReturnsAsync((AppUser?)null);
        var service = new UserService(users.Object, Mock.Of<IPasswordService>(), Mock.Of<ITokenService>(),
            new MapperConfiguration(config => config.AddProfile<TaskMappingProfile>(), NullLoggerFactory.Instance).CreateMapper(), new RegisterValidator(), new LoginValidator());

        var act = () => service.LoginAsync(new LoginRequest("user@example.com", "Passw0rd!"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("Email or password is incorrect.");
    }
}
