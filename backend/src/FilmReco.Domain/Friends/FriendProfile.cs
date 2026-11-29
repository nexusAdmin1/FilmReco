using FilmReco.Domain.Common;

namespace FilmReco.Domain.Friends;

/// <summary>
/// Un ami dont j'ai importé l'export Letterboxd, pour la « soirée à deux ».
/// Sa bibliothèque est rangée sous un identifiant à part (<see cref="LibraryUserId"/>) :
/// tout le pipeline d'import et de rapprochement TMDB est réutilisé tel quel, et ses films ne se mélangent jamais aux miens.
/// </summary>
public sealed class FriendProfile
{
    public const int MaxNameLength = 60;

    private FriendProfile() { } // EF Core

    public FriendProfile(UserId ownerId, string name, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (name.Length > MaxNameLength)
        {
            throw new ArgumentException($"Le nom ne doit pas dépasser {MaxNameLength} caractères.", nameof(name));
        }

        Id = Guid.NewGuid();
        OwnerId = ownerId;
        Name = name;
        LibraryUserId = new UserId(Guid.NewGuid());
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    /// <summary>L'utilisateur qui a ajouté cet ami.</summary>
    public UserId OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Identifiant sous lequel sont rangées les entrées Letterboxd de l'ami.</summary>
    public UserId LibraryUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
