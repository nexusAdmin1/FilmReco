namespace FilmReco.Application.Common;

internal static class Tmdb
{
    /// <summary>Une source TMDB en panne ne doit pas faire échouer toute la page : on continue sans elle.</summary>
    public static async Task<T> OrDefaultAsync<T>(Func<Task<T>> call, T fallback)
    {
        try
        {
            return await call();
        }
        catch (HttpRequestException)
        {
            return fallback;
        }
    }

    public static Task<IReadOnlyList<T>> OrEmptyAsync<T>(Func<Task<IReadOnlyList<T>>> call) => OrDefaultAsync(call, []);
}
