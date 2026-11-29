using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Import;
using FilmReco.Domain.Friends;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Friends;

/// <param name="Pending">Films encore en cours de rapprochement TMDB.</param>
public sealed record FriendView(Guid Id, string Name, int FilmCount, int Matched, int Pending, DateTimeOffset CreatedAt);

/// <summary>Amis pour la « soirée à deux » : ajouter (avec leur export Letterboxd), lister, supprimer.</summary>
public sealed class FriendList(IFilmRecoDb db, ImportLetterboxdExport importer, ICurrentUser currentUser, TimeProvider clock)
{
    public const int MaxFriends = 20;

    public async Task<IReadOnlyList<FriendView>> ListAsync(CancellationToken cancellationToken)
    {
        var friends = await db.Friends.AsNoTracking()
            .Where(f => f.OwnerId == currentUser.Id)
            .ToListAsync(cancellationToken);
        friends = [.. friends.OrderBy(f => f.CreatedAt)]; // SQLite ne sait pas trier les DateTimeOffset
        var libraries = friends.Select(f => f.LibraryUserId).ToList();

        var counts = await db.LibraryEntries.AsNoTracking()
            .Where(e => libraries.Contains(e.UserId))
            .GroupBy(e => new { e.UserId, e.Status })
            .Select(g => new { g.Key.UserId, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return [.. friends.Select(f =>
        {
            var mine = counts.Where(c => c.UserId == f.LibraryUserId).ToList();
            return new FriendView(
                f.Id,
                f.Name,
                mine.Sum(c => c.Count),
                mine.Where(c => c.Status is MatchStatus.Matched or MatchStatus.ManuallyMatched).Sum(c => c.Count),
                mine.Where(c => c.Status == MatchStatus.Pending).Sum(c => c.Count),
                f.CreatedAt);
        })];
    }

    public async Task<FriendView> AddAsync(string name, Stream archive, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > FriendProfile.MaxNameLength)
            throw new InvalidInputException($"Donnez un prénom (1 à {FriendProfile.MaxNameLength} caractères).");

        if (await db.Friends.CountAsync(f => f.OwnerId == currentUser.Id, cancellationToken) >= MaxFriends)
            throw new InvalidInputException($"Vous ne pouvez pas ajouter plus de {MaxFriends} amis.");

        var friend = new FriendProfile(currentUser.Id, name, clock.GetUtcNow());
        db.Friends.Add(friend);

        // L'import enregistre l'ami et ses films ensemble, puis lance le rapprochement TMDB en tâche de fond.
        var summary = await importer.ImportForAsync(friend.LibraryUserId, archive, cancellationToken);
        return new FriendView(friend.Id, friend.Name, summary.FilmsInExport, 0, summary.FilmsInExport, friend.CreatedAt);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var friend = await FindAsync(id, cancellationToken);
        await db.LibraryEntries.Where(e => e.UserId == friend.LibraryUserId).ExecuteDeleteAsync(cancellationToken);
        db.Friends.Remove(friend);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>L'ami, s'il appartient à l'utilisateur courant (sinon 404, sans dire s'il existe).</summary>
    public async Task<FriendProfile> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Friends.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == currentUser.Id, cancellationToken)
        ?? throw new NotFoundException("Ami introuvable.");
}
