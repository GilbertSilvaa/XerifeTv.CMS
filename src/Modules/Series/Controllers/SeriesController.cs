using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XerifeTv.CMS.Modules.Abstractions.Interfaces;
using XerifeTv.CMS.Modules.AuditLog.Interfaces;
using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Common.Dtos;
using XerifeTv.CMS.Modules.Franchise.Dtos.Response;
using XerifeTv.CMS.Modules.Franchise.Interfaces;
using XerifeTv.CMS.Modules.Integrations.Tmdb.Services;
using XerifeTv.CMS.Modules.Media.Delivery.Dtos.Response;
using XerifeTv.CMS.Modules.Media.Delivery.Intefaces;
using XerifeTv.CMS.Modules.Series.Dtos.Request;
using XerifeTv.CMS.Modules.Series.Dtos.Response;
using XerifeTv.CMS.Modules.Series.Enums;
using XerifeTv.CMS.Modules.Series.Interfaces;
using XerifeTv.CMS.Modules.People.Dtos.Request;
using XerifeTv.CMS.Modules.People.Interfaces;
using XerifeTv.CMS.Shared.Extensions;
using XerifeTv.CMS.Shared.Helpers;
using XerifeTv.CMS.Modules.Series.Views.Models;

namespace XerifeTv.CMS.Modules.Series.Controllers;

[Authorize]
public class SeriesController(
  ISeriesService service,
  ITmdbService tmdbService,
  ILogger<SeriesController> logger,
  IEpisodesImporter episodesImporter,
  ISpreadsheetBatchImporter<ISeriesService> spreadsheetBatchImporter,
  IMediaDeliveryProfileService mediaDeliveryProfileService,
  IFranchiseService franchiseService,
  IAuditLogService auditLogService,
  IWorkCreditsImportService workCreditsImportService) : Controller
{
    private const int limitResultsPage = 20;

    public async Task<IActionResult> Index(int? currentPage, ESeriesSearchFilter? filter, string? search)
    {
        Result<PagedList<GetSeriesResponseDto>> result;

        logger.LogInformation($"{User.Identity?.Name} accessed the series page");

        if (filter is ESeriesSearchFilter && !string.IsNullOrEmpty(search))
        {
            result = await service.GetByFilterAsync(
              new GetSeriesByFilterRequestDto(
                filter,
                search,
                limitResultsPage,
                currentPage,
                isIncludeDisabled: true));

            ViewBag.Search = search;
            ViewBag.Filter = filter.ToString()?.ToLower();
        }
        else
        {
            result = await service.GetAsync(currentPage ?? 1, limitResultsPage);
        }

        if (result.IsSuccess)
        {
            ViewBag.CurrentPage = result.Data?.CurrentPage;
            ViewBag.TotalPages = result.Data?.TotalPageCount ?? 1;
            ViewBag.HasNextPage = result.Data?.HasNext;
            ViewBag.HasPrevPage = result.Data?.HasPrevious;

            return View(result.Data?.Items);
        }

        return View(Enumerable.Empty<GetSeriesResponseDto>());
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> Form(string? id, string? imdbId = null)
    {
        IEnumerable<GetFranchiseResponseDto> franchises = [];
        string? selectedFranchiseName = null;

        if (id is not null)
        {
            var response = await service.GetAsync(id);
            if (response.IsSuccess)
            {
                if (!string.IsNullOrWhiteSpace(response.Data?.FranchiseId))
                {
                    var franchiseResponse = await franchiseService.GetAsync(response.Data.FranchiseId);
                    if (franchiseResponse.IsSuccess && franchiseResponse.Data is not null)
                    {
                        selectedFranchiseName = franchiseResponse.Data.Name;
                        franchises = [franchiseResponse.Data];
                    }
                }

                return View(new SeriesFormModelView(response.Data, franchises, selectedFranchiseName));
            }
        }

        ViewBag.PrefillImdbId = imdbId;
        return View(new SeriesFormModelView(null, franchises, selectedFranchiseName));
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> Create(CreateSeriesRequestDto dto)
    {
        var response = await service.CreateAsync(dto);

        TempData["Notification"] = response.IsFailure
          ? MessageViewHelper.ErrorJson(response.Error.Description ?? string.Empty)
          : MessageViewHelper.SuccessJson($"Série {dto.ImdbId} cadastrada com sucesso");

        logger.LogInformation($"{User.Identity?.Name} registered the serie {dto.Title}");

        if (response.IsSuccess)
            await this.AddAuditLogAsync(auditLogService, "Series", response.Data ?? string.Empty, $"adicionou a série {dto.Title}");

        return RedirectToAction("Index");
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> Update(UpdateSeriesRequestDto dto)
    {
        var response = await service.UpdateAsync(dto);

        TempData["Notification"] = response.IsFailure
          ? MessageViewHelper.ErrorJson(response.Error.Description ?? string.Empty)
          : MessageViewHelper.SuccessJson($"Série {dto.ImdbId} atualizada com sucesso");

        logger.LogInformation($"{User.Identity?.Name} updated the serie {dto.Title}");

        if (response.IsSuccess)
            await this.AddAuditLogAsync(auditLogService, "Series", dto.Id, $"atualizou a série {dto.Title}");

        return RedirectToAction("Index");
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is not null)
        {
            var seriesResponse = await service.GetAsync(id);
            var title = seriesResponse.IsSuccess && seriesResponse.Data is not null
                ? seriesResponse.Data.Title
                : id;

            var response = await service.DeleteAsync(id);

            TempData["Notification"] = response.IsFailure
              ? MessageViewHelper.ErrorJson(response.Error.Description ?? string.Empty)
              : MessageViewHelper.SuccessJson($"Série deletada com sucesso");

            logger.LogInformation($"{User.Identity?.Name} removed the serie with id = {id}");

            if (response.IsSuccess)
                await this.AddAuditLogAsync(auditLogService, "Series", id, $"removeu a série {title}");
        }

        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Episodes(string? id, int? seasonFilter, int? season, int? episode, string? episodeId)
    {
        if (id is null) return RedirectToAction("Index");

        var selectedSeason = season ?? seasonFilter ?? 1;
        ViewBag.SerieId = id;
        ViewBag.SeasonFilter = selectedSeason;
        ViewBag.PrefillSeason = season;
        ViewBag.PrefillEpisode = episode;
        ViewBag.PrefillEpisodeId = episodeId;

        var response = await service.GetEpisodesBySeasonAsync(id, selectedSeason, includeDisabled: true);

        if (response.IsSuccess)
        {
            ViewBag.NumberSeasons = response.Data?.NumberSeasons;
            logger.LogInformation($"{User.Identity?.Name} accessed the series episodes with id = {id}");

            IEnumerable<GetMediaDeliveryProfileResponseDto> mediaDeliveryProfiles = [];
            var mediaProfilesResponse = await mediaDeliveryProfileService.GetAllAsync(isIncludeDisabled: false);
            if (mediaProfilesResponse.IsSuccess) mediaDeliveryProfiles = mediaProfilesResponse.Data ?? [];

            return View(new EpisodesModelView(response.Data, mediaDeliveryProfiles));
        }

        return RedirectToAction("Index");
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> CreateEpisode(CreateEpisodeRequestDto dto)
    {
        var response = await service.CreateEpisodeAsync(dto);

        TempData["Notification"] = response.IsFailure
          ? MessageViewHelper.ErrorJson(response.Error.Description ?? string.Empty)
          : MessageViewHelper.SuccessJson($"Episódio T{dto.Season}:EP{dto.Number} cadastrado com sucesso");

        logger.LogInformation($"{User.Identity?.Name} registered episode {dto.Number} of season {dto.Season} of the serie with id = {dto.SerieId}");

        if (response.IsSuccess)
        {
            var seriesResponse = await service.GetAsync(dto.SerieId);
            var seriesTitle = seriesResponse.IsSuccess && seriesResponse.Data is not null
                ? seriesResponse.Data.Title
                : dto.SerieId.ToString();

            await this.AddAuditLogAsync(auditLogService, "Episode", response.Data ?? string.Empty, $"adicionou o episódio {dto.Title} na série {seriesTitle}");
        }

        return RedirectToAction("Episodes", new { id = dto.SerieId, seasonFilter = dto.Season });
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> UpdateEpisode(UpdateEpisodeRequestDto dto)
    {
        var response = await service.UpdateEpisodeAsync(dto);

        TempData["Notification"] = response.IsFailure
          ? MessageViewHelper.ErrorJson(response.Error.Description ?? string.Empty)
          : MessageViewHelper.SuccessJson($"Episódio T{dto.Season}:EP{dto.Number} atualizado com sucesso");

        logger.LogInformation($"{User.Identity?.Name} updated episode {dto.Number} of season {dto.Season} of the serie with id = {dto.SerieId}");

        if (response.IsSuccess)
        {
            var seriesResponse = await service.GetAsync(dto.SerieId);
            var seriesTitle = seriesResponse.IsSuccess && seriesResponse.Data is not null
                ? seriesResponse.Data.Title
                : dto.SerieId.ToString();

            await this.AddAuditLogAsync(auditLogService, "Episode", dto.Id, $"atualizou o episódio {dto.Title} da série {seriesTitle}");
        }

        return RedirectToAction("Episodes", new { id = dto.SerieId, seasonFilter = dto.Season });
    }

    [Authorize(Roles = "admin, common")]
    public async Task<IActionResult> DeleteEpisode(string? serieId, string? id)
    {
        if (serieId is not null && id is not null)
        {
            var episodeResponse = await service.GetEpisodeBySeriesIdAndEpisodeIdAsync(serieId, id);
            var episodeTitle = episodeResponse.IsSuccess && episodeResponse.Data is not null
                ? episodeResponse.Data.Title
                : id;

            var response = await service.DeleteEpisodeAsync(serieId, id);

            TempData["Notification"] = response.IsFailure
              ? MessageViewHelper.ErrorJson(response.Error.Description ?? string.Empty)
              : MessageViewHelper.SuccessJson($"Episódio deletado com sucesso");

            logger.LogInformation($"{User.Identity?.Name} deleted episode with id = {id} of the serie with id = {serieId}");

            if (response.IsSuccess)
            {
                var seriesResponse = await service.GetAsync(serieId);
                var seriesTitle = seriesResponse.IsSuccess && seriesResponse.Data is not null
                    ? seriesResponse.Data.Title
                    : serieId;


                await this.AddAuditLogAsync(auditLogService, "Episode", id, $"removeu o episódio {episodeTitle} da série {seriesTitle}");
            }
        }

        return RedirectToAction("Episodes", new { id = serieId });
    }

    [HttpGet]
    public async Task<IActionResult> GetSeriesByImdbId(string imdbId)
    {
        if (string.IsNullOrEmpty(imdbId)) return BadRequest();

        var response = await tmdbService.GetSeriesByImdbIdAsync(imdbId);

        if (response.IsFailure) return BadRequest(response.Error.Description);

        return Ok(response.Data);
    }

    [Authorize(Roles = "admin, common")]
    [HttpGet]
    public async Task<IActionResult> GetEpisodeFromTmdb(string? serieId, int season, int number)
    {
        if (string.IsNullOrWhiteSpace(serieId) || season <= 0 || number <= 0)
            return BadRequest("Informe uma série, temporada e episódio válidos.");

        var seriesResponse = await service.GetAsync(serieId);
        if (seriesResponse.IsFailure || seriesResponse.Data is null)
            return NotFound("Série não encontrada.");

        var imdbId = seriesResponse.Data.ImdbId;
        if (string.IsNullOrWhiteSpace(imdbId))
            return BadRequest("A série não possui IMDb ID cadastrado.");

        var episodesResponse = await tmdbService.GetSeriesEpisodesBySeasonAsync(imdbId, season);
        if (episodesResponse.IsFailure)
            return BadRequest(episodesResponse.Error.Description ?? "Não foi possível consultar o TMDB.");

        var episode = episodesResponse.Data?.Episodes
            .FirstOrDefault(e => e.EpisodeNumber == number);

        if (episode is null)
            return NotFound($"Episódio {season}x{number} não encontrado no TMDB.");

        return Ok(new
        {
            title = episode.Name,
            bannerUrl = episode.BannerUrl,
            videoDuration = episode.DurationInSeconds
        });
    }

    [Authorize(Roles = "admin, common")]
    [HttpPost]
    public async Task<IActionResult> ImportCredits([FromBody] ImportWorkCreditsRequestDto dto)
    {
        var response = await workCreditsImportService.ImportSeriesCreditsAsync(dto);

        if (response.IsFailure)
            return BadRequest(response.Error.Description ?? string.Empty);

        var imported = response.Data!;

        await this.AddAuditLogAsync(
            auditLogService,
            "Series",
            string.IsNullOrWhiteSpace(dto.WorkId) ? dto.ImdbId : dto.WorkId,
            $"importou {imported.Imported} créditos de elenco e equipe da obra {dto.WorkTitle ?? dto.ImdbId} " +
            $"({imported.Ignored} ignorados, {imported.PeopleCreated} pessoas criadas)");

        return Ok(imported);
    }

    [Authorize(Roles = "admin, common")]
    [HttpPost]
    public async Task<IActionResult> RegisterBySpreadsheet(IFormFile file)
    {
        if (file is null || file.Length == 0) return BadRequest();

        var response = await spreadsheetBatchImporter.ImportAsync(file);

        if (response.IsFailure)
            return BadRequest(response.Error.Description ?? string.Empty);

        await this.AddAuditLogAsync(auditLogService, "Series", file.FileName, $"iniciou a importação de séries da planilha {file.FileName}");

        return Ok(response.Data);
    }

    [Authorize(Roles = "admin, common")]
    [HttpGet]
    public async Task<IActionResult> MonitorSpreadsheetRegistration(string importId)
    {
        var response = await spreadsheetBatchImporter.MonitorImportAsync(importId);

        if (response.IsSuccess && response.Data?.ProgressCount == 100 && response.Data.SuccessCount > 1)
            TempData["Notification"] = MessageViewHelper
              .SuccessJson($"{response.Data.SuccessCount} séries/episódios cadastrados/atualizados com sucesso");

        if (response.IsSuccess)
            return Ok(response.Data);

        return BadRequest(response.Error.Description ?? string.Empty);
    }

    [Authorize(Roles = "admin, common")]
    [HttpPost]
    public async Task<IActionResult> CancelSpreadsheetRegistration(CancelSpreadsheetBatchImporterRequestDto dto)
    {
        var response = await spreadsheetBatchImporter.CancelImportAsync(dto.ImportId);

        if (response.IsSuccess)
        {
            await this.AddAuditLogAsync(auditLogService, "Series", dto.FileName, $"cancelou a importação de séries da planilha {dto.FileName}");

            return Ok(response.Data);
        }

        return BadRequest(response.Error.Description ?? string.Empty);
    }

    [Authorize(Roles = "admin, common")]
    [HttpPost]
    public async Task<IActionResult> ImportEpisodesByImdbId(ImportEpisodesRequestDto dto)
    {
        if (string.IsNullOrEmpty(dto.SeriesId))
        {
            TempData["Notification"] = MessageViewHelper.ErrorJson("Ops! Houve um problema [série inválida]");
            return BadRequest();
        }

        var response = await episodesImporter.ImportAsync(dto.SeriesId);

        if (response.IsFailure)
            return BadRequest(response.Error.Description ?? string.Empty);

        await this.AddAuditLogAsync(auditLogService, "Episode", dto.SeriesId, $"iniciou a importação de episódios da série {dto.SeriesTitle}");

        return Ok(response.Data);
    }

    [Authorize(Roles = "admin, common")]
    [HttpGet]
    public async Task<IActionResult> MonitorImdbEpisodesImport(string importId)
    {
        var response = await episodesImporter.MonitorImportAsync(importId);

        if (response.IsSuccess && response.Data?.ProgressCount == 100 && response.Data.ImportedCount > 1)
            TempData["Notification"] = MessageViewHelper
              .SuccessJson($"{response.Data.ImportedCount} episódios importados com sucesso");

        if (response.IsSuccess)
            return Ok(response.Data);

        return BadRequest(response.Error.Description ?? string.Empty);
    }

    [Authorize(Roles = "admin, common")]
    [HttpPost]
    public async Task<IActionResult> CancelImportEpisodes(CancelImportEpisodesRequestDto dto)
    {
        var response = await episodesImporter.CancelImportAsync(dto.ImportId);

        if (response.IsSuccess)
        {
            await this.AddAuditLogAsync(auditLogService, "Episode", dto.SeriesId, $"cancelou a importação de episódios da série {dto.SeriesTitle}");

            return Ok(response.Data);
        }

        return BadRequest(response.Error.Description ?? string.Empty);
    }
}

