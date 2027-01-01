using Microsoft.Extensions.Logging;
using Moq;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.UnitTests._Helpers;

namespace OSK.Petra.Audio.UnitTests.Internal;

public class AudioGroupTests
{
    #region Variables

    private readonly Mock<ILogger<AudioSystem>> _mockLogger;
    private readonly FakeAudioEngine _engine;
    private readonly IAudioGroup _master;
    private readonly IAudioGroup _music;
    private readonly IAudioGroup _effects;
    private readonly IAudioVoice _musicVoice;
    private readonly IAudioVoice _effectVoice;

    #endregion

    #region Constructors

    public AudioGroupTests()
    {
        _mockLogger = new Mock<ILogger<AudioSystem>>();
        _mockLogger.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _engine = new FakeAudioEngine
        {
            Groups = [new FakeAudioGroupDefinition("Music") { AllowPausing = false, DisplayName = "Songs", Description = "Background music" }, new FakeAudioGroupDefinition("SFX")]
        };
        var system = new AudioSystem(_engine, Microsoft.Extensions.Options.Options.Create(new AudioOptions()), _mockLogger.Object);
        _master = system.Groups[AudioGroupName.Master];
        _music = system.Groups["Music"];
        _effects = system.Groups["SFX"];
        _musicVoice = system.Play(new FakeAudioDefinition("song", "Music")).Data;
        _effectVoice = system.Play(new FakeAudioDefinition("gunshot", "SFX")).Data;
    }

    #endregion

    #region DisplayName

    [Fact]
    public void DisplayName_SetOrNot_FallsBackToName()
    {
        // Arrange

        // Act
        string[] names = [_music.DisplayName, _effects.DisplayName];

        // Assert
        Assert.Equal(["Songs", "SFX"], names);
    }

    #endregion

    #region Description

    [Fact]
    public void Description_SetOrNot_IsNullWithoutOne()
    {
        // Arrange

        // Act
        string?[] descriptions = [_music.Description, _effects.Description, _master.Description];

        // Assert
        Assert.Equal(["Background music", null, null], descriptions);
    }

    #endregion

    #region Volume

    [Theory]
    [InlineData(0.2f, 0.2f)]
    [InlineData(1.5f, 1)]
    [InlineData(-1, 0)]
    [InlineData(float.NaN, 1)]
    public void Volume_Changed_AppliesToEngineAndKeepsVoiceVolume(float volume, float expected)
    {
        // Arrange

        // Act
        _effects.Volume = volume;

        // Assert
        Assert.Equal(expected, _effects.Volume);
        Assert.Same(_effects, _engine.AppliedGroups[^1]);
        Assert.Equal(1, _effectVoice.Volume);
        Assert.Equal(1, _music.Volume);
    }

    [Fact]
    public void Volume_Master_KeepsVolumeOfOtherGroups()
    {
        // Arrange
        _effects.Volume = 0.5f;

        // Act
        _master.Volume = 0.2f;

        // Assert
        Assert.Same(_master, _engine.AppliedGroups[^1]);
        Assert.Equal(0.2f, _master.Volume);
        Assert.Equal(0.5f, _effects.Volume);
    }

    [Fact]
    public void Volume_RepeatedlyAboveOne_LogsItOnce()
    {
        // Arrange

        // Act
        _effects.Volume = 50;
        _effects.Volume = 60;

        // Assert
        Assert.Equal(1, _effects.Volume);
        Assert.Single(_mockLogger.Invocations, invocation => invocation.Method.Name == nameof(ILogger.Log));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void Volume_NotAboveOne_LogsNothing(float volume)
    {
        // Arrange

        // Act
        _effects.Volume = volume;

        // Assert
        Assert.DoesNotContain(_mockLogger.Invocations, invocation => invocation.Method.Name == nameof(ILogger.Log));
    }

    [Fact]
    public void Volume_EngineKeepsFailing_LogsItOnce()
    {
        // Arrange
        _engine.ApplyError = "no bus";

        // Act
        _effects.Volume = 0.1f;
        _effects.Volume = 0.2f;

        // Assert
        Assert.Equal(0.2f, _effects.Volume);
        Assert.Single(_mockLogger.Invocations, invocation => invocation.Method.Name == nameof(ILogger.Log));
    }

    #endregion

    #region IsMuted
    [Fact]
    public void IsMuted_Changed_AppliesToEngine()
    {
        // Arrange
        _engine.AppliedGroups.Clear();

        // Act
        _music.IsMuted = true;

        // Assert
        Assert.True(_music.IsMuted);
        Assert.Same(_music, Assert.Single(_engine.AppliedGroups));
        Assert.False(_effects.IsMuted);
    }

    [Fact]
    public void IsMuted_MasterMutedAndUnmuted_KeepsMuteOfOtherGroups()
    {
        // Arrange
        _effects.IsMuted = true;
        _master.IsMuted = true;

        // Act
        _master.IsMuted = false;

        // Assert
        Assert.False(_master.IsMuted);
        Assert.True(_effects.IsMuted);
        Assert.False(_music.IsMuted);
    }

    #endregion

    #region IsPlaying

    [Fact]
    public void IsPlaying_OnlyOtherGroupPlays_IsFalse()
    {
        // Arrange
        _effectVoice.Stop();

        // Act
        bool[] playing = [_master.IsPlaying, _music.IsPlaying, _effects.IsPlaying];

        // Assert
        Assert.Equal([true, true, false], playing);
    }

    #endregion

    #region Play

    [Fact]
    public void Play_GroupAndVoicePaused_ContinuesBoth()
    {
        // Arrange
        _effectVoice.Pause();
        _effects.Pause();

        // Act
        var output = _effects.Play();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.False(_effects.IsPaused);
        Assert.Equal(AudioState.Playing, _effectVoice.State);
    }

    [Fact]
    public void Play_GroupThatDoesNotAllowPausing_ContinuesPausedVoice()
    {
        // Arrange
        _musicVoice.Pause();

        // Act
        var output = _music.Play();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Playing, _musicVoice.State);
    }

    #endregion

    #region Pause

    [Fact]
    public void Pause_OneGroup_PausesItsVoices()
    {
        // Arrange

        // Act
        _effects.Pause();

        // Assert
        Assert.True(_effects.IsPaused);
        Assert.Equal(AudioState.Paused, _effectVoice.State);
        Assert.Equal(AudioState.Playing, _musicVoice.State);
    }

    [Fact]
    public void Pause_Master_PausesGroupsThatAllowIt()
    {
        // Arrange

        // Act
        _master.Pause();

        // Assert
        Assert.True(_master.IsPaused);
        Assert.Equal(AudioState.Paused, _effectVoice.State);
        Assert.Equal(AudioState.Playing, _musicVoice.State);
    }

    [Fact]
    public void Pause_GroupThatDoesNotAllowIt_KeepsPlaying()
    {
        // Arrange

        // Act
        _music.Pause();

        // Assert
        Assert.False(_music.IsPaused);
        Assert.Equal(AudioState.Playing, _musicVoice.State);
    }

    #endregion

    #region Resume

    [Fact]
    public void Resume_VoicePausedByGame_StaysPaused()
    {
        // Arrange
        _effectVoice.Pause();
        _effects.Pause();

        // Act
        _effects.Resume();

        // Assert
        Assert.False(_effects.IsPaused);
        Assert.Equal(AudioState.Paused, _effectVoice.State);
    }

    #endregion

    #region Reset

    [Fact]
    public void Reset_OneGroup_GoesToBeginningOfItsVoices()
    {
        // Arrange
        _musicVoice.PlaybackTime = TimeSpan.FromSeconds(5);
        _effectVoice.PlaybackTime = TimeSpan.FromSeconds(5);

        // Act
        _effects.Reset();

        // Assert
        Assert.Equal(TimeSpan.Zero, _effectVoice.PlaybackTime);
        Assert.Equal(TimeSpan.FromSeconds(5), _musicVoice.PlaybackTime);
    }

    #endregion

    #region Stop

    [Fact]
    public void Stop_OneGroup_StopsItsVoices()
    {
        // Arrange

        // Act
        _effects.Stop();

        // Assert
        Assert.Equal(AudioState.Stopped, _effectVoice.State);
        Assert.Equal(AudioState.Playing, _musicVoice.State);
    }

    [Fact]
    public void Stop_Master_StopsEveryVoice()
    {
        // Arrange

        // Act
        _master.Stop();

        // Assert
        Assert.Equal(AudioState.Stopped, _effectVoice.State);
        Assert.Equal(AudioState.Stopped, _musicVoice.State);
    }

    #endregion
}
