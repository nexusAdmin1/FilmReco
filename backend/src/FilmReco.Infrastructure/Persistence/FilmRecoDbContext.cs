using FilmReco.Application.Abstractions;
using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Friends;
using FilmReco.Domain.Library;
using FilmReco.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FilmReco.Infrastructure.Persistence;

public sealed class FilmRecoDbContext(DbContextOptions<FilmRecoDbContext> options) : DbContext(options), IFilmRecoDb
{
    public DbSet<Film> Films => Set<Film>();
    public DbSet<LibraryEntry> LibraryEntries => Set<LibraryEntry>();
    public DbSet<FilmMark> FilmMarks => Set<FilmMark>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<FriendProfile> Friends => Set<FriendProfile>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Les identifiants typés du domaine sont stockés comme de simples colonnes.
        configurationBuilder.Properties<UserId>().HaveConversion<UserIdConverter>();
        configurationBuilder.Properties<TmdbId>().HaveConversion<TmdbIdConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Une classe IEntityTypeConfiguration<T> par entité, dans Persistence/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FilmRecoDbContext).Assembly);
    }

    private sealed class UserIdConverter() : ValueConverter<UserId, Guid>(v => v.Value, v => new UserId(v));

    private sealed class TmdbIdConverter() : ValueConverter<TmdbId, int>(v => v.Value, v => new TmdbId(v));
}
