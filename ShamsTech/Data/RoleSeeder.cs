
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using ShamsTech.Models;

namespace ShamsTech.Data
{
    public static class RoleSeeder
    {
        public static async Task SeedIdentityAsync(
            IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var services = scope.ServiceProvider;

            // Services from ASP.NET Identity
            var roleManager = services.GetRequiredService<
                RoleManager<IdentityRole>>(); //مسؤول عن إنشاء الأدوار 

            var userManager = services.GetRequiredService<
                UserManager<ApplicationUser>>(); //مسؤول عن إنشاء المستخدمين وإدارة حساباتهم

            var configuration = services.GetRequiredService<
                IConfiguration>();

            // 1. Create Roles
            string[] roles =
            {
                "Admin",
                "Customer",
                "EnergyCompany",
                "Supplier"
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(  
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new Exception(string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                    }
                }
            }

            // 2. Get Admin Data
            var adminEmail = configuration["AdminUser:Email"];
            var adminPassword = configuration["AdminUser:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) ||
                string.IsNullOrWhiteSpace(adminPassword))
            {
                throw new Exception("Admin credentials are missing.");
            }

            // 3. Check if Admin User Exists  يبحث إذا حساب الأدمن موجود مسبقًا
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,

                    // Temporary for initial setup only.
                    // Real email confirmation will be configured later.
                    EmailConfirmed = true
                };

                var createUserResult = await userManager.CreateAsync(
    adminUser, adminPassword);

                if (!createUserResult.Succeeded)
                {
                    foreach (var error in createUserResult.Errors)
                    {
                        Console.WriteLine($"USER ERROR CODE: {error.Code}");
                        Console.WriteLine($"USER ERROR: {error.Description}");
                    }

                    throw new Exception("Failed to create Admin user.");
                }
            }

            // 4. Assign Admin Role
            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                var result = await userManager.AddToRoleAsync(
                    adminUser, "Admin");

                if (!result.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        result.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
/* CreateAsync	ينشئ حسابًا جديدًا ويحفظ كلمة المرور بشكل آمن
IsInRoleAsync	يفحص إذا المستخدم عنده دور Admin
AddToRoleAsync	يربط المستخدم بدور Admin */