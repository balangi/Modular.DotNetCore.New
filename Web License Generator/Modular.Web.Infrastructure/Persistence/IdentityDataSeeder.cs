using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Modular.Web.Infrastructure.Runtime.Identity;

namespace Modular.Web.Infrastructure.Persistence
{
    public static class IdentityDataSeeder
    {
        public static async Task SeedRolesAndUsersAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // ۱. تعریف سطوح و نقش‌های سیستم
            string[] roles = new[] { "Administrator", "FederationManager", "Accountant", "PublicUser" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new ApplicationRole(role));
                }
            }

            // ۲. ساخت کاربر سطح مدیر کل (Admin)
            await CreateUserWithRoleAsync(
                userManager,
                userName: "admin@system.local",
                email: "admin@system.local",
                password: "Admin@Password123!",
                role: "Administrator"
            );

            // ۳. ساخت کاربر سطح فدراسیون ورزشی (Federation)
            await CreateUserWithRoleAsync(
                userManager,
                userName: "federation@system.local",
                email: "federation@system.local",
                password: "Federation@123!",
                role: "FederationManager"
            );

            // ۴. ساخت کاربر سطح حسابداری (Accounting)
            await CreateUserWithRoleAsync(
                userManager,
                userName: "accountant@system.local",
                email: "accountant@system.local",
                password: "Accountant@123!",
                role: "Accountant"
            );
        }

        private static async Task CreateUserWithRoleAsync(
            UserManager<ApplicationUser> userManager,
            string userName,
            string email,
            string password,
            string role)
        {
            var existingUser = await userManager.FindByNameAsync(userName);
            if (existingUser == null)
            {
                var user = new ApplicationUser
                {
                    UserName = userName,
                    Email = email,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }
            else
            {
                // اطمینان از اینکه نقش به کاربر داده شده است
                if (!await userManager.IsInRoleAsync(existingUser, role))
                {
                    await userManager.AddToRoleAsync(existingUser, role);
                }
            }
        }
    }
}
