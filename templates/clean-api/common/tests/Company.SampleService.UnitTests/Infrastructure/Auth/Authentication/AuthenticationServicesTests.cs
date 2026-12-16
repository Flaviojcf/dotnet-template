using System.IdentityModel.Tokens.Jwt;
using Company.SampleService.Application.Settings;
using Company.SampleService.Infrastructure.Auth.Authentication;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace Company.SampleService.UnitTests.Infrastructure.Auth.Authentication;

public sealed class AuthenticationServicesTests
{
    private static readonly JwtSettings Settings = new()
    {
        SecretKey = "unit-tests-signing-key-0123456789abcdef",
        Issuer = "Company.SampleService",
        Audience = "Company.SampleService.Client",
        AccessTokenExpirationMinutes = 30
    };

    [Fact]
    public void Given_User_When_Generate_Then_ShouldIssueATokenWithTheUserClaims()
    {
        // Arrange
        var userId = Guid.NewGuid();

        var sut = new TokenProviderService(Options.Create(Settings));

        // Act
        var token = new JwtSecurityTokenHandler().ReadJwtToken(sut.Generate(userId, "user@example.com", "admin"));

        // Assert
        token.Issuer.Should().Be(Settings.Issuer);

        token.Audiences.Should().ContainSingle().Which.Should().Be(Settings.Audience);

        token.Claims.Should().Contain(claim => claim.Value == userId.ToString());

        token.Claims.Should().Contain(claim => claim.Value == "admin");

        token.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(30), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Given_Password_When_EncryptedAndValidated_Then_OnlyTheOriginalPasswordMatches()
    {
        // Arrange
        var sut = new PasswordEncrypterService();

        // Act
        var hash = sut.Encrypt("correct horse battery staple");

        // Assert
        hash.Should().NotBe("correct horse battery staple");

        sut.IsValid("correct horse battery staple", hash).Should().BeTrue();

        sut.IsValid("wrong password", hash).Should().BeFalse();
    }
}
