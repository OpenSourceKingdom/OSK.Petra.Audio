using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Internal;

/// <summary>
/// Describes Master for games that don't describe it themselves.
/// </summary>
internal class MasterAudioGroupDefinition : IAudioGroupDefinition
{
    #region IAudioGroupDefinition

    public AudioGroupName Name => AudioGroupName.Master;

    public string DisplayName => Name;

    public string? Description => null;

    public float DefaultVolume => 1;

    public bool AllowPausing => true;

    public int Priority => 0;

    public int? MaxVoices => null;

    public AudioLimitStrategy LimitStrategy => AudioLimitStrategy.Skip;

    #endregion
}