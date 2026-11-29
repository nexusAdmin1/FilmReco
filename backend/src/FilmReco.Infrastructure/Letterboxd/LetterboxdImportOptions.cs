namespace FilmReco.Infrastructure.Letterboxd;

public sealed class LetterboxdImportOptions
{
    public const string SectionName = "LetterboxdImport";

    /// <summary>Taille maximale du ZIP envoyé.</summary>
    public long MaxArchiveBytes { get; set; } = 25 * 1024 * 1024;

    /// <summary>Taille maximale d'un CSV une fois décompressé.</summary>
    public long MaxEntryBytes { get; set; } = 20 * 1024 * 1024;

    /// <summary>Taille maximale totale des CSV lus une fois décompressés.</summary>
    public long MaxTotalUncompressedBytes { get; set; } = 50 * 1024 * 1024;

    /// <summary>Nombre maximal de lignes lues par CSV.</summary>
    public int MaxRowsPerFile { get; set; } = 50_000;
}
