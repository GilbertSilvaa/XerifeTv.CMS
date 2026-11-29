using Microsoft.AspNetCore.Mvc;

namespace XerifeTv.CMS.Modules.Content.Dtos.Request;

public sealed class CatalogQueryDto
{
    [FromQuery(Name = "type")]
    public string? Type { get; set; } = "all";

    [FromQuery(Name = "categories")]
    public List<string>? Categories { get; set; }

    [FromQuery(Name = "parentalRating")]
    public List<string>? ParentalRating { get; set; }

    [FromQuery(Name = "releaseYearFrom")]
    public int? ReleaseYearFrom { get; set; }

    [FromQuery(Name = "releaseYearTo")]
    public int? ReleaseYearTo { get; set; }

    [FromQuery(Name = "ratingImdbMin")]
    public double? RatingImdbMin { get; set; }

    [FromQuery(Name = "subtitles")]
    public bool Subtitles { get; set; } = false;

    [FromQuery(Name = "durationSecondsMin")]
    public long? DurationSecondsMin { get; set; }

    [FromQuery(Name = "durationSecondsMax")]
    public long? DurationSecondsMax { get; set; }

    [FromQuery(Name = "totalSeasonsMin")]
    public int? TotalSeasonsMin { get; set; }

    [FromQuery(Name = "totalSeasonsMax")]
    public int? TotalSeasonsMax { get; set; }

    [FromQuery(Name = "sort")]
    public string? Sort { get; set; } = "recent";

    [FromQuery(Name = "page")]
    public int Page { get; set; } = 1;

    [FromQuery(Name = "pageSize")]
    public int PageSize { get; set; } = 24;

    [FromQuery(Name = "includeFacets")]
    public bool IncludeFacets { get; set; } = true;
}
