using FluentAssertions;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Validators;

namespace TaskManagement.Tests.Application;

public sealed class UserValidationTests
{
    private readonly RegisterValidator _validator = new();

    [Theory]
    [InlineData("user@example.com", "12345678", true)]
    [InlineData("not-an-email", "12345678", false)]
    [InlineData("user@example.com", "1234567", false)]
    [InlineData("user@example.com", "123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789", false)]
    public async Task Registration_enforces_email_and_password_bounds(string email, string password, bool expectedValid)
    {
        var result = await _validator.ValidateAsync(new RegisterRequest(email, password));
        result.IsValid.Should().Be(expectedValid);
    }
}
