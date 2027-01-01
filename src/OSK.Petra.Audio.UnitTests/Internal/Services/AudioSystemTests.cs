using Microsoft.Extensions.Logging;
using Moq;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.UnitTests._Helpers;
using System.Numerics;

namespace OSK.Petra.Audio.UnitTests.Internal.Services;

public class AudioSystemTests
{
    #region Variables

    private readonly Mock<ILogger<AudioSystem>> _mockLogger;
    private readonly FakeAudioEngine _engine;
    private readonly AudioSystem _system;

    #endregion

    #region Constructors

    public AudioSystemTests()
    {
        _mockLogger = new Mock<ILogger<AudioSystem>>();
        _mockLogger.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        _engine = new FakeAudioEngine
        {
            Groups =
            [
                new FakeAudioGroupDefinition("Music") { AllowPausing = false, Priority = 10, DefaultVolume = 0.5f },
                new FakeAudioGroupDefinition("SFX"),
                new FakeAudioGroupDefinition("Ambience")
            ]
        };
        _system = CreateSystem(_engine);
    }

    #endregion

    #region AudioSystem

    [Fact]
    public void AudioSystem_ValidGroups_AppliesDefaultVolumesWithMasterFirst()
    {
        // Arrange
        var engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { DefaultVolume = 0.3f }] };

        // Act
        CreateSystem(engine);

        // Assert
        Assert.Collection(engine.AppliedGroups,
            master =>
            {
                Assert.True(master.IsMaster);
                Assert.Equal(1, master.Volume);
            },
            effects =>
            {
                Assert.Equal("SFX", effects.Name);
                Assert.Equal(0.3f, effects.Volume);
            });
    }

    [Fact]
    public void AudioSystem_InvalidGroupSetup_ThrowsInvalidOperationException()
    {
        // Arrange
        IAudioGroupDefinition[][] setups =
        [
            [null!],
            [new FakeAudioGroupDefinition(" ")],
            [new FakeAudioGroupDefinition("SFX"), new FakeAudioGroupDefinition("SFX")],
            [new FakeAudioGroupDefinition("SFX") { MaxVoices = 0 }],
            [new FakeAudioGroupDefinition("SFX") { DefaultVolume = float.NaN }],
            [new FakeAudioGroupDefinition(AudioGroupName.Master) { MaxVoices = 5 }]
        ];

        // Act/Assert
        Assert.All(setups, groups => Assert.Throws<InvalidOperationException>(() => CreateSystem(new FakeAudioEngine { Groups = groups })));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(32, 0)]
    public void AudioSystem_NoRoomForAnyVoice_ThrowsInvalidOperationException(int maxVoices, int? engineMaxVoices)
    {
        // Arrange/Act/Assert
        Assert.Throws<InvalidOperationException>(() => CreateSystem(new FakeAudioEngine { MaxVoices = engineMaxVoices }, new AudioOptions { MaxVoices = maxVoices }));
    }

    [Fact]
    public void AudioSystem_DefaultVolumeAboveOne_LogsWarningAndUsesFullVolume()
    {
        // Arrange
        var engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { DefaultVolume = 50 }] };

        // Act
        var system = CreateSystem(engine);

        // Assert
        Assert.Equal(1, system.Groups["SFX"].Volume);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void AudioSystem_EngineDoesNotHaveGroup_LogsWarning()
    {
        // Arrange
        var engine = new FakeAudioEngine { ApplyError = "no bus" };

        // Act
        CreateSystem(engine);

        // Assert
        Assert.Equal(1, CountLogs());
    }

    #endregion

    #region Groups

    [Fact]
    public void Groups_NoMasterSetUp_StartsWithMaster()
    {
        // Arrange

        // Act
        var groups = _system.Groups;

        // Assert
        Assert.Equal(["Master", "Music", "SFX", "Ambience"], groups.Select(group => group.Name.Name));
        Assert.Equal([true, false, false, false], groups.Select(group => group.IsMaster));
    }

    [Fact]
    public void Groups_MasterSetUp_UsesItsSettings()
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine
        {
            Groups = [new FakeAudioGroupDefinition("SFX"), new FakeAudioGroupDefinition(AudioGroupName.Master) { DisplayName = "Overall", DefaultVolume = 0.8f }]
        });

        // Act
        var groups = system.Groups;

        // Assert
        Assert.Equal(2, groups.Count);
        Assert.Equal("Overall", groups.First().DisplayName);
        Assert.Equal(0.8f, groups.First().Volume);
    }

    #endregion

    #region Play

    [Fact]
    public void Play_ValidAudio_StartsPlayer()
    {
        // Arrange
        var audio = CreateAudio();

        // Act
        var output = _system.Play(audio);

        // Assert
        var player = Assert.Single(_engine.Players);
        Assert.Same(audio, player.Audio);
        Assert.Null(player.Position);
        Assert.Equal(1, player.Volume);
        Assert.False(player.IsPaused);
        Assert.Equal(AudioState.Playing, output.Data.State);
        Assert.Equal("gunshot", output.Data.Name.Name);
    }

    [Fact]
    public void Play_SameAudioTwice_StartsSeparateVoices()
    {
        // Arrange
        var first = _system.Play(CreateAudio()).Data;
        var second = _system.Play(CreateAudio()).Data;

        // Act
        first.Stop();

        // Assert
        Assert.Equal(AudioState.Stopped, first.State);
        Assert.Equal(AudioState.Playing, second.State);
    }

    [Fact]
    public void Play_FixedPosition_StartsPlayerThere()
    {
        // Arrange
        var placement = AudioPlacement.At(new SpatialPosition(new Vector2(3, 4)));

        // Act
        _system.Play(CreateAudio(), placement);

        // Assert
        var position = Assert.Single(_engine.Players).Position!.Value;
        Assert.True(position.Is2D);
        Assert.Equal(new Vector3(3, 4, 0), position.Value);
    }

    [Fact]
    public void Play_FollowingTarget_StartsPlayerAtTarget()
    {
        // Arrange
        var target = new FakeAudioTarget { Position = new Vector3(1, 1, 1) };

        // Act
        _system.Play(CreateAudio(), AudioPlacement.Following(target));

        // Assert
        Assert.Equal(new Vector3(1, 1, 1), Assert.Single(_engine.Players).Position!.Value.Value);
    }

    [Fact]
    public void Play_TargetAlreadyRemoved_ReturnsInvalidRequest()
    {
        // Arrange
        var target = new FakeAudioTarget { Position = null };

        // Act
        var output = _system.Play(CreateAudio(), AudioPlacement.Following(target));

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
        Assert.Empty(_engine.Players);
    }

    [Fact]
    public void Play_NullAudio_ReturnsInvalidRequest()
    {
        // Arrange
        IAudioDefinition audio = null!;

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
        Assert.Null(output.Data);
    }

    [Theory]
    [InlineData("", "SFX", null, 400)]
    [InlineData("gunshot", "Master", null, 400)]
    [InlineData("gunshot", "SFX", 0, 400)]
    [InlineData("gunshot", "Unknown", null, 404)]
    [InlineData("gunshot", "", null, 404)]
    public void Play_InvalidAudio_ReturnsError(string name, string group, int? maxVoices, int expectedStatus)
    {
        // Arrange
        var audio = new FakeAudioDefinition(name, group) { MaxVoices = maxVoices };

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(expectedStatus, output.StatusCode.Status.Code);
        Assert.Empty(_engine.Players);
    }

    [Fact]
    public void Play_SameFailureRepeats_LogsItOnce()
    {
        // Arrange
        _engine.CreateError = "file is missing";

        // Act
        for (var i = 0; i < 60; i++)
        {
            Assert.False(_system.Play(CreateAudio()).IsSuccessful);
        }

        // Assert
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void Play_FailsAgainAfterPlaying_LogsItAgain()
    {
        // Arrange
        _engine.CreateError = "file is missing";
        _system.Play(CreateAudio());
        _engine.CreateError = null;
        _system.Play(CreateAudio());
        _engine.CreateError = "file is missing";

        // Act
        _system.Play(CreateAudio());

        // Assert
        Assert.Equal(2, CountLogs());
    }

    [Fact]
    public void Play_GroupLimitChangedToZero_IsSkipped()
    {
        // Arrange
        var group = new FakeAudioGroupDefinition("SFX");
        var system = CreateSystem(new FakeAudioEngine { Groups = [group] });
        group.MaxVoices = 0;

        // Act
        var output = system.Play(CreateAudio());

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Skipped, output.Data.State);
    }

    [Fact]
    public void Play_VolumeIsNotANumber_LogsItAndUsesFullVolume()
    {
        // Arrange
        var options = new AudioVoiceOptions { Volume = float.NaN };

        // Act
        var output = _system.Play(CreateAudio(), options);

        // Assert
        Assert.Equal(1, output.Data.Volume);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void Play_VolumeRepeatedlyAboveOne_LogsItOnceAndUsesFullVolume()
    {
        // Arrange
        var options = new AudioVoiceOptions { Volume = 50 };
        _system.Play(CreateAudio(), options);

        // Act
        var output = _system.Play(CreateAudio(), options);

        // Assert
        Assert.Equal(1, output.Data.Volume);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void Play_WithinRepeatDelay_IsSkipped()
    {
        // Arrange
        var audio = CreateAudio(repeatDelay: 1);
        _system.Play(audio);
        _system.Update(TimeSpan.FromSeconds(0.5));

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Skipped, output.Data.State);
        Assert.Single(_engine.Players);
    }

    [Fact]
    public void Play_AfterRepeatDelay_Plays()
    {
        // Arrange
        var audio = CreateAudio(repeatDelay: 1);
        _system.Play(audio);
        _system.Update(TimeSpan.FromSeconds(1));

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(AudioState.Playing, output.Data.State);
    }

    [Fact]
    public void Play_FailedAudio_DoesNotUseRepeatDelay()
    {
        // Arrange
        var audio = CreateAudio(repeatDelay: 1);
        _engine.CreateError = "file is missing";
        _system.Play(audio);
        _engine.CreateError = null;

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(AudioState.Playing, output.Data.State);
    }

    [Fact]
    public async Task Play_SkippedVoice_IsSafeToUse()
    {
        // Arrange
        var audio = CreateAudio(repeatDelay: 1);
        _system.Play(audio);

        // Act
        var skipped = _system.Play(audio).Data;
        skipped.Volume = 0.5f;
        skipped.Pause();
        skipped.Resume();
        skipped.Stop();

        // Assert
        Assert.Equal(AudioState.Skipped, skipped.State);
        Assert.Equal("gunshot", skipped.Name.Name);
        Assert.Equal(AudioState.Skipped, await skipped.WaitForEndAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Play_AudioLimitWithSkip_SkipsNewVoices()
    {
        // Arrange
        var audio = CreateAudio("explosion", maxVoices: 8);

        // Act
        var states = Enumerable.Range(0, 50).Select(_ => _system.Play(audio).Data).ToArray();

        // Assert
        Assert.Equal(8, states.Count(voice => voice.State is AudioState.Playing));
        Assert.Equal(42, states.Count(voice => voice.State is AudioState.Skipped));
        Assert.Equal(8, _engine.Players.Count);
    }

    [Fact]
    public void Play_AudioLimitWithRemoveOldest_KeepsNewestVoices()
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { LimitStrategy = AudioLimitStrategy.RemoveOldest }] });
        var audio = CreateAudio("explosion", maxVoices: 8);

        // Act
        var voices = Enumerable.Range(0, 50).Select(_ => system.Play(audio).Data).ToArray();

        // Assert
        Assert.All(voices[..42], voice => Assert.Equal(AudioState.Interrupted, voice.State));
        Assert.All(voices[42..], voice => Assert.Equal(AudioState.Playing, voice.State));
    }

    [Theory]
    [InlineData(AudioLimitStrategy.Skip, AudioState.Playing, AudioState.Skipped)]
    [InlineData(AudioLimitStrategy.RemoveOldest, AudioState.Interrupted, AudioState.Playing)]
    public void Play_GroupLimitWithEqualPriority_UsesGroupStrategy(AudioLimitStrategy strategy, AudioState expectedOldest, AudioState expectedNew)
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine
        {
            Groups = [new FakeAudioGroupDefinition("SFX") { MaxVoices = 2, LimitStrategy = strategy }, new FakeAudioGroupDefinition("Ambience")]
        });
        var ambience = system.Play(CreateAudio("wind", "Ambience")).Data;
        var oldest = system.Play(CreateAudio("first")).Data;
        var newest = system.Play(CreateAudio("second")).Data;

        // Act
        var added = system.Play(CreateAudio("third")).Data;

        // Assert
        Assert.Equal(expectedOldest, oldest.State);
        Assert.Equal(expectedNew, added.State);
        Assert.Equal(AudioState.Playing, newest.State);
        Assert.Equal(AudioState.Playing, ambience.State);
    }

    [Theory]
    [InlineData(AudioLimitStrategy.Skip, AudioState.Playing, AudioState.Skipped)]
    [InlineData(AudioLimitStrategy.RemoveOldest, AudioState.Interrupted, AudioState.Playing)]
    public void Play_GameLimitWithEqualPriority_UsesGameStrategy(AudioLimitStrategy strategy, AudioState expectedOldest, AudioState expectedNew)
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine { Groups = _engine.Groups }, new AudioOptions { MaxVoices = 2, LimitStrategy = strategy });
        var music = system.Play(CreateAudio("music", "Music")).Data;
        var oldest = system.Play(CreateAudio("first")).Data;

        // Act
        var added = system.Play(CreateAudio("second", "Ambience")).Data;

        // Assert
        Assert.Equal(AudioState.Playing, music.State);
        Assert.Equal(expectedOldest, oldest.State);
        Assert.Equal(expectedNew, added.State);
    }

    [Fact]
    public void Play_LimitWithLessImportantVoices_ReplacesOldestOfTheLeastImportant()
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { MaxVoices = 3 }] });
        var important = system.Play(CreateAudio("important", priority: 5)).Data;
        var oldest = system.Play(CreateAudio("first", priority: 1)).Data;
        var newer = system.Play(CreateAudio("second", priority: 1)).Data;

        // Act
        var added = system.Play(CreateAudio("new", priority: 5)).Data;

        // Assert
        Assert.Equal(AudioState.Playing, added.State);
        Assert.Equal(AudioState.Interrupted, oldest.State);
        Assert.Equal(AudioState.Playing, newer.State);
        Assert.Equal(AudioState.Playing, important.State);
    }

    [Fact]
    public void Play_LimitWithMoreImportantVoices_IsSkippedEvenWithRemoveOldest()
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine { Groups = _engine.Groups }, new AudioOptions { MaxVoices = 1, LimitStrategy = AudioLimitStrategy.RemoveOldest });
        var music = system.Play(CreateAudio("music", "Music")).Data;

        // Act
        var added = system.Play(CreateAudio()).Data;

        // Assert
        Assert.Equal(AudioState.Skipped, added.State);
        Assert.Equal(AudioState.Playing, music.State);
    }

    [Fact]
    public void Play_EveryLimitFull_ReplacesOneVoice()
    {
        // Arrange
        var engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { MaxVoices = 2, LimitStrategy = AudioLimitStrategy.RemoveOldest }] };
        var system = CreateSystem(engine, new AudioOptions { MaxVoices = 2 });
        system.Play(CreateAudio("other"));
        system.Play(CreateAudio(maxVoices: 1));

        // Act
        var added = system.Play(CreateAudio(maxVoices: 1)).Data;

        // Assert
        Assert.Equal(AudioState.Playing, added.State);
        Assert.Equal([0, 1, 0], engine.Players.Select(player => player.DisposeCount));
    }

    [Fact]
    public void Play_EngineLimitIsLower_UsesEngineLimit()
    {
        // Arrange
        var system = CreateSystem(new FakeAudioEngine { Groups = _engine.Groups, MaxVoices = 1 });
        system.Play(CreateAudio("first"));

        // Act
        var output = system.Play(CreateAudio("second"));

        // Assert
        Assert.Equal(AudioState.Skipped, output.Data.State);
    }

    [Fact]
    public void Play_ReplacementFailsToStart_KeepsOldVoice()
    {
        // Arrange
        var engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX") { MaxVoices = 1, LimitStrategy = AudioLimitStrategy.RemoveOldest }] };
        var system = CreateSystem(engine);
        var old = system.Play(CreateAudio("first")).Data;
        engine.CreateError = "file is missing";

        // Act
        var output = system.Play(CreateAudio("second"));

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.Equal(AudioState.Playing, old.State);
    }

    [Fact]
    public void Play_EndedVoices_DoNotCountTowardsLimits()
    {
        // Arrange
        var audio = CreateAudio(maxVoices: 1);
        _system.Play(audio).Data.Stop();

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(AudioState.Playing, output.Data.State);
    }

    [Fact]
    public void Play_PausedVoices_CountTowardsLimits()
    {
        // Arrange
        var audio = CreateAudio(maxVoices: 1);
        _system.Play(audio).Data.Pause();

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(AudioState.Skipped, output.Data.State);
    }

    [Fact]
    public void Play_GroupPaused_WaitsUntilResumed()
    {
        // Arrange
        _system.PauseGroups();
        var voice = _system.Play(CreateAudio()).Data;
        var stateWhilePaused = voice.State;
        var wasPlayerPaused = _engine.Players[0].IsPaused;

        // Act
        _system.ResumeGroups();

        // Assert
        var player = Assert.Single(_engine.Players);
        Assert.True(wasPlayerPaused);
        Assert.Equal(AudioState.Paused, stateWhilePaused);
        Assert.Equal(AudioState.Playing, voice.State);
        Assert.False(player.IsPaused);
    }

    [Fact]
    public async Task Play_TokenCancelled_StopsOnlyItsVoicesImmediately()
    {
        // Arrange
        using var house = new CancellationTokenSource();
        using var city = new CancellationTokenSource();
        var door = _system.Play(CreateAudio("door"), new AudioVoiceOptions { CancellationToken = house.Token }).Data;
        var clock = _system.Play(CreateAudio("clock", isLooping: true), AudioPlacement.Following(new FakeAudioTarget()),
            new AudioVoiceOptions { CancellationToken = house.Token }).Data;
        var radio = _system.Play(CreateAudio("radio"), new AudioVoiceOptions { CancellationToken = house.Token }).Data;
        var traffic = _system.Play(CreateAudio("traffic"), new AudioVoiceOptions { CancellationToken = city.Token }).Data;
        radio.Pause();
        var waiting = door.WaitForEndAsync(TestContext.Current.CancellationToken);

        // Act
        house.Cancel();

        // Assert
        Assert.Equal([AudioState.Stopped, AudioState.Stopped, AudioState.Stopped], new[] { door.State, clock.State, radio.State });
        Assert.Equal(AudioState.Playing, traffic.State);
        Assert.Equal([1, 1, 1, 0], _engine.Players.Select(player => player.DisposeCount));
        Assert.Equal(AudioState.Stopped, await waiting);
    }

    [Fact]
    public void Play_OnlyToken_StartsVoiceThatStopsWhenCancelled()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var voice = _system.Play(CreateAudio(), level.Token).Data;
        var stateBefore = voice.State;

        // Act
        level.Cancel();

        // Assert
        Assert.Equal(AudioState.Playing, stateBefore);
        Assert.Equal(AudioState.Stopped, voice.State);
    }

    [Fact]
    public void Play_PlacementAndToken_StartsVoiceThereThatStopsWhenCancelled()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var voice = _system.Play(CreateAudio(), AudioPlacement.At(new SpatialPosition(new Vector3(1, 2, 3))), level.Token).Data;
        var stateBefore = voice.State;

        // Act
        level.Cancel();

        // Assert
        Assert.Equal(AudioState.Playing, stateBefore);
        Assert.Equal(new Vector3(1, 2, 3), voice.SpatialPosition.Value);
        Assert.Equal(AudioState.Stopped, voice.State);
    }

    [Fact]
    public void Play_TokenAlreadyCancelled_PlaysNothingWithoutError()
    {
        // Arrange
        var options = new AudioVoiceOptions { CancellationToken = new CancellationToken(canceled: true) };

        // Act
        var output = _system.Play(CreateAudio(), options);

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Stopped, output.Data.State);
        Assert.Empty(_engine.Players);
        Assert.Equal(0, CountLogs());
    }

    [Fact]
    public void Play_TokenCancelledAfterVoiceEnded_LeavesVoiceAlone()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var voice = _system.Play(CreateAudio(), new AudioVoiceOptions { CancellationToken = level.Token, ReleaseWhenEnded = false }).Data;
        _engine.Players[0].IsPlaying = false;
        _system.Update(TimeSpan.FromSeconds(0.016));

        // Act
        level.Cancel();

        // Assert
        Assert.Equal(AudioState.Finished, voice.State);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
    }

    [Fact]
    public void Play_OtherVoiceWithSameTokenEnded_StillStopsWhenCancelled()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var options = new AudioVoiceOptions { CancellationToken = level.Token };
        var ended = _system.Play(CreateAudio("door"), options).Data;
        var playing = _system.Play(CreateAudio("clock"), options).Data;
        ended.Dispose();
        var stateAfterOtherEnded = playing.State;

        // Act
        level.Cancel();

        // Assert
        Assert.Equal(AudioState.Playing, stateAfterOtherEnded);
        Assert.Equal(AudioState.Stopped, playing.State);
        Assert.Equal([1, 1], _engine.Players.Select(player => player.DisposeCount));
    }

    [Fact]
    public void Play_VoicePlayedAgainThenTokenCancelled_StopsIt()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var voice = _system.Play(CreateAudio(isLooping: true), new AudioVoiceOptions { CancellationToken = level.Token }).Data;
        voice.Stop();
        voice.Play();

        // Act
        level.Cancel();

        // Assert
        Assert.Equal(AudioState.Stopped, voice.State);
        Assert.Equal([1, 1], _engine.Players.Select(player => player.DisposeCount));
    }

    [Fact]
    public void Play_LimitFullOfCancelledVoices_StartsVoice()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var audio = CreateAudio(maxVoices: 1);
        _system.Play(audio, new AudioVoiceOptions { CancellationToken = level.Token });
        level.Cancel();

        // Act
        var output = _system.Play(audio);

        // Assert
        Assert.Equal(AudioState.Playing, output.Data.State);
    }

    #endregion

    #region CreateVoice

    [Fact]
    public void CreateVoice_OnlyToken_WaitsAndIsReleasedWhenCancelled()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        _system.CreateVoice(CreateAudio(), level.Token);
        _system.CreateVoice(CreateAudio(), AudioPlacement.At(default), level.Token);

        // Act
        level.Cancel();

        // Assert
        Assert.Equal([0, 0], _engine.Players.Select(player => player.PlayCount));
        Assert.Equal([1, 1], _engine.Players.Select(player => player.DisposeCount));
    }

    [Fact]
    public void CreateVoice_TokenCancelledBeforePlaying_ReleasesPlayerAndNeverPlays()
    {
        // Arrange
        using var level = new CancellationTokenSource();
        var voice = _system.CreateVoice(CreateAudio(), new AudioVoiceOptions { CancellationToken = level.Token }).Data;
        level.Cancel();

        // Act
        var output = voice.Play();

        // Assert
        var player = Assert.Single(_engine.Players);
        Assert.True(output.IsSuccessful);
        Assert.Equal(AudioState.Stopped, voice.State);
        Assert.Equal(0, player.PlayCount);
        Assert.Equal(1, player.DisposeCount);
        Assert.Equal(0, CountLogs());
    }

    [Fact]
    public void CreateVoice_TokenAlreadyCancelled_PreparesNothing()
    {
        // Arrange
        var options = new AudioVoiceOptions { CancellationToken = new CancellationToken(canceled: true) };

        // Act
        var output = _system.CreateVoice(CreateAudio(), options);

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Empty(_engine.Players);
    }

    [Fact]
    public void CreateVoice_ValidAudio_WaitsUntilPlayed()
    {
        // Arrange

        // Act
        var output = _system.CreateVoice(CreateAudio());

        // Assert
        Assert.Equal(AudioState.Stopped, output.Data.State);
        Assert.IsNotAssignableFrom<ISpatialAudioVoice>(output.Data);
        Assert.Equal(0, Assert.Single(_engine.Players).PlayCount);
    }

    [Fact]
    public void CreateVoice_MissingAudio_ReturnsErrorBeforePlaying()
    {
        // Arrange
        _engine.CreateError = "file is missing";

        // Act
        var output = _system.CreateVoice(CreateAudio());

        // Assert
        Assert.Equal(OutputStatus.DataNotFound, output.StatusCode.Status);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void CreateVoice_StartImmediatelyWithOptions_AppliesThem()
    {
        // Arrange
        var options = new AudioVoiceOptions { StartImmediately = true, Volume = 0.4f, PlaybackTime = TimeSpan.FromSeconds(5) };

        // Act
        var output = _system.CreateVoice(CreateAudio(), options);

        // Assert
        var player = Assert.Single(_engine.Players);
        Assert.Equal(AudioState.Playing, output.Data.State);
        Assert.Equal(1, player.PlayCount);
        Assert.Equal(0.4f, player.Volume);
        Assert.Equal(TimeSpan.FromSeconds(5), player.PlaybackTime);
    }

    [Fact]
    public void CreateVoice_WithPlacement_KnowsItsSpatialPosition()
    {
        // Arrange
        var target = new FakeAudioTarget { Position = new Vector3(1, 2, 3) };

        // Act
        var output = _system.CreateVoice(CreateAudio(), AudioPlacement.Following(target));

        // Assert
        Assert.Equal(new Vector3(1, 2, 3), output.Data.SpatialPosition.Value);
        Assert.Equal(new Vector3(1, 2, 3), Assert.Single(_engine.Players).Position!.Value.Value);
    }

    [Fact]
    public void CreateVoice_InvalidRequest_ReturnsError()
    {
        // Arrange
        IAudioDefinition audio = null!;

        // Act
        Output[] outputs =
        [
            _system.CreateVoice(audio),
            _system.CreateVoice(audio, AudioPlacement.At(default)),
            _system.CreateVoice(CreateAudio(), placement: null!),
            _system.CreateVoice(CreateAudio(), AudioPlacement.Following(null!))
        ];

        // Assert
        Assert.All(outputs, output => Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status));
    }

    #endregion

    #region PauseGroups

    [Fact]
    public void PauseGroups_NoNames_PausesGroupsThatAllowIt()
    {
        // Arrange
        var music = _system.Play(CreateAudio("music", "Music")).Data;
        var effect = _system.Play(CreateAudio()).Data;
        var ambience = _system.Play(CreateAudio("wind", "Ambience")).Data;

        // Act
        _system.PauseGroups();

        // Assert
        Assert.Equal(AudioState.Playing, music.State);
        Assert.Equal(AudioState.Paused, effect.State);
        Assert.Equal(AudioState.Paused, ambience.State);
        Assert.Equal([false, true, true], _engine.Players.Select(player => player.IsPaused));
        Assert.True(_system.Groups["Master"].IsPaused);
        Assert.Equal(0, CountLogs());
    }

    [Fact]
    public void PauseGroups_Master_PausesGroupsThatAllowIt()
    {
        // Arrange

        // Act
        _system.PauseGroups(AudioGroupName.Master);

        // Assert
        Assert.Equal([true, false, true, true], _system.Groups.Select(group => group.IsPaused));
    }

    [Fact]
    public void PauseGroups_OneGroup_PausesOnlyThatGroup()
    {
        // Arrange

        // Act
        _system.PauseGroups("Ambience");

        // Assert
        Assert.Equal([false, false, false, true], _system.Groups.Select(group => group.IsPaused));
    }

    [Fact]
    public void PauseGroups_OneDoesNotAllowPausing_LogsItAndPausesTheOther()
    {
        // Arrange

        // Act
        _system.PauseGroups("Music", "SFX");

        // Assert
        Assert.False(_system.Groups["Music"].IsPaused);
        Assert.True(_system.Groups["SFX"].IsPaused);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void PauseGroups_UnknownGroup_ThrowsKeyNotFoundExceptionAndPausesNone()
    {
        // Arrange

        // Act
        Assert.Throws<KeyNotFoundException>(() => _system.PauseGroups("SFX", "Unknown"));

        // Assert
        Assert.All(_system.Groups, group => Assert.False(group.IsPaused));
    }

    #endregion

    #region ResumeGroups

    [Fact]
    public void ResumeGroups_VoicePausedByGame_StaysPaused()
    {
        // Arrange
        var generator = _system.Play(CreateAudio("generator")).Data;
        var other = _system.Play(CreateAudio()).Data;
        _system.PauseGroups();
        generator.Pause();

        // Act
        _system.ResumeGroups();

        // Assert
        Assert.Equal(AudioState.Paused, generator.State);
        Assert.Equal(AudioState.Playing, other.State);
    }

    [Fact]
    public void ResumeGroups_PausedTwice_ResumesOnce()
    {
        // Arrange
        _system.PauseGroups();
        _system.PauseGroups();

        // Act
        _system.ResumeGroups();

        // Assert
        Assert.All(_system.Groups, group => Assert.False(group.IsPaused));
    }

    [Fact]
    public void ResumeGroups_UnknownGroup_ThrowsKeyNotFoundExceptionAndResumesNone()
    {
        // Arrange
        _system.PauseGroups();

        // Act
        Assert.Throws<KeyNotFoundException>(() => _system.ResumeGroups("SFX", "Unknown"));

        // Assert
        Assert.True(_system.Groups["SFX"].IsPaused);
    }

    #endregion

    #region Update

    [Fact]
    public async Task Update_PlayerFinished_EndsVoice()
    {
        // Arrange
        var voice = _system.Play(CreateAudio()).Data;
        var waiting = voice.WaitForEndAsync(TestContext.Current.CancellationToken);
        _engine.Players[0].IsPlaying = false;

        // Act
        _system.Update(TimeSpan.FromSeconds(0.016));

        // Assert
        Assert.Equal(AudioState.Finished, await waiting);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
    }

    [Fact]
    public void Update_PausedPlayerReportsFinished_KeepsVoice()
    {
        // Arrange
        var voice = _system.Play(CreateAudio()).Data;
        voice.Pause();
        _engine.Players[0].IsPlaying = false;

        // Act
        _system.Update(TimeSpan.FromSeconds(0.016));

        // Assert
        Assert.Equal(AudioState.Paused, voice.State);
    }

    [Fact]
    public void Update_LoopingPlayerFinished_RepeatsWithSameVolumeAndPosition()
    {
        // Arrange
        var target = new FakeAudioTarget();
        var voice = _system.Play(CreateAudio(isLooping: true), AudioPlacement.Following(target)).Data;
        voice.Volume = 0.3f;
        target.Position = new Vector3(7, 0, 0);
        _engine.Players[0].IsPlaying = false;

        // Act
        _system.Update(TimeSpan.FromSeconds(0.016));

        // Assert
        Assert.Equal(AudioState.Playing, voice.State);
        var player = Assert.Single(_engine.Players);
        Assert.Equal(2, player.PlayCount);
        Assert.Equal(0, player.DisposeCount);
        Assert.Equal(0.3f, player.Volume);
        Assert.Equal(new Vector3(7, 0, 0), player.Position!.Value.Value);
    }

    [Fact]
    public void Update_LoopCannotRepeat_InterruptsVoice()
    {
        // Arrange
        var voice = _system.Play(CreateAudio(isLooping: true)).Data;
        _engine.Players[0].IsPlaying = false;
        _engine.PlayError = "device is missing";

        // Act
        _system.Update(TimeSpan.FromSeconds(0.016));

        // Assert
        Assert.Equal(AudioState.Interrupted, voice.State);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public void Update_TargetRemovedAndOthersPlaying_StopsOnlyThatVoice()
    {
        // Arrange
        var target = new FakeAudioTarget();
        var following = _system.Play(CreateAudio(), AudioPlacement.Following(target)).Data;
        var other = _system.Play(CreateAudio()).Data;
        target.Position = null;

        // Act
        _system.Update(TimeSpan.FromSeconds(0.016));
        _system.Update(TimeSpan.FromSeconds(0.016));

        // Assert
        Assert.Equal(AudioState.Stopped, following.State);
        Assert.Equal(AudioState.Playing, other.State);
        Assert.Equal(1, _engine.Players[0].DisposeCount);
    }

    #endregion

    #region Dispose

    [Fact]
    public void Dispose_VoicesPlayingAndWaiting_ReleasesThem()
    {
        // Arrange
        var voices = new[] { _system.Play(CreateAudio()).Data, _system.Play(CreateAudio()).Data, _system.CreateVoice(CreateAudio()).Data };

        // Act
        _system.Dispose();

        // Assert
        Assert.All(voices, voice => Assert.Equal(AudioState.Stopped, voice.State));
        Assert.Equal([1, 1, 1], _engine.Players.Select(player => player.DisposeCount));
    }

    #endregion

    #region Helpers

    private AudioSystem CreateSystem(FakeAudioEngine engine, AudioOptions? options = null)
        => new(engine, Microsoft.Extensions.Options.Options.Create(options ?? new AudioOptions()), _mockLogger.Object);

    private static FakeAudioDefinition CreateAudio(string name = "gunshot", string group = "SFX", int? priority = null, int? maxVoices = null,
        double repeatDelay = 0, bool isLooping = false)
        => new(name, group)
        {
            Priority = priority,
            MaxVoices = maxVoices,
            RepeatDelay = TimeSpan.FromSeconds(repeatDelay),
            IsLooping = isLooping
        };

    private int CountLogs() => _mockLogger.Invocations.Count(invocation => invocation.Method.Name == nameof(ILogger.Log));

    #endregion
}
