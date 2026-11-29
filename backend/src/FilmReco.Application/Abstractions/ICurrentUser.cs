using FilmReco.Domain.Common;

namespace FilmReco.Application.Abstractions;

/// <summary>
/// Utilisateur courant. Renvoie un utilisateur fixe tant qu'il n'y a pas d'authentification ;
/// sera branché sur l'auth (cookie ou OAuth) lors de la mise en ligne.
/// </summary>
public interface ICurrentUser
{
    UserId Id { get; }
}
