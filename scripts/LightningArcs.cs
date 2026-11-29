using System;
using Godot;

namespace PixelDungeon.Client;

public partial class LightningArcs : Node3D
{
    private const float Life = 0.3f;
    private const float Width = 0.06f;
    private const float Raise = 0.6f;

    private readonly int[] _cells;
    private readonly Action _onComplete;
    private readonly StandardMaterial3D _material;
    private readonly MeshInstance3D[] _boxes;
    private float _life = Life;

    public LightningArcs(int[] cells, Action onComplete)
    {
        _cells = cells;
        _onComplete = onComplete;
        _material = TerrainVisuals.Unshaded(CharView.FromArgb(0xFFCCEEFF));
        _material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        _boxes = new MeshInstance3D[Math.Max(0, cells.Length - 1) * 2];
        for (var i = 0; i < _boxes.Length; i++)
        {
            _boxes[i] = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(Width, Width, 1f) },
                MaterialOverride = _material,
            };
            AddChild(_boxes[i]);
        }

        Update();
    }

    public LightningArcs()
    {
        _cells = [];
        _boxes = [];
        _material = TerrainVisuals.Unshaded(CharView.FromArgb(0xFFCCEEFF));
    }

    public override void _Process(double delta)
    {
        _life -= (float)delta;
        if (_life <= 0f)
        {
            var done = _onComplete;
            QueueFree();
            done?.Invoke();
            SetProcess(false);
            return;
        }

        Update();
    }

    private void Update()
    {
        _material.AlbedoColor = new Color(_material.AlbedoColor, Mathf.Clamp(_life / _life, 0f, 1f));
        for (var i = 0; i < _cells.Length; i++)
        {
            var a = LevelRenderer.CellToWorld(_cells[i]) + new Vector3(-0f, Raise, 0f);
            var b = LevelRenderer.CellToWorld(_cells[i + 1]) + new Vector3(-0f, Raise, 0f);
            // Deviation: Lightning.java jitters the midpoint with Random.Float from the game RNG, which would shift every
            // later roll for a cosmetic wobble; the view uses Godot's RNG, up to a quarter cell each frame.
            var mid = (a + b) / 2f + new Vector3(GD.Randf() - 0.5f, 0f, GD.Randf() - 0.5f) * 0.5f;
            Place(_boxes[i * 2], a, mid);
            Place(_boxes[i * 2 + 1], mid, b);
        }
    }

    private static void Place(MeshInstance3D box, Vector3 from, Vector3 to)
    {
        var d = to - from;
        var length = d.Length();
        if (length < 0.001f)
        {
            box.Visible = false;
            return;
        }

        box.Visible = true;
        var z = d / length;
        var x = Mathf.Abs(z.Y) > 0.99f
            ? Vector3.Right
            : Vector3.Up.Cross(z).Normalized();
        var y = z.Cross(x);
        box.Transform = new Transform3D(new Basis(x, y, z * length), (from + to) / 2f);
    }
}