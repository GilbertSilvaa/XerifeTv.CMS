namespace XerifeTv.CMS.Modules.Content.Models;

public sealed record CatalogEntry
{
    public string Id { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string[] Categories { get; init; } = [];
    public string PosterURL { get; init; } = string.Empty;
    public string ParentalRating { get; init; } = "L";
    public int ReleaseYear { get; init; }
    public double RatingImdb { get; init; }
    public string? SubtitleURL { get; init; }
    public bool HasSubtitles { get; init; }
    public long? DurationSeconds { get; init; }
    public int? TotalSeasons { get; init; }
    public string? TrailerVideoYoutubeId { get; init; }
}
