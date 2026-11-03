using PetCare.Data.Seed;

namespace PetCare.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var db = sp.GetRequiredService<ApplicationDbContext>();

        // Use migrations when they exist; otherwise fall back to creating the schema from the model
        // so the project still runs before `dotnet ef migrations add InitialCreate` has been executed.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
        {
            logger.LogWarning("No EF Core migrations found - creating the schema with EnsureCreated. Run 'dotnet ef migrations add InitialCreate' for production use.");
            await db.Database.EnsureCreatedAsync();
        }

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        await SeedAdminAsync(sp, logger);
        await SeedSettingsAsync(db);
        await SeedArticlesAsync(db);
    }

    private static async Task SeedAdminAsync(IServiceProvider sp, ILogger logger)
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No admin seeded. Set Seed:AdminEmail and Seed:AdminPassword using user-secrets or environment variables.");
            return;
        }

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await users.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true, IsVerified = true,
                FullName = config["Seed:AdminName"] ?? "PetCare Administrator"
            };
            var result = await users.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Could not create admin: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }
        }
        if (!await users.IsInRoleAsync(admin, AppRoles.Admin))
            await users.AddToRoleAsync(admin, AppRoles.Admin);
    }

    private static async Task SeedSettingsAsync(ApplicationDbContext db)
    {
        var existing = await db.SystemSettings.Select(s => s.Key).ToListAsync();
        foreach (var (key, value) in SettingKeys.Defaults)
            if (!existing.Contains(key))
                db.SystemSettings.Add(new SystemSetting { Key = key, Value = value });
        await db.SaveChangesAsync();
    }

    private static async Task SeedArticlesAsync(ApplicationDbContext db)
    {
        if (await db.CareArticles.AnyAsync()) return;
        db.CareArticles.AddRange(SeedArticles.Create());
        await db.SaveChangesAsync();
    }
}
