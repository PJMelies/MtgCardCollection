namespace MtgCardCollection.Core.Entities;

/// <summary>An external identity (e.g. Google <c>sub</c>) linked to an <see cref="AppUser"/>.</summary>
public class UserLogin
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public required string Provider { get; set; }

    public required string ProviderKey { get; set; }
}
