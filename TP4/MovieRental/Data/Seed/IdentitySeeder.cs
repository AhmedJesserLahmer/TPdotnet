using Microsoft.AspNetCore.Identity;
using MovieRental.Identity;

namespace MovieRental.Data.Seed;

// II.3 : roles Admin / Customer + compte admin. Le mot de passe vient de la configuration
// (User Secrets en dev, variable d'environnement Seed__AdminPassword dans Docker), jamais du code.
public static class IdentitySeeder
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";

    public static async Task SeedAsync(IServiceProvider sp, IConfiguration config, ILogger logger)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Admin, Customer })
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));
        }

        var email = config["Seed:AdminEmail"] ?? "admin@movierental.local";
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminPassword absent : compte admin non créé (dotnet user-secrets set \"Seed:AdminPassword\" ...)");
            return;
        }

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, City = "Tunis" };
            var res = await users.CreateAsync(admin, password);
            if (!res.Succeeded)
            {
                logger.LogError("Création admin impossible : {Errors}", string.Join("; ", res.Errors.Select(e => e.Description)));
                return;
            }
        }
        if (!await users.IsInRoleAsync(admin, Admin))
            await users.AddToRoleAsync(admin, Admin);
    }
}
