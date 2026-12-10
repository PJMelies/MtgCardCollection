namespace MtgCardCollection.Core.Entities;

public class AppUser
{
    public int Id { get; set; }

    public required string Email { get; set; }

    public required string DisplayName { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime LastLoginUtc { get; set; }

    public List<UserLogin> Logins { get; set; } = [];
}
