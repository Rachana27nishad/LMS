
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

// Database Connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

// Identity Configuration
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Database Migration, Roles and SuperAdmin
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var dbContext =
        services.GetRequiredService<ApplicationDbContext>();

    await dbContext.Database.MigrateAsync();

    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles =
    {
        "SuperAdmin",
        "Admin",
        "Teacher",
        "Student"
    };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result =
                await roleManager.CreateAsync(new IdentityRole(role));

            if (!result.Succeeded)
                throw new Exception($"Unable to create role: {role}");
        }
    }

    // Create SuperAdmin Account
    var userManager =
        services.GetRequiredService<UserManager<ApplicationUser>>();

    string adminEmail =
        builder.Configuration["SuperAdmin:Email"] ?? "anshrr@gmail.com";

    var superAdmin =
        await userManager.FindByEmailAsync(adminEmail);

    if (superAdmin == null)
    {
        string? adminPassword =
            builder.Configuration["SuperAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new Exception(
                "SuperAdmin password is not configured.");
        }

        superAdmin = new ApplicationUser
        {
            FullName = "Super Admin",
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            Role = "SuperAdmin"
        };

        var createResult =
            await userManager.CreateAsync(superAdmin, adminPassword);

        if (!createResult.Succeeded)
        {
            var errors = string.Join(
                ", ",
                createResult.Errors.Select(e => e.Description));

            throw new Exception(
                "SuperAdmin creation failed: " + errors);
        }
    }

    if (!await userManager.IsInRoleAsync(
        superAdmin, "SuperAdmin"))
    {
        var roleResult =
            await userManager.AddToRoleAsync(
                superAdmin, "SuperAdmin");

        if (!roleResult.Succeeded)
            throw new Exception("Unable to assign SuperAdmin role.");
    }
}

// HTTP Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
