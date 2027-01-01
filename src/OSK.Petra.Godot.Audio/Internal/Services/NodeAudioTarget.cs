using Godot;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio.Internal.Services;

/// <summary>
/// A <see cref="Node2D"/> or <see cref="Node3D"/> that a voice follows until it leaves the scene tree.
/// </summary>
internal class NodeAudioTarget(Node node) : IAudioTarget
{
    #region IAudioTarget

    public SpatialPosition? GetSpatialPosition()
    {
        if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree())
        {
            return null;
        }

        return node switch
        {
            Node3D node3D => node3D.GlobalPosition.ToSpatialPosition(),
            Node2D node2D => node2D.GlobalPosition.ToSpatialPosition(),
            _ => null
        };
    }

    #endregion
}
