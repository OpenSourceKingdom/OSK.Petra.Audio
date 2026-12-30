using Microsoft.Extensions.DependencyInjection;
using System;
using OSK.Petra.Audio;
using OSK.Petra.Godot.Audio.Options;
using OSK.Petra.Godot.Logging;

namespace OSK.Petra.Godot.Audio;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGodotAudio(this IServiceCollection services, Action<GodotAudioOptions> optionConfigurator)
    {
        ArgumentNullException.ThrowIfNull(optionConfigurator);

        services.AddGodotLogging();

        var godotAudioOptions = new GodotAudioOptions();
        optionConfigurator(godotAudioOptions);

        services.AddAudio(audioOptions =>
        {
            audioOptions.MaxConcurrentAudioSources = godotAudioOptions.MaxConcurrentAudioSources;
        });

        return services;
    }
}
