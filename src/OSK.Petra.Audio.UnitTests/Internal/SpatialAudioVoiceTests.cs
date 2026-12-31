using Microsoft.Extensions.Logging.Abstractions;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Internal;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.UnitTests._Helpers;
using System.Numerics;

namespace OSK.Petra.Audio.UnitTests.Internal;

public class SpatialAudioVoiceTests
{
    #region Variables

    private readonly FakeAudioEngine _engine;
    private readonly FakeAudioTarget _target;
    private readonly AudioSystem _system;
    private readonly SpatialAudioVoice _voice;

    #endregion

    #region Constructors

    public SpatialAudioVoiceTests()
    {
        _engine = new FakeAudioEngine { Groups = [new FakeAudioGroupDefinition("SFX")] };
        _target = new FakeAudioTarget();
        _system = new AudioSystem(_engine, Microsoft.Extensions.Options.Options.Create(new AudioOptions()), NullLogger<AudioSystem>.Instance);
        _voice = CreateVoice(new FakeAudioDefinition("engine", "SFX"));
    }

    #endregion

    #region Play

    [Fact]
    public void Play_TargetMovedSinceCreated_StartsAtTarget()
    {
        // Arrange
        _target.Position = new Vector3(4, 0, 0);

        // Act
        _voice.Play();

        // Assert
        Assert.Equal(new Vector3(4, 0, 0), Assert.Single(_engine.Players).Position!.Value.Value);
    }

    [Fact]
    public void Play_TargetRemovedSinceCreated_ReturnsInvalidRequest()
    {
        // Arrange
        _target.Position = null;

        // Act
        var output = _voice.Play();

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
        Assert.Equal(1, Assert.Single(_engine.Players).DisposeCount);
    }

    #endregion

    #region SetSpatialPosition

    [Fact]
    public void SetSpatialPosition_FollowingTarget_MovesAndStopsFollowing()
    {
        // Arrange
        _voice.Play();

        // Act
        var output = _voice.SetSpatialPosition(new SpatialPosition(new Vector3(8, 0, 0)));

        // Assert
        _target.Position = new Vector3(1, 0, 0);
        _voice.FollowTarget();
        Assert.True(output.IsSuccessful);
        Assert.Equal(new Vector3(8, 0, 0), _voice.SpatialPosition.Value);
        Assert.Equal(new Vector3(8, 0, 0), _engine.Players[0].Position!.Value.Value);
    }

    [Fact]
    public void SetSpatialPosition_OtherDimension_ReturnsInvalidRequest()
    {
        // Arrange
        _voice.Play();

        // Act
        var output = _voice.SetSpatialPosition(new SpatialPosition(new Vector2(8, 0)));

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
        Assert.False(_engine.Players[0].Position!.Value.Is2D);
    }

    #endregion

    #region FollowTarget

    [Fact]
    public void FollowTarget_TargetMoved_MovesPlayer()
    {
        // Arrange
        _voice.Play();
        _target.Position = new Vector3(1, 2, 3);

        // Act
        _voice.FollowTarget();

        // Assert
        Assert.Equal(new Vector3(1, 2, 3), _engine.Players[0].Position!.Value.Value);
        Assert.Equal(new Vector3(1, 2, 3), _voice.SpatialPosition.Value);
    }

    [Theory]
    [InlineData(SpatialAudioTargetRemovalBehavior.Stop, false, AudioState.Stopped)]
    [InlineData(SpatialAudioTargetRemovalBehavior.FinishAtLastPosition, false, AudioState.Playing)]
    [InlineData(SpatialAudioTargetRemovalBehavior.FinishAtLastPosition, true, AudioState.Stopped)]
    public void FollowTarget_TargetRemoved_AppliesBehavior(SpatialAudioTargetRemovalBehavior behavior, bool isLooping, AudioState expected)
    {
        // Arrange
        var voice = CreateVoice(new FakeAudioDefinition("engine", "SFX") { WhenTargetRemoved = behavior, IsLooping = isLooping });
        voice.Play();
        _target.Position = new Vector3(5, 0, 0);
        voice.FollowTarget();
        _target.Position = null;

        // Act
        voice.FollowTarget();

        // Assert
        Assert.Equal(expected, voice.State);
        Assert.Equal(new Vector3(5, 0, 0), voice.SpatialPosition.Value);
    }

    [Fact]
    public void FollowTarget_TargetReturnsAfterRemoval_StaysAtLastPosition()
    {
        // Arrange
        var voice = CreateVoice(new FakeAudioDefinition("engine", "SFX") { WhenTargetRemoved = SpatialAudioTargetRemovalBehavior.FinishAtLastPosition });
        voice.Play();
        _target.Position = null;
        voice.FollowTarget();
        _target.Position = new Vector3(9, 9, 9);

        // Act
        voice.FollowTarget();

        // Assert
        Assert.Equal(Vector3.Zero, voice.SpatialPosition.Value);
    }

    #endregion

    #region Helpers

    private SpatialAudioVoice CreateVoice(IAudioDefinition audio)
        => (SpatialAudioVoice)_system.CreateVoice(audio, AudioPlacement.Following(_target)).Data;

    #endregion
}
