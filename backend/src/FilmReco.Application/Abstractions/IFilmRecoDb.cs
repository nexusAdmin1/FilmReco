using FilmReco.Domain.Films;
using FilmReco.Domain.Friends;
using FilmReco.Domain.Library;
using FilmReco.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Abstractions;

/// <summary>Accès aux données, implémenté par le DbContext d'Infrastructure.</summary>
public interface IFilmRecoDb
{
    DbSet<Film> Films { get; }
    DbSet<LibraryEntry> LibraryEntries { get; }
    DbSet<FilmMark> FilmMarks { get; }
    DbSet<UserSettings> UserSettings { get; }
    DbSet<FriendProfile> Friends { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
