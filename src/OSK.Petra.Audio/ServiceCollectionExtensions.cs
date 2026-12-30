using Microsoft.Extensions.DependencyInjection;
using System;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAudio(this IServiceCollection services, Action<AudioOptions> options)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        services.Configure(options);
        services.AddSingleton<IAudioService, AudioService>();

        return services;
    }
}
