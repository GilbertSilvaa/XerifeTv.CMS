using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using XerifeTv.CMS.Modules.Content.Interfaces;
using XerifeTv.CMS.Modules.Content.Models;
using XerifeTv.CMS.Modules.Movie;
using XerifeTv.CMS.Modules.Series;
using XerifeTv.CMS.Shared.Database.MongoDB;

namespace XerifeTv.CMS.Modules.Content;

public sealed class CatalogRepository(
    IOptions<DBSettings> dbSettings,
    IMongoClient mongoClient) : ICatalogRepository
{
    private readonly IMongoCollection<MovieEntity> _movies = mongoClient
        .GetDatabase(dbSettings.Value.DatabaseName)
        .GetCollection<MovieEntity>(ECollection.MOVIES.ToString());

    private readonly IMongoCollection<SeriesEntity> _series = mongoClient
        .GetDatabase(dbSettings.Value.DatabaseName)
        .GetCollection<SeriesEntity>(ECollection.SERIES.ToString());

    public async Task<IReadOnlyList<CatalogEntry>> GetMoviesAsync()
    {
        var projection = Builders<MovieEntity>.Projection
            .Include("Title")
            .Include("Categories")
            .Include("PosterUrl")
            .Include("ParentalRating")
            .Include("ReleaseYear")
            .Include("Review")
            .Include("Video")
            .Include("TrailerVideoYoutubeId");

        var movies = await _movies
            .Find(movie => !movie.Disabled)
            .Project<MovieEntity>(projection)
            .ToListAsync();

        return movies.Select(movie => new CatalogEntry
        {
            Id = movie.Id,
            Type = "movie",
            Title = movie.Title,
            Categories = [.. movie.Categories.Where(category => !string.IsNullOrWhiteSpace(category))],
            PosterURL = movie.PosterUrl,
            ParentalRating = movie.ParentalRating == 0 ? "L" : movie.ParentalRating.ToString(),
            ReleaseYear = movie.ReleaseYear,
            RatingImdb = movie.Review,
            SubtitleURL = movie.Video?.Subtitle,
            HasSubtitles = !string.IsNullOrWhiteSpace(movie.Video?.Subtitle),
            DurationSeconds = movie.Video?.Duration,
            TrailerVideoYoutubeId = movie.TrailerVideoYoutubeId
        }).ToList();
    }

    public async Task<IReadOnlyList<CatalogEntry>> GetSeriesAsync()
    {
        var hasSubtitles = new BsonDocument("$gt", new BsonArray
        {
            new BsonDocument("$size", new BsonDocument
            {
                { "$filter", new BsonDocument
                    {
                        { "input", new BsonDocument("$ifNull", new BsonArray { "$Episodes", new BsonArray() }) },
                        { "as", "episode" },
                        { "cond", new BsonDocument("$and", new BsonArray
                            {
                                new BsonDocument("$gt", new BsonArray
                                {
                                    new BsonDocument("$strLenCP", new BsonDocument(
                                        "$ifNull", new BsonArray { "$$episode.Video.Subtitle", string.Empty })),
                                    0
                                }),
                                new BsonDocument("$ne", new BsonArray { "$$episode.Disabled", true })
                            })
                        }
                    }
                }
            }),
            0
        });

        var projection = new BsonDocument
        {
            { "_id", 1 },
            { "Title", 1 },
            { "Categories", 1 },
            { "PosterUrl", 1 },
            { "ParentalRating", 1 },
            { "ReleaseYear", 1 },
            { "Review", 1 },
            { "NumberSeasons", 1 },
            { "TrailerVideoYoutubeId", 1 },
            { "HasSubtitles", hasSubtitles }
        };

        var documents = await _series
            .Aggregate<SeriesEntity>()
            .Match(series => !series.Disabled)
            .AppendStage<BsonDocument>(new BsonDocument("$project", projection))
            .ToListAsync();

        return documents.Select(document => new CatalogEntry
        {
            Id = ReadString(document, "_id"),
            Type = "series",
            Title = ReadString(document, "Title"),
            Categories = ReadCategories(document),
            PosterURL = ReadString(document, "PosterUrl"),
            ParentalRating = ReadInt(document, "ParentalRating") is var rating && rating > 0
                ? rating.ToString()
                : "L",
            ReleaseYear = ReadInt(document, "ReleaseYear"),
            RatingImdb = ReadDouble(document, "Review"),
            HasSubtitles = document.TryGetValue("HasSubtitles", out var subtitles) && subtitles.ToBoolean(),
            TotalSeasons = ReadInt(document, "NumberSeasons"),
            TrailerVideoYoutubeId = document.TryGetValue("TrailerVideoYoutubeId", out var trailer)
                && trailer.IsString
                    ? trailer.AsString
                    : null
        }).ToList();
    }

    private static string ReadString(BsonDocument document, string field)
        => document.TryGetValue(field, out var value) && value.IsString ? value.AsString : string.Empty;

    private static int ReadInt(BsonDocument document, string field)
        => document.TryGetValue(field, out var value) && value.IsNumeric ? value.ToInt32() : 0;

    private static double ReadDouble(BsonDocument document, string field)
        => document.TryGetValue(field, out var value) && value.IsNumeric ? value.ToDouble() : 0;

    private static string[] ReadCategories(BsonDocument document)
        => document.TryGetValue("Categories", out var value) && value.BsonType == BsonType.Array
            ? [.. value.AsBsonArray
                .Select(category => category.IsString ? category.AsString : category.ToString() ?? string.Empty)
                .Where(category => !string.IsNullOrWhiteSpace(category))]
            : [];
}
