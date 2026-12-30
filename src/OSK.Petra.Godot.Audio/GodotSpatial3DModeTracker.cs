using Godot;
using OSK.Extensions.Petra.Godot;
using OSK.Petra.Audio.Models;
using Vector3 = System.Numerics.Vector3;

namespace OSK.Petra.Godot.Audio;

public class GodotSpatial3DModeTracker(Node3D node) : SpatialAudioMode<Vector3>
{
    public Node3D Tracker => node;

    public override Vector3 GetPosition()
    {
        return node.GlobalPosition.ToNumerics3();
    }
}
