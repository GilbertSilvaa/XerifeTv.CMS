using XerifeTv.CMS.Modules.Content.Models;

namespace XerifeTv.CMS.Modules.Content.Interfaces;

public interface ICatalogRepository
{
    Task<IReadOnlyList<CatalogEntry>> GetMoviesAsync();
    Task<IReadOnlyList<CatalogEntry>> GetSeriesAsync();
}
