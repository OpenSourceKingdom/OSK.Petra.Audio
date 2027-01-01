using OSK.Petra.Audio.Models;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Audio.Internal;

internal class AudioGroupCollection(IReadOnlyList<AudioGroup> groups) : IAudioGroupCollection
{
    #region IAudioGroupCollection

    IAudioGroup IAudioGroupCollection.this[AudioGroupName name] => this[name];

    public int Count => groups.Count;

    public IEnumerator<IAudioGroup> GetEnumerator() => groups.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    #endregion

    #region Api

    public AudioGroup this[AudioGroupName name]
        => Find(name) ?? throw new KeyNotFoundException(
            $"There's no audio group named \"{name}\". The groups are: {string.Join(", ", groups.Select(group => group.Name))}.");

    public AudioGroup? Find(AudioGroupName name) => groups.FirstOrDefault(group => group.Name == name);

    #endregion
}