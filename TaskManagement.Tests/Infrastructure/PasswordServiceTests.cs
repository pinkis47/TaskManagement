using FluentAssertions;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.Tests.Infrastructure;

public sealed class PasswordServiceTests
{
    private readonly Pbkdf2PasswordService _passwords = new();

    [Fact]
    public void Hash_uses_a_random_salt_and_verifies_the_password()
    {
        var first = _passwords.Hash("correct horse battery staple");
        var second = _passwords.Hash("correct horse battery staple");

        first.Should().NotBe(second);
        _passwords.Verify("correct horse battery staple", first).Should().BeTrue();
        _passwords.Verify("wrong password", first).Should().BeFalse();
    }

    [Fact]
    public void Hash_rejects_password_longer_than_the_supported_limit()
    {
        var act = () => _passwords.Hash(new string('x', 129));
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("v1.1.a.b")]
    [InlineData("v1.600000.!!!!.!!!!")]
    public void Verify_rejects_malformed_hash(string hash) =>
        _passwords.Verify("password", hash).Should().BeFalse();
}
