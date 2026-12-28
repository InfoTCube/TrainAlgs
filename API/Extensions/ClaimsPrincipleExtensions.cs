using System.Security.Claims;

namespace API.Extensions;
public static class ClaimsPrincipleExtensions
{
    public static string GetUsername(this ClaimsPrincipal user) 
    {
        return user.FindFirst(ClaimTypes.Name)?.Value;
    }
    public static bool IsModerator(this ClaimsPrincipal user) => user.IsInRole("Moderator") || user.IsInRole("Admin");

    public static int GetUserId(this ClaimsPrincipal user) 
    {
        return int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value);
    }
}