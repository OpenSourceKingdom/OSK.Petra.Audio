using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.UnitTests._Helpers;

public class FakeAudioGroupDefinition(AudioGroupName name) : IAudioGroupDefinition
{
    #region IAudioGroupDefinition

    public AudioGroupName Name => name;

    public string DisplayName { get; init; } = name.Name;

    public string? Description { get; init; }

    public float DefaultVolume { get; init; } = 1;

    public bool AllowPausing { get; init; } = true;

    public int Priority { get; init; }

    public int? MaxVoices { get; set; }

    public AudioLimitStrategy LimitStrategy { get; init; }

    #endregion
}