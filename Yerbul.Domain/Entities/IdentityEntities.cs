namespace Yerbul.Domain.Entities;
using Yerbul.Domain.Enums;

public class User {
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "user"; // EnumMember string map
    public string PreferredLang { get; set; } = "tr";
    public bool EmailConfirmed { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>Embedded in every JWT; changing it signs out every existing session (migration 024).</summary>
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
}

public class Profile {
    public int Id { get; set; }
    public int UserId { get; set; }
    public int MembershipNumber { get; set; }
    public string AccountType { get; set; } = "individual";
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? TaxNumber { get; set; }
    public string? TaxOffice { get; set; }
    public string? TaxCity { get; set; }
    public string? TcKimlikNo { get; set; }
    public string? BusinessType { get; set; }
    public string? Preferences { get; set; } // JSON
    public string? AvatarKey { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
