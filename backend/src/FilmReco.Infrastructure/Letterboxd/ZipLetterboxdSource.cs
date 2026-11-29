using System.Globalization;
using System.IO.Compression;
using CsvHelper;
using CsvHelper.Configuration;
using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using Microsoft.Extensions.Options;

namespace FilmReco.Infrastructure.Letterboxd;

/// <summary>
/// Lit l'export ZIP de Letterboxd entièrement en mémoire, sans rien extraire sur le disque.
/// Seuls les CSV attendus sont lus, par nom exact, avec des limites de taille (fichier et total décompressé)
/// pour se protéger des archives piégées (« zip bombs »).
/// </summary>
internal sealed class ZipLetterboxdSource(IOptions<LetterboxdImportOptions> options) : ILetterboxdSource
{
    internal const string WatchedFile = "watched.csv";
    internal const string RatingsFile = "ratings.csv";
    internal const string DiaryFile = "diary.csv";
    internal const string WatchlistFile = "watchlist.csv";

    private static readonly CsvConfiguration CsvConfig = new(CultureInfo.InvariantCulture)
    {
        MissingFieldFound = null,
        HeaderValidated = null,
        BadDataFound = null,
        DetectDelimiter = false,
    };

    private readonly LetterboxdImportOptions _options = options.Value;

    public async Task<LetterboxdExport> ReadAsync(Stream archive, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archive);

        ZipArchive zip;
        try
        {
            zip = new ZipArchive(archive, ZipArchiveMode.Read, leaveOpen: true);
        }
        catch (InvalidDataException)
        {
            throw new InvalidInputException("Le fichier n'est pas une archive ZIP valide.");
        }

        using (zip)
        {
            var budget = new UncompressedBudget(_options.MaxTotalUncompressedBytes);

            var watched = await ReadCsvAsync(zip, WatchedFile, budget, row => new LetterboxdWatched(
                Name(row), Year(row), Text(row, "Letterboxd URI"), Date(row, "Date")), cancellationToken);

            var ratings = await ReadCsvAsync(zip, RatingsFile, budget, row => Rating(row, "Rating") is { } rating
                ? new LetterboxdRating(Name(row), Year(row), Text(row, "Letterboxd URI"), rating, Date(row, "Date"))
                : null, cancellationToken);

            var diary = await ReadCsvAsync(zip, DiaryFile, budget, row => new LetterboxdDiaryEntry(
                Name(row), Year(row), Date(row, "Watched Date") ?? Date(row, "Date"), Rating(row, "Rating")), cancellationToken);

            var watchlist = await ReadCsvAsync(zip, WatchlistFile, budget, row => new LetterboxdWatchlistItem(
                Name(row), Year(row), Text(row, "Letterboxd URI")), cancellationToken);

            if (watched is null && ratings is null && diary is null && watchlist is null)
            {
                throw new InvalidInputException(
                    "Ce ZIP ne ressemble pas à un export Letterboxd : aucun des fichiers watched.csv, ratings.csv, diary.csv ou watchlist.csv n'a été trouvé.");
            }

            return new LetterboxdExport(watched ?? [], ratings ?? [], diary ?? [], watchlist ?? [], watchlist is not null);
        }
    }

    private async Task<List<T>?> ReadCsvAsync<T>(
        ZipArchive zip,
        string fileName,
        UncompressedBudget budget,
        Func<CsvReader, T?> map,
        CancellationToken cancellationToken)
        where T : class
    {
        // GetEntry compare le chemin exact : pas de recherche dans les sous-dossiers ni de nom approchant.
        var entry = zip.GetEntry(fileName);
        if (entry is null)
        {
            return null;
        }

        if (entry.Length > _options.MaxEntryBytes)
        {
            throw new InvalidInputException($"Le fichier {fileName} est trop volumineux.");
        }

        using var content = await ReadBoundedAsync(entry, budget, cancellationToken);
        using var reader = new StreamReader(content);
        using var csv = new CsvReader(reader, CsvConfig);

        var rows = new List<T>();
        if (!await csv.ReadAsync() || !csv.ReadHeader())
        {
            return rows;
        }

        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (rows.Count >= _options.MaxRowsPerFile)
            {
                throw new InvalidInputException($"Le fichier {fileName} contient trop de lignes.");
            }

            if (string.IsNullOrWhiteSpace(csv.GetField("Name")))
            {
                continue;
            }

            if (map(csv) is { } item)
            {
                rows.Add(item);
            }
        }

        return rows;
    }

    /// <summary>
    /// Décompresse une entrée en mémoire en s'arrêtant dès qu'une limite est dépassée.
    /// On ne fait pas confiance à la taille annoncée dans l'en-tête ZIP, qui peut être falsifiée.
    /// </summary>
    private async Task<MemoryStream> ReadBoundedAsync(ZipArchiveEntry entry, UncompressedBudget budget, CancellationToken cancellationToken)
    {
        var output = new MemoryStream();
        await using var input = await entry.OpenAsync(cancellationToken);
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length + read > _options.MaxEntryBytes || !budget.TryConsume(read))
            {
                await output.DisposeAsync();
                throw new InvalidInputException("L'archive est trop volumineuse une fois décompressée.");
            }

            output.Write(buffer, 0, read);
        }

        output.Position = 0;
        return output;
    }

    private static string Name(CsvReader row) => row.GetField("Name")!.Trim();

    private static string? Text(CsvReader row, string column) =>
        row.TryGetField<string>(column, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static int? Year(CsvReader row) =>
        int.TryParse(Text(row, "Year"), NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year is > 1800 and < 2200
            ? year
            : null;

    private static DateOnly? Date(CsvReader row, string column) =>
        DateOnly.TryParseExact(Text(row, column), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static decimal? Rating(CsvReader row, string column) =>
        decimal.TryParse(Text(row, column), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var rating)
        && rating is >= 0.5m and <= 5m && rating * 2 == decimal.Truncate(rating * 2)
            ? rating
            : null;

    private sealed class UncompressedBudget(long remaining)
    {
        public bool TryConsume(long bytes)
        {
            remaining -= bytes;
            return remaining >= 0;
        }
    }
}
