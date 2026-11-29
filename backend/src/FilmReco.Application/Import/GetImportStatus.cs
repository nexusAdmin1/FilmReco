using FilmReco.Application.Abstractions;
using FilmReco.Domain.Library;
using Microsoft.EntityFrameworkCore;

namespace FilmReco.Application.Import;

public sealed record ImportStatus(int Total, int Pending, int Matched, int Unmatched, int Ignored);

public sealed class GetImportStatus(IFilmRecoDb db, ICurrentUser currentUser)
{
    public async Task<ImportStatus> HandleAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var counts = await db.LibraryEntries
            .Where(e => e.UserId == userId)
            .GroupBy(e => e.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        int Count(MatchStatus s) => counts.GetValueOrDefault(s);

        return new ImportStatus(
            Total: counts.Values.Sum(),
            Pending: Count(MatchStatus.Pending),
            Matched: Count(MatchStatus.Matched) + Count(MatchStatus.ManuallyMatched),
            Unmatched: Count(MatchStatus.Unmatched),
            Ignored: Count(MatchStatus.Ignored));
    }
}
