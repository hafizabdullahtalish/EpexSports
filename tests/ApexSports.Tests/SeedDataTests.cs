using ApexSports.Data;
using ApexSports.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApexSports.Tests;

/// <summary>
/// Executes the real seed code end to end on SQLite in-memory (EnsureCreated
/// instead of the SQL Server migrations) so a broken seed can never ship
/// silently again. Also proves seeding is idempotent on a second run.
/// </summary>
public class SeedDataTests
{
    [Fact]
    public async Task Seed_CreatesCatalogUsersOrderAndReview_AndIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
        services.AddIdentity<ApplicationUser, IdentityRole>(o =>
        {
            o.Password.RequiredLength = 8;
            o.User.RequireUniqueEmail = true;
        }).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        // Seed twice: first run creates everything, second must change nothing.
        for (var run = 0; run < 2; run++)
        {
            using var scope = provider.CreateScope();
            await SeedData.InitializeAsync(scope.ServiceProvider, runMigrations: false);
        }

        using var verify = provider.CreateScope();
        var db2 = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(7, await db2.Categories.CountAsync());
        Assert.Equal(18, await db2.Products.CountAsync());
        Assert.True(await db2.ProductVariants.CountAsync() >= 30);
        Assert.Equal(2, await db2.Users.CountAsync());
        Assert.Equal(2, await db2.Roles.CountAsync());
        Assert.Equal(1, await db2.Addresses.CountAsync());
        Assert.Equal(1, await db2.Orders.CountAsync());
        Assert.Equal(1, await db2.OrderItems.CountAsync());
        Assert.Equal(1, await db2.Reviews.CountAsync());
        Assert.All(await db2.Products.ToListAsync(),
            p => Assert.StartsWith("/images/products/", p.ImagePath));

        var users = verify.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await users.FindByEmailAsync("admin@apexsports.local");
        Assert.NotNull(admin);
        Assert.True(await users.IsInRoleAsync(admin!, "Admin"));
        Assert.True(await users.CheckPasswordAsync(admin!, "Admin@123"));
    }
}
