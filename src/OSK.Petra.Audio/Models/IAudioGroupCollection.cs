using System.Collections.Generic;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// The groups of the game. Master is always the first.
/// </summary>
public interface IAudioGroupCollection : IReadOnlyCollection<IAudioGroup>
{
    /// <summary>
    /// Gets a group, to control all of its audio.
    /// </summary>
    /// <param name="name">The name of the group.</param>
    /// <exception cref="KeyNotFoundException">Thrown if there's no group with this name.</exception>
    IAudioGroup this[AudioGroupName name] { get; }
}