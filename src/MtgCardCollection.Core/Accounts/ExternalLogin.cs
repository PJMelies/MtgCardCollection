namespace MtgCardCollection.Core.Accounts;

/// <summary>A verified identity returned by an external provider.</summary>
public sealed record ExternalLogin(string Provider, string ProviderKey, string Email, string DisplayName);
