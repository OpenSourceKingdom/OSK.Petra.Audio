namespace OSK.Petra.Audio.Options;

public class AudioGroupOptions
{
    #region Static

    public static AudioGroupOptions GetDefaultOptions()
        => new AudioGroupOptions()
        {
            IsDefault = true,
            IsMaster = false,
            IsPausable = true,
            DefaultVolume = 1
        };

    #endregion

    #region Variables

    public bool IsMaster { get; init; }

    public bool IsPausable { get; init; }

    public bool IsDefault { get; init; }

    public float DefaultVolume { get; init; }

    public int? MaxConcurrentAudio { get; init; }

    #endregion
}
