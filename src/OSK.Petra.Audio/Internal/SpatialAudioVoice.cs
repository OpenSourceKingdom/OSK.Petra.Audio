using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using System.Threading;

namespace OSK.Petra.Audio.Internal;

internal class SpatialAudioVoice(IAudioDefinition audio, AudioGroup group, AudioSystem system, bool releaseWhenEnded,
    CancellationToken cancellationToken, SpatialPosition position, IAudioTarget? target)
    : AudioVoice(audio, group, system, releaseWhenEnded, cancellationToken), ISpatialAudioVoice
{
    #region Variables

    private SpatialPosition _position = position;
    private IAudioTarget? _target = target;

    // The target is kept when it's removed, so that playing the voice again can tell that it's gone
    private bool _isTargetRemoved;

    #endregion

    #region ISpatialAudioVoice

    public SpatialPosition SpatialPosition => _position;

    public Output SetSpatialPosition(SpatialPosition position)
    {
        // Engines use different players for 2D and 3D
        if (position.Is2D != _position.Is2D)
        {
            return Owner.FailAudio(Name, Out.InvalidRequest("It can't move between 2D and 3D."));
        }

        _target = null;
        Move(position);

        return Out.Success();
    }

    #endregion

    #region AudioVoice Overrides

    public override Output UpdateSpatialPosition()
    {
        if (_target is null)
        {
            return Out.Success();
        }
        if (_target.GetSpatialPosition() is not { } position)
        {
            return Out.InvalidRequest("The target it should follow has already been removed.");
        }

        Move(position);
        _isTargetRemoved = false;

        return Out.Success();
    }

    protected override Output<IAudioPlayer> CreatePlayer(IAudioEngine engine)
    {
        var output = engine.CreateSpatialPlayer(Audio, _position);

        return output.IsSuccessful
            ? Out.Success<IAudioPlayer>(output.Data)
            : output.As<IAudioPlayer>();
    }

    #endregion

    #region Api

    /// <summary>
    /// Moves the voice to its target, or handles that the target was removed.
    /// </summary>
    public void FollowTarget()
    {
        if (_target is null || _isTargetRemoved)
        {
            return;
        }

        if (_target.GetSpatialPosition() is { } position)
        {
            Move(position);
            return;
        }

        _isTargetRemoved = true;
        if (Audio.IsLooping || Audio.WhenTargetRemoved is SpatialAudioTargetRemovalBehavior.Stop)
        {
            End(AudioState.Stopped);
        }
    }

    #endregion

    #region Helpers

    private void Move(SpatialPosition position)
    {
        _position = position;
        (Player as ISpatialAudioPlayer)?.SetSpatialPosition(position);
    }

    #endregion
}
