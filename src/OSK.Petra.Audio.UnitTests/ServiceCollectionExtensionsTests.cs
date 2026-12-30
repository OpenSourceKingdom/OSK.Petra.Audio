using Microsoft.Extensions.DependencyInjection;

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
    }

    #endregion

    #region AddAudioSystem

    [Fact]
    public void AddAudioSystem_EmptyServiceCollection_ReturnsSameServiceCollection()
    {
        // Arrange

        // Act
        var result = _services.AddAudioSystem();

        // Assert
        Assert.Same(_services, result);
    }

    #endregion
}
