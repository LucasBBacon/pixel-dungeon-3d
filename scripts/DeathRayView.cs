using Godot;

namespace PixelDungeon.Client;

public partial class DeathRayView : Node3D
{
    private const float Life = 0.5f;
    private const float Width = 0.08f;
    private const float Raise = 0.6f;

    public static DeathRayView Launch(Node parent, int from, int to)
    {
        var view = new DeathRayView { Name = "DeathRay" };
        var material = TerrainVisuals.Unshaded(CharView.FromArgb(0xFFCC66FF));
        material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;

        var a = LevelRenderer.CellToWorld(from) + new Vector3(0f, Raise, 0f);
        var b = LevelRenderer.CellToWorld(to) + new Vector3(0f, Raise, 0f);
        var length = Mathf.Max(a.DistanceTo(b), 0.01f);
        view.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Width, Width, length) },
            MaterialOverride = material,
        });
        parent.AddChild(view);
        view.Position = (a + b) / 2f;
        if (a.DistanceTo(b) > 0.001f)
        {
            var dir = (b - a).Normalized();
            view.LookAt(view.GlobalPosition + dir, Mathf.Abs(dir.Y) > 0.99f ? Vector3.Right : Vector3.Up);
        }

        var fade = view.CreateTween();
        fade.TweenProperty(material, "albedo_color:a", 0f, Life);
        fade.TweenCallback(Callable.From(view.QueueFree));
        return view;
    }
}