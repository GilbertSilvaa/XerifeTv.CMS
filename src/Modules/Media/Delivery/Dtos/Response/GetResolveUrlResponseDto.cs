namespace XerifeTv.CMS.Modules.Media.Delivery.Dtos.Response;

public record GetResolveUrlResponseDto(string Url, string StreamFormat, bool UseMediaProxy = false);
