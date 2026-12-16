using System.Text;
using Company.SampleService.Application.Abstractions.Authentication;
using Company.SampleService.Application.Settings;
using Company.SampleService.Infrastructure.Auth.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Company.SampleService.Infrastructure.Auth.DependencyInjection;

public static class DependencyInjection
{
    /// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
    private const int MinimumSecretKeyBytes = 32;

    public static IServiceCollection AddAuthInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(settings => Encoding.UTF8.GetByteCount(settings.SecretKey) >= MinimumSecretKeyBytes, $"JwtSettings:SecretKey must be configured with at least {MinimumSecretKeyBytes} bytes.")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Issuer), "JwtSettings:Issuer must be configured.")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Audience), "JwtSettings:Audience must be configured.")
            .ValidateOnStart();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>(ConfigureJwtBearer);

        services.AddScoped<IPasswordEncrypterService, PasswordEncrypterService>();

        services.AddScoped<ITokenProviderService, TokenProviderService>();

        services.AddScoped<ILoggedUserService, LoggedUserService>();

        return services;
    }

    private static void ConfigureJwtBearer(JwtBearerOptions options, IOptions<JwtSettings> jwtOptions)
    {
        var jwtSettings = jwtOptions.Value;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    }
}
