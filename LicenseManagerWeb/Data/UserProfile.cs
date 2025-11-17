using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class UserProfile
{
    public int UserId { get; set; }

    public string? Address { get; set; }

    public string? Company { get; set; }

    public string? JobTitle { get; set; }

    public string? Website { get; set; }

    public string? Bio { get; set; }

    public string? Timezone { get; set; }

    public string? Preferences { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
