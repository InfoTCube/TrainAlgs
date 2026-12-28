using API.Entities;
using API.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace API.Data;
public static class Seed
{
    public static async Task SeedRoles(RoleManager<AppRole> roleManager) 
    {
        if(await roleManager.Roles.AnyAsync()) return;

        var roles = new List<AppRole> 
        {
            new AppRole{Name = "Member"},
            new AppRole{Name = "Moderator"},
            new AppRole{Name = "Admin"}
        };
            
        foreach (var role in roles)
        {
            await roleManager.CreateAsync(role);
        }
    }

    /// <summary>Makes an existing account an admin. Never creates one, so nobody gets in with a default password.</summary>
    public static async Task MakeAdmin(UserManager<AppUser> userManager, string? username, ILogger logger)
    {
        if(string.IsNullOrWhiteSpace(username)) return;

        var user = await userManager.FindByNameAsync(username.Trim());
        if(user is null)
        {
            logger.LogWarning("AdminUsername is set, but there is no such account. Sign up first, then restart the API");
            return;
        }
        if(await userManager.IsInRoleAsync(user, "Admin")) return;

        var result = await userManager.AddToRoleAsync(user, "Admin");
        if(!result.Succeeded) throw new InvalidOperationException($"Could not make the admin: {result}");
    }
}