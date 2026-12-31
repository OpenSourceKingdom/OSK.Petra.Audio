using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio;

/// <summary>
/// Registers the audio system.
/// </summary>
public static class ServiceCollectionExtensions
{
    #region Api

    /// <summary>
    /// Registers <see cref="IAudioSystem"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>An <see cref="IAudioEngine"/> and logging must also be registered. The system is a singleton, so the engine should be as well.</item>
    /// <item>Invalid groups or limits throw an <see cref="InvalidOperationException"/> when the system is first created.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="configure">Sets the options, such as how many voices can play at once.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAudioSystem(this IServiceCollection services, Action<AudioOptions>? configure = null)
    {
        services.AddOptions<AudioOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.TryAddSingleton<IAudioSystem, AudioSystem>();

        return services;
    }

    #endregion
}
