using Microsoft.Extensions.Logging.Abstractions;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.UnitTests._Helpers;

namespace OSK.Petra.Audio.UnitTests.Internal;

public class AudioGroupCollectionTests
{
    #region Variables

    private readonly IAudioGroupCollection _groups;

    #endregion

    #region Constructors

    public AudioGroupCollectionTests()
    {
        var engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("Music"), new FakeAudioGroupDefinition("SFX")] };
        _groups = new AudioSystem(engine, Microsoft.Extensions.Options.Options.Create(new AudioOptions()), NullLogger<AudioSystem>.Instance).Groups;
    }

    #endregion

    #region Item

    [Fact]
    public void Item_ExistingGroup_ReturnsTheSameOneAsEnumerating()
    {
        // Arrange

        // Act
        var group = _groups["SFX"];

        // Assert
        Assert.Equal(3, _groups.Count);
        Assert.Same(_groups.Last(), group);
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("sfx")]
    [InlineData("")]
    public void Item_UnknownName_ThrowsKeyNotFoundException(string name)
    {
        // Arrange/Act/Assert
        Assert.Throws<KeyNotFoundException>(() => _groups[name]);
    }

    #endregion
}