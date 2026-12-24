using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.BackgroundServices;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Models.Upload;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Upload;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void AddApplication()
        {
            services.AddOptions<ConfigCleanup>()
                .BindConfiguration(ConfigCleanup.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigStorage>()
                .BindConfiguration(ConfigStorage.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigUpload>()
                .BindConfiguration(ConfigUpload.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigPlaylist>()
                .BindConfiguration(ConfigPlaylist.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigLyrics>()
                .BindConfiguration(ConfigLyrics.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigLoudness>()
                .BindConfiguration(ConfigLoudness.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigArt>()
                .BindConfiguration(ConfigArt.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigPlayback>()
                .BindConfiguration(ConfigPlayback.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigRemote>()
                .BindConfiguration(ConfigRemote.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigGenreSource>()
                .BindConfiguration(ConfigGenreSource.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<ConfigLyricsSource>()
                .BindConfiguration(ConfigLyricsSource.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddAccounts("Noxy Media Player");
            services.AddSingleton<IRegistrationPolicy, RegistrationPolicy>();
            services.AddSingleton<IMediaFileValidationService, MediaFileValidationService>();
            services.AddSingleton<IMediaTagWritingService, MediaTagWritingService>();
            services.AddSingleton<IUploadSignal, UploadSignal>();
            services.AddSingleton<IUploadGate, UploadGate>();
            services.AddSingleton<IUploadProcessor, UploadProcessor>();
            services.AddSingleton<IETagService, ETagService>();
            services.AddSingleton<INameKeyService, NameKeyService>();
            services.AddSingleton<ICreditSplittingService, CreditSplittingService>();
            services.AddSingleton<IThumbnailService, ThumbnailService>();
            services.AddSingleton<ISmallArtService, SmallArtService>();
            services.AddSingleton<IAlbumArtService, AlbumArtService>();
            services.AddSingleton<IMediaTagReadingService, MediaTagReadingService>();
            services.AddSingleton<ILoudnessMeasurementService, LoudnessMeasurementService>();
            services.AddSingleton<IMetadataResolutionService, MetadataResolutionService>();
            services.AddSingleton<IMetadataChangeService, MetadataChangeService>();
            services.AddSingleton<INamedItemService<EntityArtist, ResponseArtist>, ArtistItemService>();
            services.AddSingleton<INamedItemService<EntityGenre, ResponseGenre>, GenreItemService>();
            services.AddSingleton<IDeviceRegistryService, DeviceRegistryService>();
            services.AddSingleton<ILiveSessionService, LiveSessionService>();
            services.AddSingleton<IRightsService, RightsService>();
            services.AddSingleton<IAccountStatus>(provider => provider.GetRequiredService<IRightsService>());
            // One instance, so every request to the source goes through its one gate and cache.
            services.AddSingleton<IGenreSourceService>(provider => new MusicBrainzGenreSourceService(
                new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(15) }) { Timeout = TimeSpan.FromSeconds(10) },
                provider.GetRequiredService<IOptions<ConfigGenreSource>>(), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<MusicBrainzGenreSourceService>>()));
            // One instance, so every search goes through its one gate.
            services.AddSingleton<ILyricsSourceService>(provider => new LrclibLyricsSourceService(
                new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(15) }) { Timeout = TimeSpan.FromSeconds(provider.GetRequiredService<IOptions<ConfigLyricsSource>>().Value.TimeoutSeconds) },
                provider.GetRequiredService<IOptions<ConfigLyricsSource>>(), provider.GetRequiredService<ILogger<LrclibLyricsSourceService>>()));
            services.AddHostedService<CleanupService>();
            services.AddHostedService<SoftRemoveService>();
            services.AddHostedService<UploadWorker>();
        }
    }
}
