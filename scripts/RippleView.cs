using Godot;

namespace PixelDungeon.Client;

public partial class RippleView : Node3D
{
    private const float Life = 0.5f;
    private const float FromScale = 0.2f;
    private const float WaterY = 0.06f;

    public static RippleView Launch(Node parent, int cell)
    {
        var view = new RippleView { Name = "Ripple" };
        var material = TerrainVisuals.Unshaded(CharView.FromArgb(0xFFAADDFF));
        material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        view.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1f, 0.02f, 1f) },
            MaterialOverride = material,
        });
        parent.AddChild(view);
        view.Position = LevelRenderer.CellToWorld(cell) + new Vector3(0f, WaterY, 0f);
        view.Scale = new Vector3(FromScale, 1f, FromScale);

        var grow = view.CreateTween().SetParallel();
        grow.TweenProperty(view, "scale", Vector3.One, Life);
        grow.TweenProperty(material, "albedo_color:a", 0f, Life);
        grow.Chain().TweenCallback(Callable.From(view.QueueFree));
        return view;
    }
}