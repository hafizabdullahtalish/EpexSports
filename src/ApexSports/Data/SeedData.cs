using ApexSports.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Data;

public static class SeedData
{
    /// <summary>
    /// Migrates and seeds the database, retrying transient failures (for example
    /// LocalDB still starting on a first F5 run). Each attempt uses a fresh DI scope
    /// so a failed attempt cannot poison the change tracker of the next one.
    /// Throws only after the final attempt fails; the caller logs that error.
    /// </summary>
    public static async Task InitializeWithRetryAsync(IServiceProvider root, ILogger logger, int maxAttempts = 6)
    {
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var scope = root.CreateScope();
                await InitializeAsync(scope.ServiceProvider);
                if (attempt > 1)
                    logger.LogInformation("Database migrate/seed succeeded on attempt {Attempt}.", attempt);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                var delay = TimeSpan.FromSeconds(attempt * 2);
                logger.LogWarning(ex,
                    "Database migrate/seed attempt {Attempt}/{MaxAttempts} failed; retrying in {DelaySeconds}s.",
                    attempt, maxAttempts, delay.TotalSeconds);
                await Task.Delay(delay);
            }
        }
    }

    /// <param name="runMigrations">
    /// True in production (SQL Server migrations). Tests pass false after
    /// EnsureCreated on a different provider (SQLite), where the SQL Server
    /// migration scripts cannot run.
    /// </param>
    public static async Task InitializeAsync(IServiceProvider sp, bool runMigrations = true)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        if (runMigrations) await db.Database.MigrateAsync();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var r in new[] { "Admin", "Customer" })
            if (!await roles.RoleExistsAsync(r))
                Check(await roles.CreateAsync(new IdentityRole(r)), $"create role {r}");

        static void Check(IdentityResult result, string action)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Seed failed to {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        async Task<ApplicationUser> EnsureUser(string email, string name, string password, string role)
        {
            var u = await users.FindByEmailAsync(email);
            if (u is null)
            {
                u = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
                Check(await users.CreateAsync(u, password), $"create user {email}");
            }
            if (!await users.IsInRoleAsync(u, role))
                Check(await users.AddToRoleAsync(u, role), $"add {email} to role {role}");
            return u;
        }
        await EnsureUser("admin@apexsports.local", "Apex Admin", "Admin@123", "Admin");
        var customer = await EnsureUser("customer@demo.local", "Demo Customer", "Customer@123", "Customer");

        if (!await db.Products.AnyAsync())
        {
            // Reuse categories if a previous partial run already created them.
            var cats = await db.Categories.ToArrayAsync();
            if (cats.Length == 0)
            {
                cats = new[]
                {
                new Category { Name = "Cricket", Description = "Bats, balls, pads and protective gear.", ImagePath = "/images/products/cricket-bat.svg" },
                new Category { Name = "Football", Description = "Match balls, boots and training gear.", ImagePath = "/images/products/football.svg" },
                new Category { Name = "Gym & Fitness", Description = "Weights, benches and home-gym essentials.", ImagePath = "/images/products/dumbbells.svg" },
                new Category { Name = "Running", Description = "Running shoes and performance apparel.", ImagePath = "/images/products/running-shoes.svg" },
                new Category { Name = "Racquet Sports", Description = "Tennis, badminton and squash equipment.", ImagePath = "/images/products/tennis-racket.svg" },
                new Category { Name = "Outdoor & Cycling", Description = "Helmets, cycles accessories and outdoor gear.", ImagePath = "/images/products/cycle-helmet.svg" },
                new Category { Name = "Accessories", Description = "Bags, bottles, gloves and everyday add-ons.", ImagePath = "/images/products/gym-bag.svg" },
            };
                db.Categories.AddRange(cats);
                await db.SaveChangesAsync();
            }
            int Cat(string n) => cats.First(c => c.Name == n).Id;

            Product P(string name, string brand, string sport, SkillLevel skill, string cat, decimal price, decimal? compare,
                string img, string desc, bool featured, params (string size, string colour, int stock, decimal adj)[] variants) => new()
            {
                Name = name, Brand = brand, Sport = sport, SkillLevel = skill, CategoryId = Cat(cat),
                Price = price, CompareAtPrice = compare, ImagePath = img, Description = desc, IsFeatured = featured,
                Variants = variants.Select(v => new ProductVariant { SizeLabel = v.size, Colour = v.colour, Stock = v.stock, PriceAdjustment = v.adj }).ToList()
            };

            var products = new List<Product>
            {
                P("Pro English Willow Cricket Bat","Apex Pro","Cricket",SkillLevel.Pro,"Cricket",24999,31999,"/images/products/cricket-bat.svg","Grade-1 English willow, thick edges and a balanced pick-up for match play.",true,("SH","Natural",14,0),("Harrow","Natural",8,-2000)),
                P("Leather Cricket Ball — Pack of 3","Apex Pro","Cricket",SkillLevel.Intermediate,"Cricket",3499,4299,"/images/products/cricket-ball.svg","Hand-stitched leather balls with a pronounced seam for swing.",false,("156g","Red",40,0),("156g","White",35,0)),
                P("Batting Pads & Gloves Set","GuardX","Cricket",SkillLevel.Beginner,"Cricket",7999,null,"/images/products/cricket-pads.svg","Lightweight pads and padded gloves for safe net sessions.",false,("Mens","White",18,0),("Youth","White",12,-1000)),
                P("FIFA-Size Match Football","Strike","Football",SkillLevel.Intermediate,"Football",5499,6999,"/images/products/football.svg","Thermally bonded size-5 match ball with textured grip.",true,("Size 5","White/Orange",30,0),("Size 4","White/Orange",22,-500)),
                P("Firm-Ground Football Boots","Strike","Football",SkillLevel.Pro,"Football",12999,15999,"/images/products/football-boots.svg","Lightweight synthetic upper with conical studs for firm ground.",true,("UK 8","Black/Orange",10,0),("UK 9","Black/Orange",12,0),("UK 10","Black/Orange",7,0)),
                P("Adjustable Dumbbell Pair 20kg","IronCore","Gym & Fitness",SkillLevel.Intermediate,"Gym & Fitness",18999,22999,"/images/products/dumbbells.svg","Space-saving adjustable dumbbells, 2.5–20kg per hand.",true,("20kg Pair","Black",9,0),("10kg Pair","Black",14,-6000)),
                P("Cast Iron Kettlebell","IronCore","Gym & Fitness",SkillLevel.Beginner,"Gym & Fitness",6499,null,"/images/products/kettlebell.svg","Powder-coated cast iron with a wide competition handle.",false,("8kg","Black",20,0),("12kg","Black",16,1500),("16kg","Black",11,3000)),
                P("Non-Slip Yoga & Exercise Mat 6mm","FlexFit","Gym & Fitness",SkillLevel.Beginner,"Gym & Fitness",2999,3999,"/images/products/yoga-mat.svg","6mm cushioned TPE mat with carry strap, sweat resistant.",false,("183cm","Navy",45,0),("183cm","Teal",38,0)),
                P("Carbon-Plate Racing Shoes","Velocity","Running",SkillLevel.Pro,"Running",27999,33999,"/images/products/running-shoes.svg","Nitrogen-infused foam with a full carbon plate for race day.",true,("UK 8","Volt",8,0),("UK 9","Volt",11,0),("UK 10","Volt",6,0)),
                P("Everyday Trainer Shoes","Velocity","Running",SkillLevel.Beginner,"Running",11999,14999,"/images/products/trainer-shoes.svg","Soft EVA midsole and breathable mesh for daily kilometres.",false,("UK 8","Grey",16,0),("UK 9","Grey",19,0),("UK 10","Grey",13,0)),
                P("Graphite Tennis Racket 300g","AceLine","Racquet Sports",SkillLevel.Intermediate,"Racquet Sports",21499,25999,"/images/products/tennis-racket.svg","100 sq.in. graphite frame, balanced for power and control.",true,("Grip 2","Blue",9,0),("Grip 3","Blue",7,0)),
                P("Carbon Badminton Racket","AceLine","Racquet Sports",SkillLevel.Beginner,"Racquet Sports",8999,10999,"/images/products/badminton-racket.svg","4U carbon shaft with isometric head for a bigger sweet spot.",false,("4U G5","Red",24,0)),
                P("Feather Shuttlecocks — Tube of 12","AceLine","Racquet Sports",SkillLevel.Intermediate,"Racquet Sports",4499,null,"/images/products/shuttlecock.svg","Tournament-grade feather shuttles, speed 77.",false,("Speed 77","White",50,0)),
                P("Aero Cycle Helmet","TrailHead","Outdoor & Cycling",SkillLevel.Intermediate,"Outdoor & Cycling",9999,12499,"/images/products/cycle-helmet.svg","MIPS-style liner, 18 vents and dial-fit retention.",true,("M 55-58cm","Matte Black",15,0),("L 58-61cm","Matte Black",10,0)),
                P("Insulated Steel Bottle 1L","TrailHead","Accessories",SkillLevel.Beginner,"Accessories",2499,3199,"/images/products/bottle.svg","Keeps drinks cold 24 hours, leak-proof flip cap.",false,("1L","Steel Blue",60,0),("750ml","Steel Blue",55,-400)),
                P("40L Training Gym Bag","Apex Pro","Accessories",SkillLevel.Beginner,"Accessories",6999,8999,"/images/products/gym-bag.svg","Separate shoe garage, padded straps and water-resistant shell.",false,("40L","Black/Orange",21,0)),
                P("Weightlifting Gloves","IronCore","Gym & Fitness",SkillLevel.Beginner,"Gym & Fitness",1999,2599,"/images/products/gym-gloves.svg","Padded palm with wrist support for heavy sessions.",false,("M","Black",34,0),("L","Black",29,0)),
                P("Resistance Bands Set of 5","FlexFit","Gym & Fitness",SkillLevel.Beginner,"Gym & Fitness",3499,4499,"/images/products/resistance-bands.svg","Five loop bands from light to extra-heavy with carry pouch.",false,("Set of 5","Multi",42,0)),
            };
            db.Products.AddRange(products);
            await db.SaveChangesAsync();

        }

        if (!await db.Addresses.AnyAsync(a => a.UserId == customer.Id))
        {
            db.Addresses.Add(new Address { UserId = customer.Id, FullName = "Demo Customer", Phone = "0300-1234567", Line1 = "12 Stadium Road", City = "Lahore", PostalCode = "54000", IsDefault = true });
            await db.SaveChangesAsync();
        }
        if (!await db.Orders.AnyAsync())
        {
            var bat = await db.Products.Include(p => p.Variants).OrderBy(p => p.Id).FirstAsync(); var variant = bat.Variants.OrderBy(v => v.Id).First();
            var order = new Order
            {
                OrderNumber = "AS-20261201-100001", UserId = customer.Id, Status = OrderStatus.Delivered,
                Subtotal = bat.Price, DeliveryFee = 0, Total = bat.Price, PaymentStatus = "Paid",
                ShipFullName = "Demo Customer", ShipPhone = "0300-1234567", ShipLine1 = "12 Stadium Road",
                ShipCity = "Lahore", ShipPostalCode = "54000", CreatedAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                Items = new List<OrderItem> { new() { ProductId = bat.Id, VariantId = variant.Id, ProductName = bat.Name, VariantLabel = variant.Label, UnitPrice = bat.Price, Quantity = 1 } }
            };
            db.Orders.Add(order);
            db.Reviews.Add(new Review { ProductId = bat.Id, UserId = customer.Id, Rating = 5, Title = "Superb pick-up", Comment = "Balanced beautifully and the middle is huge. Best bat I have used at this price.", IsApproved = true });
            await db.SaveChangesAsync();
        }
    }
}
