using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Content.Dtos.Request;
using XerifeTv.CMS.Modules.Content.Dtos.Response;

namespace XerifeTv.CMS.Modules.Content.Interfaces;

public interface ICatalogService
{
    Task<Result<CatalogResponseDto>> GetCatalogAsync(CatalogQueryDto query);
}
