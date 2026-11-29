using FilmReco.Domain.Common;

namespace FilmReco.Domain.Settings;

/// <summary>Préférences d'un utilisateur. Pour l'instant : ses plateformes de streaming.</summary>
public sealed class UserSettings
{
    public const int MaxProviders = 30;

    private List<int> _providerIds = [];

    private UserSettings() { } // EF Core

    public UserSettings(UserId userId) => UserId = userId;

    public UserId UserId { get; private set; }

    /// <summary>Identifiants TMDB des plateformes auxquelles l'utilisateur est abonné.</summary>
    public IReadOnlyList<int> ProviderIds
    {
        get => _providerIds;
        private set => _providerIds = [.. value];
    }

    public void SetProviders(IEnumerable<int> providerIds)
    {
        ArgumentNullException.ThrowIfNull(providerIds);
        var ids = providerIds.Distinct().ToList();
        if (ids.Count > MaxProviders || ids.Any(id => id <= 0))
        {
            throw new ArgumentException("Liste de plateformes invalide.", nameof(providerIds));
        }

        _providerIds = ids;
    }
}
