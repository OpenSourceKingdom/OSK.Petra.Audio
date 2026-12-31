using System;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// The name that identifies an audio, such as "weapons.gunshot".
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Names are case-sensitive.</item>
/// </list>
/// </remarks>
/// <param name="name">The text of the name.</param>
public readonly struct AudioName(string name) : IEquatable<AudioName>
{
    #region Variables

    private readonly string? _name = name;

    #endregion

    #region Api

    /// <summary>
    /// The text of the name. It's empty if none was given.
    /// </summary>
    public string Name => _name ?? string.Empty;

    #endregion

    #region Object Overrides

    /// <inheritdoc/>
    public override string ToString() => Name;

    #endregion

    #region IEquatable

    /// <inheritdoc/>
    public bool Equals(AudioName other)
        => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj)
        => obj is AudioName other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
        => StringComparer.Ordinal.GetHashCode(Name);

    #endregion

    #region Operators

    /// <summary>
    /// Whether both names are the same.
    /// </summary>
    public static bool operator ==(AudioName left, AudioName right) => left.Equals(right);

    /// <summary>
    /// Whether the names are different.
    /// </summary>
    public static bool operator !=(AudioName left, AudioName right) => !left.Equals(right);

    /// <summary>
    /// Creates a name from text.
    /// </summary>
    public static implicit operator AudioName(string value)
        => new(value);

    /// <summary>
    /// Gets the name as text.
    /// </summary>
    public static implicit operator string(AudioName value)
        => value.Name;

    #endregion
}
