using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class SocialAccount
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Provider { get; set; } = null!;

    public string ProviderUserId { get; set; } = null!;

    public string? ProviderEmail { get; set; }

    public string? AccessToken { get; set; }

    public string? RefreshToken { get; set; }

    public DateTime? TokenExpiresAt { get; set; }

    public DateTime? LinkedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
