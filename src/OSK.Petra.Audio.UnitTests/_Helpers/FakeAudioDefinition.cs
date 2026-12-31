using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.UnitTests._Helpers;

public class FakeAudioDefinition(AudioName name, AudioGroupName group) : IAudioDefinition
{
    #region IAudioDefinition

    public AudioName Name { get; set; } = name;

    public AudioGroupName Group => group;

    public bool IsLooping { get; init; }

    public int? Priority { get; init; }

    public int? MaxVoices { get; init; }

    public TimeSpan RepeatDelay { get; init; }

    public SpatialAudioTargetRemovalBehavior WhenTargetRemoved { get; init; }

    #endregion
}