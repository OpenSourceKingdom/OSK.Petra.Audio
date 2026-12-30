using System.Collections.Generic;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Ports;

public interface IAudioService
{
    IAudioSource CreateAudioSource(AudioConfiguration configuration);

    void SetAudioVolume(AudioGroupName groupName, float volume);

    void ToggleMute(AudioGroupName groupName, bool mute);

    void ToggleAudioPause(AudioGroupName groupName, bool pause);

    IEnumerable<IAudioGroup> GetAudioGroups(bool includeMasterAudioGroup);
}
