using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Audio;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Registers the audio system for Godot.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the services from <see cref="OSK.Petra.Audio.ServiceCollectionExtensions.AddAudioSystem"/>.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAudioSystem(this IServiceCollection services)
    {
        services.AddAudioSystem();

        return services;
    }
}
