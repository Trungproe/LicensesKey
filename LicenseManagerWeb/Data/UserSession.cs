using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class UserSession
{
    public long Id { get; set; }

    public int UserId { get; set; }

    public string SessionToken { get; set; } = null!;

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
