using Microsoft.Extensions.DependencyInjection;

namespace OSK.Petra.Audio;

/// <summary>
/// Registers the audio system.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the services of the audio system.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAudioSystem(this IServiceCollection services)
    {
        return services;
    }
}
