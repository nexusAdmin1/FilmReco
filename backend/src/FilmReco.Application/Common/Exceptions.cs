namespace FilmReco.Application.Common;

/// <summary>La ressource demandée n'existe pas (ou n'appartient pas à l'utilisateur courant). → 404</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Entrée utilisateur invalide (fichier corrompu, film inexistant…). → 400</summary>
public sealed class InvalidInputException(string message) : Exception(message);
