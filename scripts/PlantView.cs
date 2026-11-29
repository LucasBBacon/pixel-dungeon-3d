using Godot;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.View;

namespace PixelDungeon.Client;

public partial class PlantView : Node3D, IPlantView
{
    private const float GrowTime = 0.2f;

    private static readonly Color StemColor = Hex(0x448822);

    private static readonly Color[] FlowerColors =
    [
        Hex(0xEE7722),
        Hex(0x99DDFF),
        Hex(0x8844FF),
        Hex(0xCC66FF),
        Hex(0xFFFF66),
        Hex(0x777766),
        Hex(0xEEEEFF),
        Hex(0x881122)
    ];

    private Plant _plant;
    private StandardMaterial3D _stem;
    private StandardMaterial3D _flower;
    private Tween _tween;
    private bool _dying;

    private static Color Hex(int rgb) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

    public static PlantView Create()
    {
        var view = new PlantView { Name = "Plant" };
        view._stem = TerrainVisuals.Unshaded(StemColor);
        view._flower = TerrainVisuals.Unshaded(Colors.White);
        view.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.25f, 0.08f) },
            MaterialOverride = view._stem,
            Position = new Vector3(0f, 0.125f, 0f),
        });
        view.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.22f, 0.22f) },
            MaterialOverride = view._flower,
            Position = new Vector3(0f, 0.36f, 0f),
        });
        return view;
    }

    public void Reset(Plant plant)
    {
        _plant = plant;
        Position = LevelRenderer.CellToWorld(plant.Pos);
        _flower.AlbedoColor = FlowerColors[Mathf.Clamp(plant.Image, 0, FlowerColors.Length - 1)];

        _tween?.Kill();
        Scale = Vector3.Zero;
        _tween = CreateTween();
        _tween.TweenProperty(this, "scale", Vector3.One, GrowTime);
    }

    public void Kill()
    {
        if (_dying) return;
        _dying = true;
        FindGameScene()?.ReleasePlantView(_plant, this);
        if (_plant != null && _plant.Sprite == this)
        {
            _plant.Sprite = NullPlantView.Instance;
        }

        _tween?.Kill();
        _stem.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        _flower.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        _tween = CreateTween();
        _tween.TweenMethod(Callable.From<float>(t => SetAlpha(1f - t)), 0f, 1f, GrowTime);
        _tween.TweenCallback(Callable.From(QueueFree));
    }

    public void Discard()
    {
        _dying = true;
        _tween?.Kill();
        QueueFree();
    }

    private void SetAlpha(float a)
    {
        _stem.AlbedoColor = new Color(_stem.AlbedoColor, a);
        _flower.AlbedoColor = new Color(_flower.AlbedoColor, a);
    }

    private GameScene FindGameScene()
    {
        var node = GetParent();
        while (node != null && node is not GameScene)
        {
            node = node.GetParent();
        }

        return node as GameScene;
    }
}