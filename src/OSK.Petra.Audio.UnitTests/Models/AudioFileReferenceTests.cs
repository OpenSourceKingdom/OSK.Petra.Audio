using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.UnitTests.Models;

public class AudioFileReferenceTests
{
    #region Name

    [Theory]
    [InlineData("res://audio/horn.ogg", "horn.ogg")]
    [InlineData("C:\\audio\\horn.ogg", "horn.ogg")]
    [InlineData("horn.ogg", "horn.ogg")]
    public void Name_AnyKindOfPath_IsTheLastPart(string path, string expected)
    {
        // Arrange
        var reference = new AudioFileReference(path);

        // Act
        var name = reference.Name;

        // Assert
        Assert.Equal(expected, name);
    }

    #endregion
}