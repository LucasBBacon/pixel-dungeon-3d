using System;
using System.Collections.Generic;
using Godot;
using PixelDungeon.Core;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Client;

public partial class BlobView : Node3D
{
    private const float Height = 0.8f;

    private const int FullAt = 200;

    private static readonly Dictionary<Type, Color> Tints = new()
    {
        [typeof(ToxicGas)] = CharView.FromArgb(0xFF50FF60),
        [typeof(ParalyticGas)] = CharView.FromArgb(0xFFFFFF66),
        [typeof(Fire)] = CharView.FromArgb(0xFFEE7722),
    };

    private const float FireAlpha = 0.75f;

    private const float BubbleInterval = 0.4f;
    private const float BubbleRise = 0.4f;
    private static readonly Color BubbleColor = CharView.FromArgb(0XFFAADDFF);

    private Blob _blob;
    private Color _tint;
    private MultiMesh _cells;
    private bool _fire;
    private bool _confusion;
    private bool _alchemy;
    private Color[] _hues;
    private double[] _rerollAt;
    private double _time;
    private double _bubbleClock;

    public static BlobView For(Blob blob)
    {
        var view = new BlobView { Name = blob.GetType().Name, _blob = blob };
        view._tint = Tints.TryGetValue(blob.GetType(), out var tint) ? tint : Colors.White;
        if (blob is Regrowth && Dungeon.Level != null)
        {
            // Regrowth pours LeafParticle.LEVEL_SPECIFIC: the level's leaf midpoint, drawn at the gas alpha formula
            view._tint =
                CharView.FromArgb(ColorMath.Midpoint(Dungeon.Level.Color1, Dungeon.Level.Color2) | 0xFF000000u);
        }

        view._fire = blob is Fire;
        view._confusion = blob is ConfusionGas;
        view._alchemy = blob is Alchemy;
        if (view._confusion)
        {
            view._hues = new Color[Level.Length];
            view._rerollAt = new double[Level.Length];
        }

        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
        };
        view._cells = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh { Size = new Vector3(1f, Height, 1f), Material = material },
            InstanceCount = Level.Length,
            VisibleInstanceCount = 0,
        };
        view.AddChild(new MultiMeshInstance3D { Multimesh = view._cells });
        return view;
    }

    private static Color RollHue() => new(GD.Randf(), GD.Randf(), 0.5f + GD.Randf() * 0.5f);

    public override void _Process(double delta)
    {
        if (Dungeon.Level == null) return;

        _time += delta;

        var cur = _blob.Cur;
        var bubble = false;
        if (_alchemy)
        {
            _bubbleClock += delta;
            if (_bubbleClock >= BubbleInterval)
            {
                _bubbleClock -= BubbleInterval;
                bubble = true;
            }
        }

        var shown = 0;
        for (var cell = 0; cell < Level.Length; cell++)
        {
            if (cur[cell] <= 0 || !Dungeon.Visible[cell]) continue;

            if (_alchemy)
            {
                if (bubble)
                {
                    SpawnBubble(cell);
                }

                continue;
            }

            var position = LevelRenderer.CellToWorld(cell);
            position.Y = Height / 2;
            _cells.SetInstanceTransform(shown, new Transform3D(Basis.Identity, position));
            var tint = _tint;
            var alpha = 0.1f + 0.5f * Mathf.Min(cur[cell], FullAt) / FullAt;
            if (_fire)
            {
                alpha = FireAlpha;
            }
            else if (_confusion)
            {
                if (_time >= _rerollAt[cell])
                {
                    _hues[cell] = RollHue();
                    _rerollAt[cell] = _time + 1.0 + GD.Randf() * 2.0;
                }

                tint = _hues[cell];
            }

            _cells.SetInstanceColor(shown, new Color(tint.R, tint.G, tint.B, alpha));
            shown++;
        }

        _cells.VisibleInstanceCount = shown;
    }

    private void SpawnBubble(int cell)
    {
        var material = TerrainVisuals.Unshaded(new Color(BubbleColor.R, BubbleColor.G, BubbleColor.B, 0f));
        material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        var bubble = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = Vector3.One * 0.1f },
            MaterialOverride = material,
            Position = LevelRenderer.CellToWorld(cell) +
                       new Vector3((GD.Randf() - 0.5f) * 0.3f, 0.45f, (GD.Randf() - 0.5f) * 0.3f),
        };
        AddChild(bubble);
        var life = 0.8f + GD.Randf() * 0.7f;
        var tween = bubble.CreateTween().SetParallel();
        tween.TweenProperty(bubble, "position:y", bubble.Position.Y + BubbleRise, life);
        tween.TweenProperty(material, "albedo_color:a", 1f, life * 0.2f);
        tween.Chain().TweenCallback(Callable.From(bubble.QueueFree));
    }
}