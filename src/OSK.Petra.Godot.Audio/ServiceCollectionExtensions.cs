using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Logging;
using System;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Registers the audio system for Godot.
/// </summary>
public static class ServiceCollectionExtensions
{
    #region Api

    /// <summary>
    /// Registers <see cref="IAudioSystem"/> and Godot logging.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Add the <c>AudioEngine</c> node to the services as <see cref="IAudioEngine"/> yourself. It plays the audio.</item>
    /// <item>The node needs the system to update it. Game modules inject it into their nodes. Otherwise, call <c>DependencyInjector.InjectDependencies</c> with the node after building the services.</item>
    /// <item>The volumes of the groups are applied when the system is first requested from the services.</item>
    /// <item>Invalid groups or limits throw an <see cref="InvalidOperationException"/> at that moment.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="configure">Sets the options, such as how many voices can play at once.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAudioSystem(this IServiceCollection services, Action<AudioOptions> configure = null)
    {
        services.AddGodotLogging();
        services.AddAudioSystem(configure);

        return services;
    }

    #endregion
}
