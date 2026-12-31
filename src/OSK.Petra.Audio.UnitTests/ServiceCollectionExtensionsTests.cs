using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Audio.UnitTests._Helpers;

namespace OSK.Petra.Audio.UnitTests;

public class ServiceCollectionExtensionsTests
{
    #region Variables

    private readonly ServiceCollection _services;

    #endregion

    #region Constructors

    public ServiceCollectionExtensionsTests()
    {
        _services = new ServiceCollection();
        _services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        _services.AddSingleton<IAudioEngine>(new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX")] });
    }

    #endregion

    #region AddAudioSystem

    [Fact]
    public void AddAudioSystem_EngineRegistered_ResolvesAudioSystem()
    {
        // Arrange

        // Act
        _services.AddAudioSystem();

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<AudioSystem>(provider.GetRequiredService<IAudioSystem>());
    }

    [Fact]
    public void AddAudioSystem_LimitConfigured_UsesIt()
    {
        // Arrange

        // Act
        _services.AddAudioSystem(options => options.MaxVoices = 1);

        // Assert
        using var provider = _services.BuildServiceProvider();
        var audio = provider.GetRequiredService<IAudioSystem>();
        audio.Play(new FakeAudioDefinition("first", "SFX"));
        Assert.Equal(AudioState.Skipped, audio.Play(new FakeAudioDefinition("second", "SFX")).Data.State);
    }

    #endregion
}
