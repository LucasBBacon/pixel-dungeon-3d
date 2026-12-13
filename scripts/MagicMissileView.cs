using System;
using Godot;
using PixelDungeon.Core.View;

namespace PixelDungeon.Client;

public partial class MagicMissileView : Node3D
{
    private const float CellsPerSecond = 12.5f;
    private const float Raise = 0.6f;
    private const float SpeckInterval = 0.03f;
    private const float SpeckLife = 0.25f;

    private Action _onComplete;
    private Color _color;
    private float _size;
    private float _speckClock;
    private bool _flying;

    public static MagicMissileView Launch(Node parent,
        MagicMissileKind kind,
        int from,
        int to,
        Action onComplete)
    {
        var view = new MagicMissileView { Name = "MagicMissile", _onComplete = onComplete };
        view._color = ColorOf(kind);
        view._size = SizeOf(kind);
        var body = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = Vector3.One * view._size },
            MaterialOverride = TerrainVisuals.Unshaded(view._color),
        };
        view.AddChild(body);
        parent.AddChild(view);

        var start = LevelRenderer.CellToWorld(from) + new Vector3(0f, Raise, 0f);
        var end = LevelRenderer.CellToWorld(to) + new Vector3(0f, Raise, 0f);
        view.Position = start;
        var duration = Mathf.Max(start.DistanceTo(end) / CellsPerSecond, 0.01f);
        view._flying = true;

        var flight = view.CreateTween();
        flight.TweenProperty(view, "position", end, duration);
        flight.TweenCallback(Callable.From(view.Land));
        return view;
    }

    private static Color ColorOf(MagicMissileKind kind)
    {
        uint rgb = kind switch
        {
            MagicMissileKind.BlueLight => 0x88CCFF,
            MagicMissileKind.Fire => 0xEE7722,
            MagicMissileKind.Earth => 0x66665D,
            MagicMissileKind.PurpleLight => 0x900055,
            MagicMissileKind.WhiteLight => 0xFFFFFF,
            MagicMissileKind.Wool => 0xEEEEEE,
            MagicMissileKind.Poison => 0x44A17F,
            MagicMissileKind.Foliage => 0x448822,
            MagicMissileKind.Slowness => 0x664422,
            MagicMissileKind.Force => 0xFFFFFF,
            MagicMissileKind.ColdLight => 0x2244FF,
            _ => 0xFFFFFF
        };
        return CharView.FromArgb(0xFF000000 | rgb);
    }

    private static float SizeOf(MagicMissileKind kind)
    {
        var size = kind switch
        {
            MagicMissileKind.Fire => 4,
            MagicMissileKind.Earth => 2,
            MagicMissileKind.PurpleLight => 2,
            MagicMissileKind.WhiteLight => 4,
            MagicMissileKind.Wool => 3,
            MagicMissileKind.Poison => 3,
            MagicMissileKind.Foliage => 4,
            MagicMissileKind.Force => 0,
            MagicMissileKind.ColdLight => 4,
            _ => 1
        };
        return 0.08f + 0.04f * size;
    }

    public override void _Process(double delta)
    {
        if (!_flying)
        {
            return;
        }

        _speckClock += (float)delta;
        while (_speckClock >= SpeckInterval)
        {
            _speckClock -= SpeckInterval;
            SpawnSpeck();
        }
    }

    private void SpawnSpeck()
    {
        var parent = GetParent();
        if (parent == null)
        {
            return;
        }

        var material = TerrainVisuals.Unshaded(_color);
        material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        var speck = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = Vector3.One * (_size * 0.6f) },
            MaterialOverride = material,
            Position = Position + new Vector3(
                (GD.Randf() - 0.5f) * 0.08f,
                (GD.Randf() - 0.5f) * 0.08f,
                (GD.Randf() - 0.5f) * 0.08f),
        };
        parent.AddChild(speck);
        var fade = speck.CreateTween().SetParallel();
        fade.TweenProperty(material, "albedo_color:a", 0f, SpeckLife);
        fade.TweenProperty(speck, "scale", Vector3.One, SpeckLife);
        fade.Chain().TweenCallback(Callable.From(speck.QueueFree));
    }

    private void Land()
    {
        _flying = false;
        Complete();
        QueueFree();
    }

    public override void _ExitTree()
    {
        _flying = false;
        Complete();
    }

    private void Complete()
    {
        var done = _onComplete;
        _onComplete = null;
        done?.Invoke();
    }
}