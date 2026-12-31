using Microsoft.Extensions.Logging.Abstractions;
using OSK.Petra.Audio.Internal;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.UnitTests._Helpers;

namespace OSK.Petra.Audio.UnitTests.Internal;

public class AudioVoiceTests
{
    #region Variables

    private readonly FakeAudioEngine _engine;
    private readonly AudioSystem _system;
    private readonly AudioVoice _voice;

    #endregion

    #region Constructors

    public AudioVoiceTests()
    {
        _engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { Priority = 3 }] };
        _system = new AudioSystem(_engine, Microsoft.Extensions.Options.Options.Create(new AudioOptions()), NullLogger<AudioSystem>.Instance);
        _voice = CreateVoice(new FakeAudioDefinition("engine", "SFX"));
    }

    #endregion

    #region Priority

    [Theory]
    [InlineData(null, 3)]
    [InlineData(0, 0)]
    [InlineData(7, 7)]
    public void Priority_AudioPriority_OverridesGroupPriority(int? audioPriority, int expected)
    {
        // Arrange
        var voice = CreateVoice(new FakeAudioDefinition("engine", "SFX") { Priority = audioPriority });

        // Act
        var priority = voice.Priority;

        // Assert
        Assert.Equal(expected, priority);
    }

    #endregion

    #region Name

    [Fact]
    public void Name_DefinitionRenamed_KeepsNameOfVoice()
    {
        // Arrange
        var audio = new FakeAudioDefinition("horn", "SFX");
        var voice = CreateVoice(audio);

        // Act
        audio.Name = "siren";

        // Assert
        Assert.Equal("horn", voice.Name.Name);
    }

    #endregion

    #region Volume

    [Theory]
    [InlineData(0.6f, 0.6f)]
    [InlineData(1.5f, 1)]
    [InlineData(-1, 0)]
    public void Volume_ActiveVoice_AppliesClampedVolume(float volume, float expected)
    {
        // Arrange
        _voice.Play();

        // Act
        _voice.Volume = volume;

        // Assert
        Assert.Equal(expected, _voice.Volume);
        Assert.Equal(expected, _engine.Players[0].Volume);
    }

    [Fact]
    public void Volume_NotANumber_KeepsVolume()
    {
        // Arrange
        _voice.Play();
        _voice.Volume = 0.5f;

        // Act
        _voice.Volume = float.NaN;

        // Assert
        Assert.Equal(0.5f, _voice.Volume);
        Assert.Equal(0.5f, _engine.Players[0].Volume);
    }

    [Fact]
    public void Volume_StoppedVoice_IsUsedTheNextTimeOnly()
    {
        // Arrange
        _voice.Play();
        _voice.Stop();
        _voice.Volume = 0.2f;

        // Act
        _voice.Play();

        // Assert
        Assert.Equal([1, 0.2f], _engine.Players.Select(player => player.Volume));
    }

    #endregion

    #region Information

    [Fact]
    public void Information_AvailableAudio_DescribesItWithoutPlaying()
    {
        // Arrange

        // Act
        var information = _voice.Information;

        // Assert
        Assert.Equal("engine.wav", Assert.IsType<AudioFileReference>(information!.Reference).Name);
        Assert.Equal(0, _engine.Players[0].PlayCount);
    }

    [Fact]
    public void Information_MissingAudio_IsNull()
    {
        // Arrange
        _engine.CreateError = "file is missing";

        // Act
        var information = _voice.Information;

        // Assert
        Assert.Null(information);
    }

    #endregion

    #region PlaybackTime

    [Theory]
    [InlineData(5, 5)]
    [InlineData(-5, 0)]
    public void PlaybackTime_ActiveVoice_MovesPlayer(double seconds, double expected)
    {
        // Arrange
        _voice.Play();

        // Act
        _voice.PlaybackTime = TimeSpan.FromSeconds(seconds);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(expected), _engine.Players[0].PlaybackTime);
        Assert.Equal(TimeSpan.FromSeconds(expected), _voice.PlaybackTime);
    }

    [Fact]
    public void PlaybackTime_BeforePlaying_StartsThereOnce()
    {
        // Arrange
        _voice.PlaybackTime = TimeSpan.FromSeconds(5);
        _voice.Play();
        _voice.Stop();

        // Act
        _voice.Play();

        // Assert
        Assert.Equal([5, 0], _engine.Players.Select(player => player.PlaybackTime.TotalSeconds));
    }

    #endregion

    #region Play

    [Fact]
    public void Play_NewVoice_StartsPlayer()
    {
        // Arrange
        var stateBefore = _voice.State;

        // Act
        var output = _voice.Play();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Stopped, stateBefore);
        Assert.Equal(AudioState.Playing, _voice.State);
        Assert.True(_voice.IsPlaying);
        Assert.Single(_engine.Players);
    }

    [Fact]
    public void Play_AlreadyPlaying_KeepsPlaying()
    {
        // Arrange
        _voice.Play();

        // Act
        _voice.Play();

        // Assert
        Assert.Equal(0, Assert.Single(_engine.Players).DisposeCount);
    }

    [Fact]
    public void Play_PausedVoice_ResumesSamePlayer()
    {
        // Arrange
        _voice.Play();
        _voice.Pause();

        // Act
        _voice.Play();

        // Assert
        Assert.Equal(AudioState.Playing, _voice.State);
        Assert.False(Assert.Single(_engine.Players).IsPaused);
    }

    [Fact]
    public void Play_StoppedWhilePaused_PlaysAgain()
    {
        // Arrange
        _voice.Play();
        _voice.Pause();
        _voice.Stop();

        // Act
        _voice.Play();

        // Assert
        Assert.Equal(AudioState.Playing, _voice.State);
        Assert.False(_engine.Players[1].IsPaused);
    }

    [Fact]
    public void Play_PlayerFails_ReturnsErrorAndCanPlayLater()
    {
        // Arrange
        _engine.PlayError = "device is missing";
        var failed = _voice.Play();
        _engine.PlayError = null;

        // Act
        var output = _voice.Play();

        // Assert
        Assert.False(failed.IsSuccessful);
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Playing, _voice.State);
        Assert.Equal([1, 0], _engine.Players.Select(player => player.DisposeCount));
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, true)]
    [InlineData(false, false, true)]
    [InlineData(true, true, false)]
    public void Play_AfterEnding_DependsOnLoopingUnlessOptionIsSet(bool isLooping, bool? releaseWhenEnded, bool expected)
    {
        // Arrange
        var audio = new FakeAudioDefinition("engine", "SFX") { IsLooping = isLooping };
        var voice = _system.CreateVoice(audio, new AudioVoiceOptions { ReleaseWhenEnded = releaseWhenEnded }).Data;
        voice.Play();
        voice.Stop();

        // Act
        var output = voice.Play();

        // Assert
        Assert.Equal(expected, output.IsSuccessful);
        Assert.Equal(expected, voice.IsPlaying);
    }

    [Fact]
    public void Play_AtLimitUntilOtherStops_IsSkippedThenPlays()
    {
        // Arrange
        var audio = new FakeAudioDefinition("horn", "SFX") { MaxVoices = 1 };
        var other = CreateVoice(audio);
        var voice = CreateVoice(audio);
        other.Play();
        var skippedOutput = voice.Play();
        var skippedState = voice.State;
        other.Stop();

        // Act
        voice.Play();

        // Assert
        Assert.True(skippedOutput.IsSuccessful);
        Assert.Equal(AudioState.Skipped, skippedState);
        Assert.Equal(AudioState.Playing, voice.State);
    }

    #endregion

    #region Pause

    [Fact]
    public void Pause_ActiveVoice_PausesPlayerOnce()
    {
        // Arrange
        _voice.Play();
        _voice.Pause();

        // Act
        _voice.Pause();

        // Assert
        Assert.Equal(AudioState.Paused, _voice.State);
        Assert.False(_voice.IsPlaying);
        Assert.True(_engine.Players[0].IsPaused);
        Assert.Equal(1, _engine.Players[0].SetPausedCount);
    }

    [Fact]
    public void Pause_StoppedVoice_ChangesNothing()
    {
        // Arrange
        _voice.Play();
        _voice.Stop();

        // Act
        _voice.Pause();

        // Assert
        Assert.Equal(AudioState.Stopped, _voice.State);
        Assert.Equal(0, _engine.Players[0].SetPausedCount);
    }

    #endregion

    #region Resume

    [Fact]
    public void Resume_PausedVoice_ResumesPlayer()
    {
        // Arrange
        _voice.Play();
        _voice.Pause();

        // Act
        _voice.Resume();

        // Assert
        Assert.Equal(AudioState.Playing, _voice.State);
        Assert.False(_engine.Players[0].IsPaused);
    }

    [Fact]
    public void Resume_GroupPaused_StaysPaused()
    {
        // Arrange
        _voice.Play();
        _voice.Pause();
        _system.PauseGroups();

        // Act
        _voice.Resume();

        // Assert
        Assert.Equal(AudioState.Paused, _voice.State);
        Assert.True(_engine.Players[0].IsPaused);
    }

    #endregion

    #region Reset

    [Fact]
    public void Reset_PausedVoice_GoesToBeginningAndStaysPaused()
    {
        // Arrange
        _voice.Play();
        _voice.PlaybackTime = TimeSpan.FromSeconds(5);
        _voice.Pause();

        // Act
        _voice.Reset();

        // Assert
        Assert.Equal(TimeSpan.Zero, _engine.Players[0].PlaybackTime);
        Assert.Equal(AudioState.Paused, _voice.State);
    }

    #endregion

    #region Stop

    [Fact]
    public void Stop_ActiveVoice_StopsPlayer()
    {
        // Arrange
        _voice.Play();

        // Act
        _voice.Stop();

        // Assert
        Assert.Equal(AudioState.Stopped, _voice.State);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
    }

    [Fact]
    public void Stop_FinishedVoice_KeepsHowItEnded()
    {
        // Arrange
        _voice.Play();
        _voice.End(AudioState.Finished);

        // Act
        _voice.Stop();

        // Assert
        Assert.Equal(AudioState.Finished, _voice.State);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
    }

    #endregion

    #region Dispose

    [Fact]
    public void Dispose_NeverPlayed_ReleasesPlayerOnceAndCannotPlay()
    {
        // Arrange
        _voice.Dispose();

        // Act
        _voice.Dispose();

        // Assert
        Assert.Equal(1, Assert.Single(_engine.Players).DisposeCount);
        Assert.False(_voice.Play().IsSuccessful);
    }

    [Fact]
    public void Dispose_PlayingVoice_StopsIt()
    {
        // Arrange
        _voice.Play();

        // Act
        _voice.Dispose();

        // Assert
        Assert.Equal(AudioState.Stopped, _voice.State);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
        Assert.False(_voice.Play().IsSuccessful);
    }

    #endregion

    #region WaitForEndAsync

    [Fact]
    public async Task WaitForEndAsync_VoiceEnds_ReturnsHowItEnded()
    {
        // Arrange
        _voice.Play();
        var first = _voice.WaitForEndAsync(TestContext.Current.CancellationToken);
        var second = _voice.WaitForEndAsync(TestContext.Current.CancellationToken);
        var completedEarly = first.IsCompleted;

        // Act
        _voice.End(AudioState.Interrupted);

        // Assert
        Assert.False(completedEarly);
        Assert.Equal(AudioState.Interrupted, await first);
        Assert.Equal(AudioState.Interrupted, await second);
    }

    [Fact]
    public async Task WaitForEndAsync_PlayedAgain_WaitsForTheNewEnd()
    {
        // Arrange
        _voice.Play();
        var first = _voice.WaitForEndAsync(TestContext.Current.CancellationToken);
        _voice.Stop();
        _voice.Play();
        var second = _voice.WaitForEndAsync(TestContext.Current.CancellationToken);
        var completedEarly = second.IsCompleted;

        // Act
        _voice.End(AudioState.Finished);

        // Assert
        Assert.False(completedEarly);
        Assert.Equal(AudioState.Stopped, await first);
        Assert.Equal(AudioState.Finished, await second);
    }

    [Fact]
    public async Task WaitForEndAsync_NotActive_ReturnsImmediately()
    {
        // Arrange
        _voice.Play();
        _voice.End(AudioState.Finished);

        // Act
        var state = await _voice.WaitForEndAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(AudioState.Finished, state);
    }

    [Fact]
    public async Task WaitForEndAsync_Cancelled_ThrowsAndKeepsPlaying()
    {
        // Arrange
        _voice.Play();
        using var cancellation = new CancellationTokenSource();
        var waiting = _voice.WaitForEndAsync(cancellation.Token);

        // Act
        await cancellation.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.Equal(AudioState.Playing, _voice.State);
    }

    #endregion

    #region Helpers

    private AudioVoice CreateVoice(IAudioDefinition audio) => (AudioVoice)_system.CreateVoice(audio, new AudioVoiceOptions { ReleaseWhenEnded = false }).Data;

    #endregion
}
