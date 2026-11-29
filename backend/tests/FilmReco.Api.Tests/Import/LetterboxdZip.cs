using System.IO.Compression;
using System.Text;

namespace FilmReco.Api.Tests.Import;

/// <summary>Construit en mémoire un ZIP au format de l'export Letterboxd.</summary>
public static class LetterboxdZip
{
    public const string Watched = """
        Date,Name,Year,Letterboxd URI
        2023-01-02,Heat,1995,https://boxd.it/aaa
        2023-02-03,Spirited Away,2001,https://boxd.it/bbb
        2023-03-04,Dune,1984,https://boxd.it/ccc
        2023-04-05,Un film introuvable,1999,https://boxd.it/ddd
        """;

    public const string Ratings = """
        Date,Name,Year,Letterboxd URI,Rating
        2023-01-02,Heat,1995,https://boxd.it/aaa,4.5
        2023-02-03,Spirited Away,2001,https://boxd.it/bbb,5
        """;

    public const string Diary = """
        Date,Name,Year,Letterboxd URI,Rating,Rewatch,Tags,Watched Date
        2023-01-02,Heat,1995,https://boxd.it/x1,4.5,,,2023-01-01
        """;

    public const string Watchlist = """
        Date,Name,Year,Letterboxd URI
        2023-05-06,Parasite,2019,https://boxd.it/eee
        """;

    public static byte[] Create(params (string Name, string Content)[] files)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                var entry = zip.CreateEntry(name);
                using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
                writer.Write(content);
            }
        }

        return buffer.ToArray();
    }

    public static byte[] Default() => Create(
        ("watched.csv", Watched),
        ("ratings.csv", Ratings),
        ("diary.csv", Diary),
        ("watchlist.csv", Watchlist),
        ("profile.csv", "Username\nguillaume"));
}
