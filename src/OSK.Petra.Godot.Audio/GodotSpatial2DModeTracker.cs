using Godot;
using OSK.Extensions.Petra.Godot;
using OSK.Petra.Audio.Models;
using Vector2 = System.Numerics.Vector2;

namespace OSK.Petra.Godot.Audio;

public class GodotSpatial2DModeTracker(Node2D node) : SpatialAudioMode<Vector2>
{
    public Node2D Tracker => node;

    public override Vector2 GetPosition()
    {
        return node.GlobalPosition.ToNumerics2();
    }
}
