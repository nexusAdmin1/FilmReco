using FilmReco.Domain.Common;

namespace FilmReco.Application.Abstractions;

/// <summary>File de travail : demande le rapprochement TMDB, en tâche de fond, des films en attente d'un utilisateur.</summary>
public interface IMatchingQueue
{
    void Enqueue(UserId userId);
}
