using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using XerifeTv.CMS.Modules.Abstractions.Interfaces;
using XerifeTv.CMS.Modules.Abstractions.Services;
using XerifeTv.CMS.Modules.AuditLog;
using XerifeTv.CMS.Modules.AuditLog.Interfaces;
using XerifeTv.CMS.Modules.Authentication.Interfaces;
using XerifeTv.CMS.Modules.Authentication.Services;
using XerifeTv.CMS.Modules.BackgroundJobQueue;
using XerifeTv.CMS.Modules.BackgroundJobQueue.Interfaces;
using XerifeTv.CMS.Modules.BackgroundJobQueue.ProcessorStrategies;
using XerifeTv.CMS.Modules.BackgroundJobQueue.Services;
using XerifeTv.CMS.Modules.Channel;
using XerifeTv.CMS.Modules.Channel.Importers;
using XerifeTv.CMS.Modules.Channel.Interfaces;
using XerifeTv.CMS.Modules.Content;
using XerifeTv.CMS.Modules.Content.Interfaces;
using XerifeTv.CMS.Modules.Content.Services;
using XerifeTv.CMS.Modules.ContentCalendar;
using XerifeTv.CMS.Modules.ContentCalendar.Interfaces;
using XerifeTv.CMS.Modules.ContentCalendar.Services;
using XerifeTv.CMS.Modules.ContentCuration;
using XerifeTv.CMS.Modules.ContentCuration.Interfaces;
using XerifeTv.CMS.Modules.ContentCuration.Services;
using XerifeTv.CMS.Modules.Dashboard;
using XerifeTv.CMS.Modules.Dashboard.Interfaces;
using XerifeTv.CMS.Modules.Franchise;
using XerifeTv.CMS.Modules.Franchise.Interfaces;
using XerifeTv.CMS.Modules.Integrations.Tmdb.Services;
using XerifeTv.CMS.Modules.Integrations.Webhook.Interfaces;
using XerifeTv.CMS.Modules.Integrations.Webhook.Repositories;
using XerifeTv.CMS.Modules.Integrations.Webhook.Services;
using XerifeTv.CMS.Modules.Media.Delivery;
using XerifeTv.CMS.Modules.Media.Delivery.Intefaces;
using XerifeTv.CMS.Modules.Media.Delivery.Services;
using XerifeTv.CMS.Modules.Media.Delivery.Services.MediaTokenStrategies;
using XerifeTv.CMS.Modules.Movie;
using XerifeTv.CMS.Modules.Movie.Importers;
using XerifeTv.CMS.Modules.Movie.Interfaces;
using XerifeTv.CMS.Modules.People;
using XerifeTv.CMS.Modules.People.Interfaces;
using XerifeTv.CMS.Modules.Series;
using XerifeTv.CMS.Modules.Series.Importers;
using XerifeTv.CMS.Modules.Series.Interfaces;
using XerifeTv.CMS.Modules.User;
using XerifeTv.CMS.Modules.User.Interfaces;
using XerifeTv.CMS.Modules.User.Services;
using XerifeTv.CMS.Shared.Database.MongoDB;

namespace XerifeTv.CMS.Shared.Extensions;

public static class ConfigureServices
{
    public static IServiceCollection AddConfiguration(
      this IServiceCollection services, IConfiguration _configuration)
    {
        services
          .AddAuthAuthorization(_configuration)
          .AddRepositories()
          .AddServices()
          .AddSwagger();

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddSingleton<IMongoClient>(sp =>
        {
            var dbSettings = sp.GetRequiredService<IOptions<DBSettings>>().Value;
            return new MongoClient(dbSettings.ConnectionString);
        });

        BsonSerializer.TryRegisterSerializer(new DateOnlyBsonSerializer());

        services.AddScoped<IMovieRepository, MovieRepository>();
        services.AddScoped<ISeriesRepository, SeriesRepository>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IFranchiseRepository, FranchiseRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IWebhookRepository, WebhookRepository>();
        services.AddScoped<IMediaDeliveryProfileRepository, MediaDeliveryProfileRepository>();
        services.AddScoped<IDemoStreamingSettingsRepository, DemoStreamingSettingsRepository>();
        services.AddScoped<IContentSettingsRepository, ContentSettingsRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IWebhookDispatchHistoryRepository, WebhookDispatchHistoryRepository>();
        services.AddScoped<IFeaturedRepository, FeaturedRepository>();
        services.AddScoped<ICurationCollectionRepository, CurationCollectionRepository>();
        services.AddScoped<ICurationSettingsRepository, CurationSettingsRepository>();
        services.AddScoped<ICurationContentRepository, CurationContentRepository>();
        services.AddScoped<ICurationCollectionSnapshotRepository, CurationCollectionSnapshotRepository>();
        services.AddScoped<IContentScheduleRepository, ContentScheduleRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();

        return services;
    }

    private static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IMovieService, MovieService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IChannelService, ChannelService>();
        services.AddScoped<IFranchiseService, FranchiseService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IContentV1Service, ContentV1Service>();
        services.AddScoped<IContentV2Service, ContentV2Service>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddSingleton<CategoryDistributionCalculator>();
        services.AddScoped<ICurationContentResolver, CurationContentResolver>();
        services.AddScoped<ICurationCollectionResolver, CurationCollectionResolver>();
        services.AddScoped<IFeaturedService, FeaturedService>();
        services.AddScoped<ICurationCollectionService, CurationCollectionService>();
        services.AddScoped<ICurationCompositionService, CurationCompositionService>();
        services.AddScoped<ICurationSnapshotService, CurationSnapshotService>();
        services.AddScoped<ICurationSnapshotScheduler, CurationSnapshotScheduler>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<ICacheService, MemoryCacheService>();
        services.AddScoped<IStorageFilesService, StorageFilesService>();
        services.AddScoped<ISpreadsheetReaderService, SpreadsheetReaderService>();
        services.AddScoped<IHashPassword, HashPassword>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ISpreadsheetBatchImporter<IMovieService>, MoviesSpreadsheetImporter>();
        services.AddScoped<ISpreadsheetBatchImporter<IChannelService>, ChannelsSpreadsheetImporter>();
        services.AddScoped<ISpreadsheetBatchImporter<ISeriesService>, SeriesSpreadsheetImporter>();
        services.AddScoped<IEpisodesImporter, EpisodesTmdbImporter>();
        services.AddScoped<ITmdbService, TmdbService>();
        services.AddScoped<ITmdbPersonService, TmdbPersonService>();
        services.AddScoped<ITmdbCreditsService, TmdbCreditsService>();
        services.AddScoped<IPersonService, PersonService>();
        services.AddScoped<IWorkCreditsImportService, WorkCreditsImportService>();
        services.AddScoped<CreditValidator>();
        services.AddScoped<IBackgroundJobQueueRepository, BackgroundJobQueueRepository>();
        services.AddScoped<IBackgroundJobQueueService, BackgroundJobQueueService>();
        services.AddScoped<ILoginStrategy, BasicLoginStrategy>();
        services.AddScoped<ILoginStrategy, GoogleLoginStrategy>();
        services.AddScoped<IWebhookService, WebhookService>();
        services.AddScoped<IWebhookDispatchHistoryService, WebhookDispatchHistoryService>();
        services.AddSingleton<IBusinessClock, BusinessClock>();
        services.AddScoped<IContentScheduleService, ContentScheduleService>();
        services.AddScoped<IContentScheduleCompletionService, ContentScheduleCompletionService>();

        services.AddScoped<IMediaDeliveryProfileService, MediaDeliveryProfileService>();
        services.AddScoped<IDemoStreamingSettingsService, DemoStreamingSettingsService>();
        services.AddScoped<IMediaDeliveryUrlResolver, MediaDeliveryUrlResolver>();
        services.AddScoped<IMediaDeliveryTokenStrategy, MediaDeliveryTokenNoneStrategy>();
        services.AddScoped<IMediaDeliveryTokenStrategy, MediaDeliveryTokenStaticQueryStrategy>();
        services.AddScoped<IMediaDeliveryTokenStrategy, MediaDeliveryTokenSignedQueryStrategy>();

        services.AddScoped<IBackgroundJobProcessorStrategy, ImportSpreadsheetBackgroundJobProcessorStrategy>();
        services.AddScoped<IBackgroundJobProcessorStrategy, ImportEpisodesSeriesBackgroundJobProcessorStrategy>();
        services.AddScoped<IBackgroundJobProcessorStrategy, CalculateCategoryDistributionBackgroundJobProcessorStrategy>();
        services.AddScoped<IBackgroundJobProcessorStrategy, DispacthWebhooksBackgroundProcessorStrategy>();
        services.AddScoped<IBackgroundJobProcessorStrategy, RebuildCurationSnapshotsBackgroundJobProcessorStrategy>();
        services.AddScoped<IBackgroundJobProcessorStrategy, ProcessDueContentSchedulesBackgroundJobProcessorStrategy>();
        services.AddScoped<IBackgroundJobProcessorStrategy, DispatchContentScheduleWebhookProcessorStrategy>();
        services.AddScoped<IWebhookDispatcher, WebhookDispatcher>();

        services.AddScoped<IAuditLogService, AuditLogService>();

        services.AddHostedService<BackgroundJobQueueWorker>();
        services.AddHostedService<PeopleIndexInitializer>();
        services.AddHostedService<CurationIndexInitializer>();
        services.AddHostedService<CurationSnapshotInitializer>();
        services.AddHostedService<ContentScheduleIndexInitializer>();
        services.AddHostedService<ContentScheduleDueScheduler>();

        return services;
    }

    private static IServiceCollection AddAuthAuthorization(
      this IServiceCollection services, IConfiguration _configuration)
    {
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = TokenService.GetTokenValidationParameters(_configuration);

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    context.Token = context.Request.Cookies["Token"];
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Version = "v1",
                Title = "Content API",
                Description = "content API documentation"
            });
        });

        return services;
    }
}
