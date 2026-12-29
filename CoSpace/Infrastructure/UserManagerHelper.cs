using System.Security.Claims;

namespace CoSpace.Infrastructure;

public static class UserManagerHelper
{
    /// <summary>Identyfikator zalogowanego użytkownika z ciasteczka (bez zapytania do bazy).</summary>
    public static string? Id(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);
}
