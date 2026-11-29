using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Settings;

public sealed record PlatformsView(IReadOnlyList<WatchProvider> Available, IReadOnlyList<int> Selected);

/// <summary>Mes plateformes de streaming (pour le filtre « dispo sur mes plateformes »).</summary>
public sealed class PlatformSettings(IFilmRecoDb db, IFilmCatalog catalog, ICurrentUser currentUser)
{
    public async Task<PlatformsView> GetAsync(CancellationToken cancellationToken)
    {
        var available = await Tmdb.OrEmptyAsync(() => catalog.GetProvidersAsync(cancellationToken));
        return new PlatformsView(available, await SelectedAsync(cancellationToken));
    }

    public async Task<PlatformsView> SetAsync(IReadOnlyList<int> providerIds, CancellationToken cancellationToken)
    {
        if (providerIds is null || providerIds.Count > UserSettings.MaxProviders)
            throw new InvalidInputException("Liste de plateformes invalide.");

        var available = await catalog.GetProvidersAsync(cancellationToken);
        if (providerIds.Any(id => available.All(p => p.Id != id)))
            throw new InvalidInputException("Plateforme inconnue.");

        var settings = await db.UserSettings.FirstOrDefaultAsync(s => s.UserId == currentUser.Id, cancellationToken);
        if (settings is null)
        {
            settings = new UserSettings(currentUser.Id);
            db.UserSettings.Add(settings);
        }

        settings.SetProviders(providerIds);
        await db.SaveChangesAsync(cancellationToken);
        return new PlatformsView(available, settings.ProviderIds);
    }

    public async Task<IReadOnlyList<int>> SelectedAsync(CancellationToken cancellationToken) =>
        (await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == currentUser.Id, cancellationToken))?.ProviderIds ?? [];

    /// <summary>Plateformes à filtrer, ou null si le filtre est désactivé ou qu'aucune plateforme n'est choisie.</summary>
    public async Task<IReadOnlySet<int>?> FilterAsync(bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        if (!onlyMyPlatforms) return null;
        var selected = await SelectedAsync(cancellationToken);
        return selected.Count == 0 ? null : selected.ToHashSet();
    }
}
