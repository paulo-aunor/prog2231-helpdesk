using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Data;

/// <summary>
/// Creates the two roles and the built-in Agent account at startup. Idempotent:
/// it checks before it creates, so running it on every boot changes nothing after
/// the first time.
/// </summary>
public static class IdentitySeeder
{
    public const string AgentRole = "Agent";
    public const string CustomerRole = "Customer";

    public const string SeedAgentEmail = "agent@helpdesk.local";
    public const string SeedAgentPassword = "Agent#12345";

    public const string SeedCustomerEmail = "customer@helpdesk.local";
    public const string SeedCustomerPassword = "Customer#12345";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var role in new[] { AgentRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await EnsureUserAsync(userManager, SeedAgentEmail, SeedAgentPassword, AgentRole);

        // A ready-made Customer as well, so the app can be tried from both sides
        // without registering first. Registering still assigns Customer on its own.
        await EnsureUserAsync(userManager, SeedCustomerEmail, SeedCustomerPassword, CustomerRole);
    }

    private static async Task EnsureUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                var errors = string.Join("; ", created.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not seed the {role} account: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }
}
