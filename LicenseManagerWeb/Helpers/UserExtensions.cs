// Extensions/UserExtensions.cs
using System;
using System.Security.Claims;

namespace LicenseManagerWeb.Extensions
{
    public static class UserExtensions
    {
        public static int? GetUserId(this ClaimsPrincipal user)
        {
            if (user == null) return null;
            var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(idClaim)) return null;
            if (int.TryParse(idClaim, out var id)) return id;
            return null;
        }
    }
}
