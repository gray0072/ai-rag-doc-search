using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DocSearch.Infrastructure.Identity;

/// <summary>Registers the users (I18, ADR-0015).</summary>
public static class IdentitySetup
{
    /// <summary>
    /// ASP.NET Core Identity core services with the EF Core stores in <see cref="DocSearchDbContext"/>, the sign-in
    /// manager, roles, the admin account options and seeder, and the access lists (<see cref="AccessAdmin"/>). The
    /// authentication cookie is configured by the API host.
    /// </summary>
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.TryAddSingleton(TimeProvider.System);

        services.AddIdentityCore<AppUser>(ConfigureIdentity)
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<DocSearchDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddOptions<AdminAccountOptions>().Bind(configuration.GetSection(AdminAccountOptions.SectionName));
        services.AddScoped<AdminAccountSeeder>();
        services.TryAddScoped<AccessAdmin>();
        return services;
    }

    /// <summary>
    /// Password rules follow NIST SP 800-63B: a minimum length and no composition rules (they do not make passwords
    /// stronger, only harder to remember). Lockout slows down password guessing. Emails are not confirmed (no mail
    /// sender), so an email is only a login name.
    /// </summary>
    internal static void ConfigureIdentity(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = AuthLimits.PasswordMinLength;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.SignIn.RequireConfirmedEmail = false;
    }
}
