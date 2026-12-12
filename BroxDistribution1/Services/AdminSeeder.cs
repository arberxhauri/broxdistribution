using BroxDistribution1.Models;
using BroxDistribution1.Repositories;

namespace BroxDistribution1.Services;

/// <summary>
/// Creates the first admin account and applies an optional password reset, both from configuration.
/// Passwords come from environment variables (Admin__SeedPassword, Admin__ResetPassword), never from source code.
/// </summary>
public static class AdminSeeder
{
    private const string DefaultUsername = "admin";
    private const string DefaultEmail = "admin@broxdistribution.com";

    public static async Task SeedAsync(AdminRepository admins, IConfiguration configuration)
    {
        var username = configuration["Admin:Username"] ?? DefaultUsername;
        var existing = (await admins.GetAllAsync()).ToList();

        if (existing.Count == 0)
        {
            await CreateFirstAdminAsync(admins, configuration, username);
            return;
        }

        var resetPassword = configuration["Admin:ResetPassword"];
        if (!string.IsNullOrEmpty(resetPassword))
        {
            await ResetPasswordAsync(admins, existing, username, resetPassword);
        }
    }

    private static async Task CreateFirstAdminAsync(AdminRepository admins, IConfiguration configuration, string username)
    {
        var seedPassword = configuration["Admin:SeedPassword"];
        if (string.IsNullOrEmpty(seedPassword))
        {
            Console.WriteLine("⚠️ No admin exists and Admin__SeedPassword is not set. No admin was created.");
            return;
        }

        await admins.AddAsync(new Admin
        {
            Username = username,
            Email = configuration["Admin:Email"] ?? DefaultEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(seedPassword),
            CreatedAt = DateTime.Now
        });
        Console.WriteLine($"✅ Admin user created: {username}");
    }

    private static async Task ResetPasswordAsync(AdminRepository admins, List<Admin> existing, string username, string newPassword)
    {
        var target = existing.FirstOrDefault(a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase));
        if (target is null)
        {
            Console.WriteLine($"⚠️ Admin__ResetPassword is set, but no admin named '{username}' exists. Nothing changed.");
            return;
        }

        target.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await admins.UpdateAsync(target);
        Console.WriteLine($"🔑 Password reset for admin '{username}'. Remove Admin__ResetPassword from the environment now.");
    }
}
