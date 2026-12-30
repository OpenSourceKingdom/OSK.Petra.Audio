using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Ports;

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
        _services.AddSingleton(Mock.Of<IAudioEngine>());
    }

    #endregion

    #region AddAudio

    [Fact]
    public void AddAudio_NullOptions_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert
        Assert.Throws<ArgumentNullException>(() => _services.AddAudio(null!));
    }

    [Fact]
    public void AddAudio_EngineRegistered_ResolvesAudioService()
    {
        // Arrange

        // Act
        _services.AddAudio(_ => { });

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<AudioService>(provider.GetRequiredService<IAudioService>());
    }

    #endregion
}
