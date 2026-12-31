using System;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// The name of a group of audio that's controlled together, such as music or voice chat.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Names are case-sensitive.</item>
/// </list>
/// </remarks>
/// <param name="name">The name of the group.</param>
public readonly struct AudioGroupName(string name) : IEquatable<AudioGroupName>
{
    #region Static

    /// <summary>
    /// The group that holds every other group.
    /// </summary>
    public static readonly AudioGroupName Master = "Master";

    #endregion

    #region Variables

    private readonly string? _name = name;

    #endregion

    #region Api

    /// <summary>
    /// The name of the group. It's empty if none was given.
    /// </summary>
    public string Name => _name ?? string.Empty;

    #endregion

    #region Object Overrides

    /// <inheritdoc/>
    public override string ToString() => Name;

    #endregion

    #region IEquatable

    /// <inheritdoc/>
    public bool Equals(AudioGroupName other)
        => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj)
        => obj is AudioGroupName other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
        => StringComparer.Ordinal.GetHashCode(Name);

    #endregion

    #region Operators

    /// <summary>
    /// Whether both names are the same.
    /// </summary>
    public static bool operator ==(AudioGroupName left, AudioGroupName right) => left.Equals(right);

    /// <summary>
    /// Whether the names are different.
    /// </summary>
    public static bool operator !=(AudioGroupName left, AudioGroupName right) => !left.Equals(right);

    /// <summary>
    /// Creates a name from text.
    /// </summary>
    public static implicit operator AudioGroupName(string value)
        => new(value);

    /// <summary>
    /// Gets the name as text.
    /// </summary>
    public static implicit operator string(AudioGroupName value)
        => value.Name;

    #endregion
}
