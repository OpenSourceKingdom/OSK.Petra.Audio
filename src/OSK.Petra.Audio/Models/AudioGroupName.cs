using System;

namespace OSK.Petra.Audio.Models;

public readonly struct AudioGroupName(string name) : IEquatable<AudioGroupName>
{
    #region Varables

    public string Name => name;

    #endregion

    public override string ToString() => name;

    #region IEquatable

    public bool Equals(AudioGroupName other)
    {
        return string.Equals(name, other.Name, StringComparison.Ordinal);
    }

    public override bool Equals(object obj)
    {
        return obj is AudioGroupName other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Name != null ? Name.GetHashCode() : 0;
    }

    #endregion

    #region Operators

    public static implicit operator string(AudioGroupName groupName) => groupName.Name;
    public static implicit operator AudioGroupName(string groupName) => new(groupName);

    public static bool operator ==(AudioGroupName left, AudioGroupName right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(AudioGroupName left, AudioGroupName right)
    {
        return !left.Equals(right);
    }

    #endregion
}