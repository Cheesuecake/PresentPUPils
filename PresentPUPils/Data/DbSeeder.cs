using Microsoft.AspNetCore.Identity;
using PresentPUPils.Models;

namespace PresentPUPils.Data
{
    public static class DbSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles = { "Professor", "Student", "Secretary", "ClassPresident" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Optional default Professor seed account for quick testing
            var defaultProfEmail = "prof.demo@pup.edu.ph";
            var existingProf = await userManager.FindByEmailAsync(defaultProfEmail);
            if (existingProf == null)
            {
                var prof = new ApplicationUser
                {
                    UserName = defaultProfEmail,
                    Email = defaultProfEmail,
                    EmailConfirmed = true,
                    FirstName = "Demo",
                    LastName = "Professor",
                    Faculty = "CCIS",
                    Course = "BSCS",
                    IsAdmin = false
                };

                var result = await userManager.CreateAsync(prof, "Prof@12345");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(prof, "Professor");
                }
            }
        }
    }
}