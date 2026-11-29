namespace FilmReco.Domain.Common;

/// <summary>
/// Identifiant d'un utilisateur. Toutes les données utilisateur portent un UserId,
/// même tant que l'application n'a qu'un seul utilisateur.
/// </summary>
public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
