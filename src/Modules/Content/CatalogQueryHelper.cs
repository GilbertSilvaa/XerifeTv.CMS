using XerifeTv.CMS.Modules.Content.Dtos.Request;

namespace XerifeTv.CMS.Modules.Content;

public static class CatalogQueryHelper
{
    public const int MaxPageSize = 48;
    public const int DefaultPageSize = 24;

    public static readonly string[] AllowedTypes = ["all", "movie", "series"];
    public static readonly string[] AllowedSorts = ["recent", "oldest", "imdb", "title", "seasons", "duration"];

    public static string NormalizeType(string? value)
        => string.IsNullOrWhiteSpace(value) ? "all" : value.Trim().ToLowerInvariant();

    public static string NormalizeSort(string? value)
        => string.IsNullOrWhiteSpace(value) ? "recent" : value.Trim().ToLowerInvariant();

    public static string[] SplitValues(IEnumerable<string>? values)
        => values is null
            ? []
            : [.. values
                .SelectMany(value => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)];

    public static string NormalizeCategory(string category)
        => category.Trim().ToLowerInvariant();

    public static string NormalizeParentalRating(string rating)
    {
        var value = rating.Trim();

        return value.Equals("L", StringComparison.OrdinalIgnoreCase)
            || value.Equals("Livre", StringComparison.OrdinalIgnoreCase)
                ? "L"
                : value;
    }

    public static string BuildCacheKey(CatalogQueryDto query)
        => string.Join(
            '|',
            NormalizeType(query.Type),
            string.Join(',', SplitValues(query.Categories).Select(NormalizeCategory).OrderBy(x => x)),
            string.Join(',', SplitValues(query.ParentalRating).Select(NormalizeParentalRating).OrderBy(x => x)),
            query.ReleaseYearFrom,
            query.ReleaseYearTo,
            query.RatingImdbMin,
            query.Subtitles,
            query.DurationSecondsMin,
            query.DurationSecondsMax,
            query.TotalSeasonsMin,
            query.TotalSeasonsMax,
            NormalizeSort(query.Sort),
            query.Page,
            query.PageSize,
            query.IncludeFacets);
}
