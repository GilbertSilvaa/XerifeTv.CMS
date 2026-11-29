using System.Globalization;
using System.Text;
using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Content.Dtos.Request;
using XerifeTv.CMS.Modules.Content.Dtos.Response;
using XerifeTv.CMS.Modules.Content.Interfaces;
using XerifeTv.CMS.Modules.Content.Models;
using XerifeTv.CMS.Shared.Helpers;

namespace XerifeTv.CMS.Modules.Content.Services;

public sealed class CatalogService(ICatalogRepository repository) : ICatalogService
{
    private const CompareOptions TitleCompareOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private static readonly CompareInfo PortugueseCompare = CompareInfo.GetCompareInfo("pt-BR");
    private static readonly IComparer<string> TitleComparer =
        Comparer<string>.Create((left, right) => PortugueseCompare.Compare(left, right, TitleCompareOptions));
    private static readonly TextInfo PortugueseTextInfo = new CultureInfo("pt-BR").TextInfo;

    public async Task<Result<CatalogResponseDto>> GetCatalogAsync(CatalogQueryDto query)
    {
        try
        {
            var normalized = Normalize(query);
            var source = await LoadEntriesAsync(normalized);
            var filtered = ApplyFilters(source, normalized);
            var ordered = ApplySort(filtered, normalized.Sort);

            var totalCount = ordered.Count;
            var totalPageCount = totalCount == 0
                ? 0
                : (long)Math.Ceiling(totalCount / (double)normalized.PageSize);
            var skip = (normalized.Page - 1) * normalized.PageSize;

            var items = ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .Select(ToItem)
                .ToList();

            return Result<CatalogResponseDto>.Success(new()
            {
                Page = normalized.Page,
                PageSize = normalized.PageSize,
                TotalCount = totalCount,
                TotalPageCount = totalPageCount,
                HasPrevious = normalized.Page > 1,
                HasNext = normalized.Page * (long)normalized.PageSize < totalCount,
                Items = items,
                Facets = normalized.IncludeFacets ? BuildFacets(source, normalized) : null
            });
        }
        catch (Exception ex)
        {
            return Result<CatalogResponseDto>.Failure(new("500", ex.Message));
        }
    }

    private async Task<IReadOnlyList<CatalogEntry>> LoadEntriesAsync(NormalizedCatalogQuery query)
    {
        var tasks = new List<Task<IReadOnlyList<CatalogEntry>>>();

        if (query.Type != "series") tasks.Add(repository.GetMoviesAsync());
        if (query.Type != "movie") tasks.Add(repository.GetSeriesAsync());

        var results = await Task.WhenAll(tasks);
        return [.. results.SelectMany(entries => entries)];
    }

    private static IReadOnlyList<CatalogEntry> ApplyFilters(
        IEnumerable<CatalogEntry> source,
        NormalizedCatalogQuery query,
        string? skipFacet = null)
    {
        IEnumerable<CatalogEntry> filtered = source;

        if (skipFacet != "categories" && query.Categories.Length > 0)
        {
            var categories = query.Categories.ToHashSet(StringComparer.Ordinal);

            filtered = filtered.Where(entry =>
                entry.Categories.Any(category => categories.Contains(CatalogQueryHelper.NormalizeCategory(category))));
        }

        if (skipFacet != "parentalRating" && query.ParentalRating.Length > 0)
        {
            var ratings = query.ParentalRating.ToHashSet(StringComparer.Ordinal);

            filtered = filtered.Where(entry =>
                ratings.Contains(CatalogQueryHelper.NormalizeParentalRating(entry.ParentalRating)));
        }

        if (skipFacet != "releaseYear" && (query.ReleaseYearFrom > 0 || query.ReleaseYearTo > 0))
        {
            filtered = filtered.Where(entry =>
                entry.ReleaseYear > 0
                && (!query.ReleaseYearFrom.HasValue || query.ReleaseYearFrom <= 0
                    || entry.ReleaseYear >= query.ReleaseYearFrom)
                && (!query.ReleaseYearTo.HasValue || query.ReleaseYearTo <= 0
                    || entry.ReleaseYear <= query.ReleaseYearTo));
        }

        if (skipFacet != "ratingImdb" && query.RatingImdbMin > 0)
            filtered = filtered.Where(entry => entry.RatingImdb > 0 && entry.RatingImdb >= query.RatingImdbMin);

        if (skipFacet != "subtitles" && query.Subtitles)
            filtered = filtered.Where(entry => entry.HasSubtitles);

        if (skipFacet != "duration" && (query.DurationSecondsMin > 0 || query.DurationSecondsMax > 0))
        {
            filtered = filtered.Where(entry =>
                entry.Type == "movie"
                && (entry.DurationSeconds ?? 0) > 0
                && (!query.DurationSecondsMin.HasValue || query.DurationSecondsMin <= 0
                    || entry.DurationSeconds >= query.DurationSecondsMin)
                && (!query.DurationSecondsMax.HasValue || query.DurationSecondsMax <= 0
                    || entry.DurationSeconds <= query.DurationSecondsMax));
        }

        if (skipFacet != "totalSeasons" && (query.TotalSeasonsMin > 0 || query.TotalSeasonsMax > 0))
        {
            filtered = filtered.Where(entry =>
                entry.Type == "series"
                && (entry.TotalSeasons ?? 0) > 0
                && (!query.TotalSeasonsMin.HasValue || query.TotalSeasonsMin <= 0
                    || entry.TotalSeasons >= query.TotalSeasonsMin)
                && (!query.TotalSeasonsMax.HasValue || query.TotalSeasonsMax <= 0
                    || entry.TotalSeasons <= query.TotalSeasonsMax));
        }

        return [.. filtered];
    }

    private static IReadOnlyList<CatalogEntry> ApplySort(IEnumerable<CatalogEntry> source, string sort)
    {
        var entries = source.ToList();

        return sort switch
        {
            "oldest" => entries
                .OrderBy(entry => entry.ReleaseYear)
                .ThenBy(entry => entry.Title, TitleComparer)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList(),

            "imdb" => entries
                .OrderByDescending(entry => entry.RatingImdb)
                .ThenBy(entry => entry.Title, TitleComparer)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList(),

            "title" => entries
                .OrderBy(entry => entry.Title, TitleComparer)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList(),

            "seasons" => entries
                .OrderByDescending(entry => entry.TotalSeasons ?? -1)
                .ThenBy(entry => entry.Title, TitleComparer)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList(),

            "duration" => entries
                .OrderBy(entry => entry.Type == "series" ? 1 : 0)
                .ThenBy(entry => entry.DurationSeconds ?? long.MaxValue)
                .ThenBy(entry => entry.Title, TitleComparer)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList(),

            _ => entries
                .OrderByDescending(entry => entry.ReleaseYear)
                .ThenBy(entry => entry.Title, TitleComparer)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList()
        };
    }

    private static CatalogItemDto ToItem(CatalogEntry entry) => new()
    {
        Id = entry.Id,
        Type = entry.Type,
        Title = entry.Title,
        Categories = [.. entry.Categories.Select(CatalogQueryHelper.NormalizeCategory)],
        PosterURL = entry.PosterURL,
        ParentalRating = CatalogQueryHelper.NormalizeParentalRating(entry.ParentalRating),
        ReleaseYear = entry.ReleaseYear,
        RatingImdb = Math.Round(entry.RatingImdb, 1, MidpointRounding.AwayFromZero),
        HasSubtitles = entry.HasSubtitles,
        TotalSeasons = entry.Type == "series" ? entry.TotalSeasons : null,
        Duration = entry.Type == "movie"
            ? DateTimeHelper.ConvertSecondsToHHmm(entry.DurationSeconds ?? 0)
            : null,
        DurationSeconds = entry.Type == "movie" ? entry.DurationSeconds : null,
        SubtitleURL = entry.Type == "movie" ? entry.SubtitleURL : null,
        TrailerVideoYoutubeId = string.IsNullOrWhiteSpace(entry.TrailerVideoYoutubeId)
            ? null
            : entry.TrailerVideoYoutubeId
    };

    private static CatalogFacetsDto BuildFacets(
        IReadOnlyList<CatalogEntry> source,
        NormalizedCatalogQuery query)
    {
        var categoryCounts = ApplyFilters(source, query, "categories")
            .SelectMany(entry => entry.Categories.Select(CatalogQueryHelper.NormalizeCategory))
            .Where(category => !string.IsNullOrWhiteSpace(category))
            .GroupBy(category => category)
            .OrderBy(group => group.Key, TitleComparer)
            .Select(group => Option(group.Key, PortugueseTextInfo.ToTitleCase(group.Key), group.Count()))
            .ToList();

        var ratingSource = ApplyFilters(source, query, "parentalRating");
        var ratingCounts = new[] { "L", "10", "12", "14", "16", "18" }
            .Select(value => Option(
                value,
                value == "L" ? "Livre" : $"{value} anos",
                ratingSource.Count(entry => CatalogQueryHelper.NormalizeParentalRating(entry.ParentalRating) == value)))
            .Where(option => option.Count > 0)
            .ToList();

        var yearSource = ApplyFilters(source, query, "releaseYear");
        var yearCounts = new (string Value, string Label, Func<CatalogEntry, bool> Matches)[]
        {
            ("2024+", "2024 em diante", entry => entry.ReleaseYear >= 2024),
            ("2019-2023", "2019 a 2023", entry => entry.ReleaseYear >= 2019 && entry.ReleaseYear <= 2023),
            ("2011-2018", "2011 a 2018", entry => entry.ReleaseYear >= 2011 && entry.ReleaseYear <= 2018),
            ("<=2010", "Até 2010", entry => entry.ReleaseYear > 0 && entry.ReleaseYear <= 2010)
        }
        .Select(bucket => Option(bucket.Value, bucket.Label, yearSource.Count(bucket.Matches)))
        .Where(option => option.Count > 0)
        .ToList();

        var imdbSource = ApplyFilters(source, query, "ratingImdb");
        var imdbCounts = new (double Value, string ValueLabel, string Label)[]
        {
            (7, "7", "7,0 ou mais"),
            (6.5, "6.5", "6,5 ou mais"),
            (6, "6", "6,0 ou mais")
        }
        .Select(bucket => Option(
            bucket.ValueLabel,
            bucket.Label,
            imdbSource.Count(entry => entry.RatingImdb > 0 && entry.RatingImdb >= bucket.Value)))
        .Where(option => option.Count > 0)
        .ToList();

        var seasonSource = ApplyFilters(source, query, "totalSeasons");
        var seasonCounts = new (string Value, string Label, Func<CatalogEntry, bool> Matches)[]
        {
            ("1", "1 temporada", entry => entry.TotalSeasons == 1),
            ("2", "2 temporadas", entry => entry.TotalSeasons == 2),
            ("3+", "3 ou mais", entry => entry.TotalSeasons >= 3)
        }
        .Select(bucket => Option(
            bucket.Value,
            bucket.Label,
            seasonSource.Count(entry => entry.Type == "series" && bucket.Matches(entry))))
        .Where(option => option.Count > 0)
        .ToList();

        var durationSource = ApplyFilters(source, query, "duration");
        var durationCounts = new (string Value, string Label, Func<long, bool> Matches)[]
        {
            ("short", "Até 1h40", seconds => seconds <= 6000),
            ("medium", "1h41 a 2h10", seconds => seconds > 6000 && seconds <= 7800),
            ("long", "Mais de 2h10", seconds => seconds > 7800)
        }
        .Select(bucket => Option(
            bucket.Value,
            bucket.Label,
            durationSource.Count(entry => entry.Type == "movie"
                && (entry.DurationSeconds ?? 0) > 0
                && bucket.Matches(entry.DurationSeconds!.Value))))
        .Where(option => option.Count > 0)
        .ToList();

        return new()
        {
            Categories = categoryCounts,
            ParentalRating = ratingCounts,
            ReleaseYear = yearCounts,
            RatingImdb = imdbCounts,
            TotalSeasons = seasonCounts,
            Duration = durationCounts
        };
    }

    private static CatalogFacetOptionDto Option(string value, string label, long count)
        => new() { Value = value, Label = label, Count = count };

    private static NormalizedCatalogQuery Normalize(CatalogQueryDto query) => new(
        Type: CatalogQueryHelper.NormalizeType(query.Type),
        Sort: CatalogQueryHelper.NormalizeSort(query.Sort),
        Categories: CatalogQueryHelper.SplitValues(query.Categories)
            .Select(CatalogQueryHelper.NormalizeCategory)
            .ToArray(),
        ParentalRating: CatalogQueryHelper.SplitValues(query.ParentalRating)
            .Select(CatalogQueryHelper.NormalizeParentalRating)
            .ToArray(),
        ReleaseYearFrom: query.ReleaseYearFrom,
        ReleaseYearTo: query.ReleaseYearTo,
        RatingImdbMin: query.RatingImdbMin,
        Subtitles: query.Subtitles,
        DurationSecondsMin: query.DurationSecondsMin,
        DurationSecondsMax: query.DurationSecondsMax,
        TotalSeasonsMin: query.TotalSeasonsMin,
        TotalSeasonsMax: query.TotalSeasonsMax,
        IncludeFacets: query.IncludeFacets,
        Page: query.Page,
        PageSize: query.PageSize);

    private sealed record NormalizedCatalogQuery(
        string Type,
        string Sort,
        string[] Categories,
        string[] ParentalRating,
        int? ReleaseYearFrom,
        int? ReleaseYearTo,
        double? RatingImdbMin,
        bool Subtitles,
        long? DurationSecondsMin,
        long? DurationSecondsMax,
        int? TotalSeasonsMin,
        int? TotalSeasonsMax,
        bool IncludeFacets,
        int Page,
        int PageSize);
}
