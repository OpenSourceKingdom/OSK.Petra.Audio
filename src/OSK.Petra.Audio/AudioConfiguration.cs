using System.Threading;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio;

public class AudioConfiguration
{
    public AudioGroupName? GroupName { get; set; }

    public AudioPersistence Persistence { get; set; }

    public bool AutoPlay { get; set; }

    public AudioTarget AudioTarget { get; set; }

    public AudioMode AudioMode { get; set; }

    public CancellationToken CancellationToken { get; set; }
}
