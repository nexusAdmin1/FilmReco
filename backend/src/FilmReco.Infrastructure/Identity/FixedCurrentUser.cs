using FilmReco.Application.Abstractions;
using FilmReco.Domain.Common;

namespace FilmReco.Infrastructure.Identity;

/// <summary>
/// Utilisateur unique en attendant l'authentification.
/// </summary>
internal sealed class FixedCurrentUser : ICurrentUser
{
    public static readonly UserId DefaultUserId = new(Guid.Parse("00000000-0000-0000-0000-000000000001"));

    public UserId Id => DefaultUserId;
}
