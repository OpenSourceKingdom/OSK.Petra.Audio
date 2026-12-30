using System;

namespace OSK.Petra.Audio.Models;

public class AudioDetails(AudioGroupName groupName, AudioPersistence playBehavior, AudioMode audioMode)
{
    #region Variables

    public AudioGroupName GroupName => groupName;

    public AudioPersistence PlayBehavior => playBehavior;

    public AudioMode AudioMode => audioMode;

    public DateTime CreatedTime { get; } = DateTime.Now;

    #endregion
}
