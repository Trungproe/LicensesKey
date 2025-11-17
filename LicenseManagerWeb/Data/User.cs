using System;
using System.Collections.Generic;

namespace LicenseManagerWeb.Data;

public partial class User
{
    public int Id { get; set; }

    public string? Username { get; set; }

    public string? FullName { get; set; }

    public string Email { get; set; } = null!;

    public string? PasswordHash { get; set; }

    public string? Salt { get; set; }

    public string? AvatarUrl { get; set; }

    public string? Phone { get; set; }

    public string? Country { get; set; }

    public string? Language { get; set; }

    public string? Role { get; set; }

    public string? Status { get; set; }

    public bool? EmailVerified { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();

    public virtual ICollection<LicenseHistory> LicenseHistories { get; set; } = new List<LicenseHistory>();

    public virtual ICollection<License> Licenses { get; set; } = new List<License>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<SocialAccount> SocialAccounts { get; set; } = new List<SocialAccount>();

    public virtual UserProfile? UserProfile { get; set; }

    public virtual ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();
}
