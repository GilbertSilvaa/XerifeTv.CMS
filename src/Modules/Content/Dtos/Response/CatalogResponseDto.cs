using System.Text.Json.Serialization;

namespace XerifeTv.CMS.Modules.Content.Dtos.Response;

public sealed class CatalogResponseDto
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public long TotalCount { get; set; }
    public long TotalPageCount { get; set; }
    public bool HasPrevious { get; set; }
    public bool HasNext { get; set; }
    public IReadOnlyList<CatalogItemDto> Items { get; set; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogFacetsDto? Facets { get; set; }
}

public sealed class CatalogItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public IReadOnlyList<string> Categories { get; set; } = [];
    public string PosterURL { get; set; } = string.Empty;
    public string ParentalRating { get; set; } = "L";
    public int ReleaseYear { get; set; }
    public double RatingImdb { get; set; }
    public bool HasSubtitles { get; set; }
    public int? TotalSeasons { get; set; }
    public string? Duration { get; set; }
    public long? DurationSeconds { get; set; }
    public string? SubtitleURL { get; set; }
    public string? TrailerVideoYoutubeId { get; set; }
}

public sealed class CatalogFacetsDto
{
    public IReadOnlyList<CatalogFacetOptionDto> Categories { get; set; } = [];
    public IReadOnlyList<CatalogFacetOptionDto> ParentalRating { get; set; } = [];
    public IReadOnlyList<CatalogFacetOptionDto> ReleaseYear { get; set; } = [];
    public IReadOnlyList<CatalogFacetOptionDto> RatingImdb { get; set; } = [];
    public IReadOnlyList<CatalogFacetOptionDto> TotalSeasons { get; set; } = [];
    public IReadOnlyList<CatalogFacetOptionDto> Duration { get; set; } = [];
}

public sealed class CatalogFacetOptionDto
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public long Count { get; set; }
}
