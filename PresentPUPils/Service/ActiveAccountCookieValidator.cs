using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PresentPUPils.Models;

namespace PresentPUPils.Services
{
    public static class ActiveAccountCookieValidator
    {
        // Wrap the existing callback so Identity's security-stamp validation
        // and any other cookie checks configured by the project remain intact.
        public static void Attach(CookieAuthenticationOptions options)
        {
            var previousValidation = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                if (previousValidation != null)
                    await previousValidation(context);

                if (context.Principal?.Identity?.IsAuthenticated != true)
                    return;

                var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await userManager.GetUserAsync(context.Principal);
                if (user == null || user.IsDeleted)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                }
            };
        }
    }
}
