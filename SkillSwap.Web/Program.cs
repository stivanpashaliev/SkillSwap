using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Seeding;
using SkillSwap.Services.Interfaces;
using SkillSwap.Services.Implementations;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Configure database connection.
            var connectionString = builder.Configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            // Configure ASP.NET Core Identity.
            builder.Services
                .AddDefaultIdentity<ApplicationUser>(options =>
                {
                    // Password settings.
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.Password.RequiredUniqueChars = 4;

                    // Lockout settings.
                    options.Lockout.DefaultLockoutTimeSpan =
                        TimeSpan.FromMinutes(15);

                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.AllowedForNewUsers = true;

                    // User settings.
                    options.User.RequireUniqueEmail = true;

                    // Sign-in settings.
                    options.SignIn.RequireConfirmedAccount = false;
                    options.SignIn.RequireConfirmedEmail = false;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            // Configure authentication cookies.
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "SkillSwap.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;

                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;

                options.LoginPath = "/Identity/Account/Login";
                options.LogoutPath = "/Identity/Account/Logout";
                options.AccessDeniedPath = "/Identity/Account/AccessDenied";
            });

            // Configure authorization policies.
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(UserPolicyName, policy =>
                {
                    policy.RequireAuthenticatedUser();

                    policy.RequireRole(
                        UserRoleName,
                        AdministratorRoleName);
                });

                options.AddPolicy(AdministratorPolicyName, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireRole(AdministratorRoleName);
                });
            });

            // Register MVC services and enable CSRF protection.
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(
                    new AutoValidateAntiforgeryTokenAttribute());
            });

            builder.Services.AddRazorPages();

            // Register application services.
            builder.Services.AddScoped<ISkillService, SkillService>();
            builder.Services.AddScoped<IBookingService, BookingService>();
            builder.Services.AddScoped<ICreditService, CreditService>();
            builder.Services.AddScoped<IReviewService, ReviewService>();
            builder.Services.AddScoped<IFavoriteService, FavoriteService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<IAdminService, AdminService>();
            builder.Services.AddScoped<IAdminModerationService, AdminModerationService>();

            var app = builder.Build();

            // Seed initial application data and Identity roles.
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;

                var dbContext = services
                    .GetRequiredService<ApplicationDbContext>();

                await new ApplicationDbContextSeeder()
                    .SeedAsync(dbContext);

                var roleManager = services
                    .GetRequiredService<RoleManager<IdentityRole>>();

                var userManager = services
                    .GetRequiredService<UserManager<ApplicationUser>>();

                // Load administrator credentials.
                string? adminEmail = null;
                string? adminPassword = null;

                if (app.Environment.IsDevelopment())
                {
                    adminEmail = app.Configuration["Admin:Email"];
                    adminPassword = app.Configuration["Admin:Password"];
                }

                // Seed roles and administrator account.
                await new IdentitySeeder().SeedAsync(
                    roleManager,
                    userManager,
                    adminEmail,
                    adminPassword);

                // Seed demonstration data in Development only.
                if (app.Environment.IsDevelopment() &&
                    app.Configuration.GetValue<bool>("DemoData:Enabled"))
                {
                    string demoPassword =
                        app.Configuration["DemoData:Password"]
                        ?? throw new InvalidOperationException(
                            "Demo data password is not configured.");

                    await new DemoDataSeeder().SeedAsync(
                        dbContext,
                        userManager,
                        demoPassword);
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error/500");
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute("/Error/{0}");

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            await app.RunAsync();
        }
    }
}