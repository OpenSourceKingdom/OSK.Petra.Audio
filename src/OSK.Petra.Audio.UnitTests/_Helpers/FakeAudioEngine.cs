using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio.UnitTests._Helpers;

public class FakeAudioEngine : IAudioEngine
{
    #region Api

    public List<FakeAudioPlayer> Players { get; } = [];

    public List<IAudioGroup> AppliedGroups { get; } = [];

    /// <summary>
    /// The error for audio that's created or described, or null to accept it.
    /// </summary>
    public string? CreateError { get; set; }

    /// <summary>
    /// The error for players that are started, or null to accept them.
    /// </summary>
    public string? PlayError { get; set; }

    /// <summary>
    /// The error for groups that are applied, or null to accept them.
    /// </summary>
    public string? ApplyError { get; set; }


    #endregion

    #region IAudioEngine


    public IReadOnlyCollection<IAudioGroupDefinition> Groups { get; init; } = [];

    public int? MaxVoices { get; init; }

    public Output<AudioInformation> GetInformation(IAudioDefinition audio)
        => CreateError is null
            ? Out.Success(new AudioInformation(new AudioFileReference($"audio/{audio.Name}.wav")))
            : Out.DataNotFound<AudioInformation>(CreateError);

    public Output<IAudioPlayer> CreatePlayer(IAudioDefinition audio)
        => CreateError is null
            ? Out.Success<IAudioPlayer>(AddPlayer(audio, null))
            : Out.DataNotFound<IAudioPlayer>(CreateError);

    public Output<ISpatialAudioPlayer> CreateSpatialPlayer(IAudioDefinition audio, SpatialPosition position)
        => CreateError is null
            ? Out.Success<ISpatialAudioPlayer>(AddPlayer(audio, position))
            : Out.DataNotFound<ISpatialAudioPlayer>(CreateError);

    public Output ApplyGroup(IAudioGroup group)
    {
        AppliedGroups.Add(group);

        return ApplyError is null ? Out.Success() : Out.DataNotFound(ApplyError);
    }

    #endregion

    #region Helpers

    private FakeAudioPlayer AddPlayer(IAudioDefinition audio, SpatialPosition? position)
    {
        var player = new FakeAudioPlayer(this, audio, position);
        Players.Add(player);

        return player;
    }

    #endregion
}
