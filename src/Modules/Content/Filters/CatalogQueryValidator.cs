using XerifeTv.CMS.Modules.Content.Dtos.Request;

namespace XerifeTv.CMS.Modules.Content.Filters;

public static class CatalogQueryValidator
{
    public static object? Validate(CatalogQueryDto query)
    {
        var type = CatalogQueryHelper.NormalizeType(query.Type);
        if (!CatalogQueryHelper.AllowedTypes.Contains(type))
            return Invalid("type", query.Type, "type deve ser all, movie ou series.");

        var sort = CatalogQueryHelper.NormalizeSort(query.Sort);
        if (!CatalogQueryHelper.AllowedSorts.Contains(sort))
            return Invalid("sort", query.Sort,
                $"sort deve ser {string.Join(", ", CatalogQueryHelper.AllowedSorts)}.");

        if (query.Page < 1)
            return Invalid("page", query.Page, "page deve ser maior ou igual a 1.");

        if (query.PageSize < 1 || query.PageSize > CatalogQueryHelper.MaxPageSize)
            return Invalid("pageSize", query.PageSize,
                $"pageSize deve estar entre 1 e {CatalogQueryHelper.MaxPageSize}.");

        if (query.RatingImdbMin is < 0 or > 10)
            return Invalid("ratingImdbMin", query.RatingImdbMin, "ratingImdbMin deve estar entre 0 e 10.");

        if (query.ReleaseYearFrom.HasValue && query.ReleaseYearTo.HasValue
            && query.ReleaseYearFrom > query.ReleaseYearTo)
            return Invalid("releaseYearFrom", query.ReleaseYearFrom,
                "releaseYearFrom não pode ser maior que releaseYearTo.");

        if (query.DurationSecondsMin.HasValue && query.DurationSecondsMax.HasValue
            && query.DurationSecondsMin > query.DurationSecondsMax)
            return Invalid("durationSecondsMin", query.DurationSecondsMin,
                "durationSecondsMin não pode ser maior que durationSecondsMax.");

        if (query.TotalSeasonsMin.HasValue && query.TotalSeasonsMax.HasValue
            && query.TotalSeasonsMin > query.TotalSeasonsMax)
            return Invalid("totalSeasonsMin", query.TotalSeasonsMin,
                "totalSeasonsMin não pode ser maior que totalSeasonsMax.");

        return null;
    }

    private static object Invalid(string field, object? value, string detail)
        => new
        {
            message = $"Parâmetro inválido: {detail}",
            code = "INVALID_PARAMETER",
            details = new { field, value }
        };
}
