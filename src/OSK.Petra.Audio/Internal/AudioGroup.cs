using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using System;
using System.Linq;

namespace OSK.Petra.Audio.Internal;

internal class AudioGroup(IAudioGroupDefinition definition, AudioSystem system) : IAudioGroup
{
    #region Variables

    private float _volume = Math.Clamp(definition.DefaultVolume, 0, 1);
    private bool _isMuted;
    private bool _isPaused;

    #endregion

    #region IAudioHandler

    public float Volume
    {
        get => _volume;
        set
        {
            if (float.IsNaN(value))
            {
                system.FailGroup(Name, "Its volume must be a number.");
                return;
            }

            system.CheckVolume(Name, value);
            _volume = Math.Clamp(value, 0, 1);
            system.ApplyGroup(this);
        }
    }

    public bool IsPlaying => system.GetActiveVoices(this).Any(voice => voice.IsPlaying);

    public Output Play()
    {
        if (IsMaster || definition.AllowPausing)
        {
            Resume();
        }

        // A voice that's active is only resumed by this, which can't fail
        foreach (var voice in system.GetActiveVoices(this))
        {
            voice.Play();
        }

        return Out.Success();
    }

    public void Pause() => system.PauseGroups(Name);

    public void Resume() => system.ResumeGroups(Name);

    public void Reset()
    {
        foreach (var voice in system.GetActiveVoices(this))
        {
            voice.Reset();
        }
    }

    public void Stop()
    {
        foreach (var voice in system.GetActiveVoices(this))
        {
            voice.Stop();
        }
    }

    #endregion

    #region IAudioGroup

    public AudioGroupName Name { get; } = definition.Name;

    public string DisplayName => definition.DisplayName;

    public string? Description => definition.Description;

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            _isMuted = value;
            system.ApplyGroup(this);
        }
    }

    public bool IsPaused => IsMaster ? system.IsEveryGroupPaused() : _isPaused;

    public bool IsMaster => Name == AudioGroupName.Master;

    #endregion

    #region Api

    public IAudioGroupDefinition Definition => definition;

    // Only the audio system uses this, because it also has to pause the voices
    public void ChangePaused(bool isPaused) => _isPaused = isPaused;

    #endregion
}
