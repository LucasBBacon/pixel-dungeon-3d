using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PixelDungeon.Core;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Bags;
using PixelDungeon.Core.Items.Food;
using PixelDungeon.Core.Items.Keys;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Ui;

namespace PixelDungeon.Client;

public partial class DebugConsole : CanvasLayer
{
    private PanelContainer _panel;
    private RichTextLabel _output;
    private LineEdit _input;
    private readonly Dictionary<string, (string help, Action<string[]> Run)> _commands = new();

    public bool IsOpen => _panel.Visible;

    public event Action<bool> OpenChanged;

    // Set by GameScene, rebuilds view after jump
    public Action AfterLevelChange;

    public override void _Ready()
    {
        Layer = 10;

        _panel = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(0f, 220f) };
        _panel.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        AddChild(_panel);

        var box = new VBoxContainer();
        _panel.AddChild(box);

        _output = new RichTextLabel
        {
            ScrollFollowing = true,
            CustomMinimumSize = new Vector2(0f, 180f),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        box.AddChild(_output);

        _input = new LineEdit { PlaceholderText = "help" };
        _input.TextSubmitted += OnSubmitted;
        box.AddChild(_input);

        Register("help", "list commands", _ =>
        {
            foreach (var (name, entry) in _commands)
            {
                Print($"{name}: {entry.help}");
            }
        });

        Register("depth", "depth N: travel to depth N, generating levels on the way", args =>
        {
            if (args.Length != 1 || !int.TryParse(args[0], out var target) || target < 1)
            {
                Print("usage: depth N");
                return;
            }

            if (!RequireHeroReady())
            {
                return;
            }

            Dungeon.Hero.Interrupt();
            var guard = 0;
            try
            {
                while (Dungeon.Depth != target && guard++ < 64)
                {
                    var depth = Dungeon.Depth;
                    var pos = Dungeon.Hero.Pos;
                    Interlevel.Mode = Dungeon.Depth < target
                        ? InterlevelMode.Descend
                        : InterlevelMode.Ascend;
                    try
                    {
                        Interlevel.Run();
                    }
                    catch (Exception e)
                    {
                        // same recovery as GameScene.SwitchLevelAsync: every transition saves the level it leaves first
                        Print("error: " + e.Message);
                        Dungeon.Depth = depth;
                        Dungeon.SwitchLevel(Dungeon.LoadLevel(), pos);
                        Interlevel.Mode = InterlevelMode.None;
                        break;
                    }
                }
            }
            finally
            {
                AfterLevelChange?.Invoke(); // the view re-syncs with whatever the core now holds
            }

            Print($"now at depth {Dungeon.Depth}");
        });

        Register("reveal", "map every discoverable cell", _ =>
        {
            for (var i = 0; i < Level.Length; i++)
            {
                Dungeon.Level.Mapped[i] = Level.Discoverable[i];
            }

            Dungeon.Observe();
            Print("map revealed");
        });

        Register("seed", "seed N: seed the RNG; affects the next generated level", args =>
        {
            if (args.Length != 1 || !int.TryParse(args[0], out var seed))
            {
                Print("usage: seed N");
                return;
            }

            Random.Seed(seed);
            Print($"seeded {seed}");
        });

        Register("where", "hero cell, terrain, feeling, and room type", _ =>
        {
            var pos = Dungeon.Hero.Pos;
            var level = Dungeon.Level;
            var room = level is RegularLevel regular ? (regular.RoomAt(pos)?.Type.ToString() ?? "none") : "n/a";
            Print(
                $"cell {pos} ({pos % Level.Width}, {pos / Level.Width}) {level.TileName(level.Map[pos])}; feeling {level.Feeling}; room {room}");
        });

        // Stands the hero on the exit or entrance and takes it through Hero.Handle, so the real
        // faded level switch runs. Exists so the switch can be exercised without finding the stairs
        Register("stairs", "stairs down|up: stand on the exit or entrance and take it", args =>
        {
            if (args.Length != 1 || (args[0] != "down" && args[0] != "up"))
            {
                Print("usage: stairs down|up");
                return;
            }

            if (!RequireHeroReady())
            {
                return;
            }

            var cell = args[0] == "down" ? Dungeon.Level.Exit : Dungeon.Level.Entrance;
            Dungeon.Hero.Interrupt();
            Dungeon.Hero.Pos = cell;
            Dungeon.Hero.Sprite.Place(cell);
            Dungeon.Observe();
            Dungeon.Hero.Handle(cell);
            Print($"taking the stairs {args[0]}");
        });

        Register("spawn", "spawn <rat|albino|gnoll|crab|swarm> [n]: place mobs next to the hero", args =>
        {
            if (args.Length == 0)
            {
                Print("spawn <rat|albino|gnoll|crab|swarm> [n]");
                return;
            }

            Func<Mob> factory = args[0].ToLowerInvariant() switch
            {
                "rat" => () => new Rat(),
                "albino" => () => new Albino(),
                "gnoll" => () => new Gnoll(),
                "crab" => () => new Crab(),
                "swarm" => () => new Swarm(),
                _ => null,
            };

            if (factory == null)
            {
                Print($"unknown '{args[0]}'");
                return;
            }

            var count = args.Length > 1 && int.TryParse(args[1], out var n) ? n : 1;
            var placed = 0;

            foreach (var offset in Level.Neighbours8)
            {
                if (placed >= count)
                {
                    break;
                }

                var cell = Dungeon.Hero.Pos + offset;
                if (Level.Passable[cell] && Actor.FindChar(cell) == null)
                {
                    var mob = factory();
                    mob.Pos = cell;
                    Core.Scenes.GameScene.Add(mob);
                    placed++;
                }
            }

            Print($"spawned {placed}");
        });

        Register("kill", "destroy every mob in the hero's field of view", _ =>
        {
            // Level.FieldOfView is one shared buffer that every actor's Act() overwrites with its
            // own viewshed; without recomputing it here it could hold whatever mob last moved, not
            // the hero's view. Dungeon.Observe() re-runs Level.UpdateFieldOfView(Hero) so this reads
            // the hero's own field of view, as the help text promises.
            Dungeon.Observe();
            var killed = 0;
            foreach (var mob in Dungeon.Level.Mobs.ToArray())
            {
                if (Level.FieldOfView[mob.Pos])
                {
                    mob.Die(Dungeon.Hero);
                    killed++;
                }
            }

            Print($"killed {killed}");
        });

        Register("give",
            "give <item> [n] [cursed] [+n|-n]: add to the hero's belongings; <item> is gold, dewdrop, dewvial, ironkey, goldenkey, skeletonkey, keyring, seedpouch, wandholster, chargrilledmeat, frozencarpaccio, a seed such as firebloomseed, or any registered item class such as dart, tomahawk, sword, platearmor, food, mysterymeat, potionofhealing or scrollofidentify",
            args =>
            {
                const string usage = "usage: give <item> [n] [cursed] [+n|-n]";
                if (args.Length == 0)
                {
                    Print(usage);
                    return;
                }

                var name = args[0].ToLowerInvariant();
                var n = 1;
                var cursed = false;
                int? level = null;
                foreach (var token in args.Skip(1))
                {
                    if (token.Equals("cursed", StringComparison.OrdinalIgnoreCase))
                    {
                        cursed = true;
                    }
                    else if ((token[0] == '+' || token[0] == '-') && int.TryParse(token, out var signed))
                    {
                        level = signed;
                    }
                    else if (int.TryParse(token, out var count) && count > 0)
                    {
                        n = count;
                    }
                    else
                    {
                        Print(usage);
                        return;
                    }
                }

                if (name == "gold")
                {
                    Dungeon.Gold += n;
                    Print($"gold now {Dungeon.Gold}");
                    return;
                }

                var item = MakeItem(name, n);
                if (item == null)
                {
                    Print($"unknown item '{args[0]}'");
                    return;
                }

                if (level.HasValue)
                {
                    if (level.Value > 0)
                    {
                        item.Upgrade(level.Value);
                    }
                    else
                    {
                        item.Degrade(-level.Value);
                    }
                }

                if (cursed)
                {
                    item.Cursed = true;
                }

                Print(item.Collect() ? $"gave {item}" : "the pack is full");
            });

        Register("heap", "heap <heap|chest|locked|crystal|skeleton|mimic> [item] [n]: put a heap next to the hero",
            args =>
            {
                HeapType? type = args.Length == 0
                    ? null
                    : args[0].ToLowerInvariant() switch
                    {
                        "heap" => HeapType.Heap,
                        "chest" => HeapType.Chest,
                        "locked" => HeapType.LockedChest,
                        "crystal" => HeapType.CrystalChest,
                        "skeleton" => HeapType.Skeleton,
                        "mimic" => HeapType.Mimic,
                        _ => null,
                    };
                if (type == null)
                {
                    Print("usage: heap <heap|chest|locked|crystal|skeleton|mimic> [item] [n]");
                    return;
                }

                var itemName = args.Length > 1
                    ? args[1].ToLowerInvariant()
                    : "gold";
                var n = args.Length > 2 && int.TryParse(args[2], out var parsed)
                    ? parsed
                    : (itemName == "gold" ? 50 : 1);
                var item = MakeItem(itemName, n);
                if (item == null)
                {
                    Print($"unknown item '{args[1]}'");
                    return;
                }

                foreach (var offset in Level.Neighbours8)
                {
                    var cell = Dungeon.Hero.Pos + offset;
                    if (!Level.Passable[cell] ||
                        Dungeon.Level.Map[cell] == Terrain.Alchemy ||
                        Actor.FindChar(cell) != null ||
                        Dungeon.Level.Heaps.ContainsKey(cell))
                        continue;
                    var heap = Dungeon.Level.Drop(item, cell);
                    heap.Type = type.Value;
                    heap.Sprite.Link(); // the view drew it as a plain heap before the type changed
                    heap.Sprite.Drop();
                    Print($"{type.Value} with {item} at {cell}");
                    return;
                }

                Print("no free cell next to the hero");
            });

        Register("buff",
            "buff <burning|frost|vertigo|weakness> [turns]: afflict the hero; burning always lasts its full 8, the others default to 5, 10 and 40",
            args =>
            {
                const string usage = "usage: buff <burning|frost|vertigo|weakness> [turns]";
                if (args.Length is 0 or > 2)
                {
                    Print(usage);
                    return;
                }

                float? turns = null;
                if (args.Length == 2)
                {
                    if (!float.TryParse(args[1], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out var t) ||
                        !float.IsFinite(t) ||
                        t <= 0f)
                    {
                        Print(usage);
                        return;
                    }

                    turns = t;
                }

                var hero = Dungeon.Hero;
                switch (args[0].ToLowerInvariant())
                {
                    case "burning":
                        Buff.Affect<Burning>(hero).Reignite(hero); // sets the full duration, so turns is ignored
                        Print("the hero is burning");
                        break;
                    case "frost":
                        Buff.Prolong<Frost>(hero, turns ?? Frost.Duration(hero));
                        Print("the hero is frozen");
                        break;
                    case "vertigo":
                        Buff.Prolong<Vertigo>(hero, turns ?? Vertigo.DurationConst);
                        Print("the hero is dizzy");
                        break;
                    case "weakness":
                        Buff.Prolong<Weakness>(hero, turns ?? Weakness.Duration(hero));
                        Print("the hero is weakness");
                        break;
                    default:
                        Print(usage);
                        break;
                }
            });

        Register("plant",
            "plant <firebloom|icecap|sorrowmoss|sungrass|earthroot|fadeleaf|dreamweed|rotberry>: plant that seed next to the hero",
            args =>
            {
                if (args.Length != 1)
                {
                    Print("usage: plant <name>");
                    return;
                }

                var type = SeedTypes()
                    .FirstOrDefault(t => t.DeclaringType.Name.Equals(args[0], StringComparison.OrdinalIgnoreCase));
                if (type == null)
                {
                    Print($"unknown plant '{args[0]}'");
                    return;
                }

                foreach (var offset in Level.Neighbours8)
                {
                    var cell = Dungeon.Hero.Pos + offset;
                    if (!Level.Passable[cell] ||
                        Dungeon.Level.Map[cell] == Terrain.Alchemy ||
                        Actor.FindChar(cell) != null ||
                        Dungeon.Level.Heaps.ContainsKey(cell) ||
                        Dungeon.Level.Plants.ContainsKey(cell))
                        continue;
                    Dungeon.Level.PlantSeed((Plant.Seed)Activator.CreateInstance(type), cell);
                    Print($"planted {type.DeclaringType.Name} at {cell}");
                    return;
                }

                Print("no free cell next to the hero");
            });

        Register("pot", "pot: build an alchemy pot next to the hero, with a laboratory floor around it", _ =>
        {
            var level = Dungeon.Level;
            if (level.Blobs.ContainsKey(typeof(Alchemy)))
            {
                Print("this level already has an alchemy pot");
                return;
            }

            var p = -1;
            foreach (var offset in Level.Neighbours8)
            {
                var cell = Dungeon.Hero.Pos + offset;
                var terrain = level.Map[cell];
                if (terrain is not (Terrain.Empty or Terrain.EmptySp) ||
                    Actor.FindChar(cell) != null ||
                    level.Heaps.ContainsKey(cell) ||
                    level.Plants.ContainsKey(cell))
                    continue;
                p = cell;
                break;
            }

            if (p == -1)
            {
                Print("no free floor next to the hero");
                return;
            }

            var oldTerrain = level.Map[p];
            Level.Set(p, Terrain.Alchemy);
            Core.Scenes.GameScene.UpdateMap(p);

            // Deviation from the Java: the laboratory's floor is EMPTY_SP, and Level.Drop's verbatim ALCHEMY redirect
            // loops until it finds an EMPTY_SP neighbor, so a pot on plain floor could hang it
            // Convert the plain neighbors here so the redirect always terminates.
            var converted = new List<int>();
            var hasSpecial = false;
            foreach (var offset in Level.Neighbours8)
            {
                var cell = p + offset;
                if (level.Map[cell] == Terrain.Empty)
                {
                    Level.Set(cell, Terrain.EmptySp);
                    Core.Scenes.GameScene.UpdateMap(cell);
                    converted.Add(cell);
                }

                if (level.Map[cell] == Terrain.EmptySp)
                {
                    hasSpecial = true;
                }
            }

            if (!hasSpecial)
            {
                foreach (var cell in converted)
                {
                    Level.Set(cell, Terrain.Empty);
                    Core.Scenes.GameScene.UpdateMap(cell);
                }

                Level.Set(p, oldTerrain);
                Core.Scenes.GameScene.UpdateMap(p);
                Print("no floor around the pot can become laboratory floor; nothing changed");
                return;
            }

            Core.Scenes.GameScene.Add(Blob.Seed<Alchemy>(p, 1));
            Print($"alchemy pot at {p}");
        });

        Register("lock", "turn the nearest visible door into a locked door", _ =>
        {
            var pos = Dungeon.Hero.Pos;
            var best = -1;
            for (var i = 0; i < Level.Length; i++)
            {
                if (Dungeon.Visible[i] && Dungeon.Level.Map[i] == Terrain.Door &&
                    (best == -1 || Level.Distance(pos, i) < Level.Distance(pos, best)))
                {
                    best = i;
                }
            }

            if (best == -1)
            {
                Print("no visible door");
                return;
            }

            Level.Set(best, Terrain.LockedDoor);
            Core.Scenes.GameScene.UpdateMap(best);
            Print($"locked the door at {best}");
        });

        Register("fill", "fill the dew vial in the backpack", _ =>
        {
            var vial = Dungeon.Hero.Belongings.GetItem<DewVial>();
            if (vial == null)
            {
                Print("no dew vial; try give dewvial");
                return;
            }

            vial.Fill();
            Print("dew vial filled");
        });

        Register("hunger",
            "hunger <level>: set the hero's hunger level; 260 is hungry, 360 starving; with no level, print it", args =>
            {
                var hunger = Dungeon.Hero.GetBuff<Hunger>();
                if (args.Length != 1 || !int.TryParse(args[0], out var level))
                {
                    Print(
                        $"usage: hunger <level>; hunger is {hunger.HungerLevel}, hungry at {Hunger.Hungry}, starving at {Hunger.Starving}");
                    return;
                }

                hunger.Satisfy(hunger.HungerLevel - level);
                Print($"hunger now {hunger.HungerLevel}");
            });

        Register("str", "str <n>: set the hero's strength; with no n, print it", args =>
        {
            if (args.Length != 1 || !int.TryParse(args[0], out var str) && str < 1)
            {
                Print($"usage: str <n?, strength is {Dungeon.Hero.STR}");
                return;
            }

            Dungeon.Hero.STR = str;
            QuickSlot.Refresh();
            Print($"strength now {Dungeon.Hero.STR}");
        });

        Register("class", "class <warrior|mage|rogue|huntress>: set the hero's class; nothing else changes", args =>
        {
            HeroClass? heroClass = args.Length != 1
                ? null
                : args[0].ToLowerInvariant() switch
                {
                    "warrior" => HeroClass.Warrior,
                    "mage" => HeroClass.Mage,
                    "rogue" => HeroClass.Rogue,
                    "huntress" => HeroClass.Huntress,
                    _ => (HeroClass?)null,
                };
            if (heroClass == null)
            {
                Print("usage: class <warrior|mage|rogue|huntress>");
                return;
            }

            Dungeon.Hero.HeroClass = heroClass.Value;
            Print($"class: {heroClass.Value.Title()}");
        });

        Register("know", "know [potions|scrolls]: make every potion and scroll class known, or one table's", args =>
        {
            var table = args.Length == 1 ? args[0].ToLowerInvariant() : null;
            if (args.Length > 1 || (table != null && table != "potions" && table != "scrolls"))
            {
                Print("usage: know [potions|scrolls]");
                return;
            }

            var learnt = new List<string>();
            if (table != "scrolls")
            {
                var unknown = Potion.GetUnknown();
                foreach (var type in unknown)
                {
                    ((Potion)Activator.CreateInstance(type)).SetKnown();
                }

                learnt.Add($"{unknown.Count} potions");
            }

            if (table != "potions")
            {
                var unknown = Scroll.GetUnknown();
                foreach (var type in unknown)
                {
                    ((Scroll)Activator.CreateInstance(type)).SetKnown();
                }

                learnt.Add($"{unknown.Count} scrolls");
            }

            Print("learnt " + string.Join(" and ", learnt));
        });
    }

    public void Register(string name, string help, Action<string[]> run) => _commands[name] = (help, run);

    private bool RequireHeroReady()
    {
        if (Dungeon.Hero.Ready)
        {
            return true;
        }

        Print("the hero is busy; try again when it is ready");
        return false;
    }

    private static Item MakeItem(string name, int n)
    {
        switch (name)
        {
            case "gold":
                return new Gold(n);
            case "dewdrop":
                var dew = new Dewdrop();
                dew.Quantity(n);
                return dew;
            case "dewvial":
                return new DewVial();
            case "ironkey":
                return new IronKey();
            case "goldenkey":
                return new GoldenKey();
            case "skeletonkey":
                return new SkeletonKey();
            case "keyring":
                return new Keyring();
            case "seedpouch":
                return new SeedPouch();
            case "wandholster":
                return new WandHolster();
            case "chargrilledmeat":
                return new ChargrilledMeat();
            case "frozencarpaccio":
                return new FrozenCarpaccio();
            default:
                return MakeRegistered(name, n);
        }
    }

    private static IEnumerable<Type> SeedTypes() => Generator.RegisteredTypes
        .Where(t => t.DeclaringType != null && typeof(Plant.Seed).IsAssignableFrom(t));

    private static Item MakeRegistered(string name, int n)
    {
        var className = name == "tomahawk" ? "tamahawk" : name;
        var type = Generator.RegisteredTypes.FirstOrDefault(t =>
            t.Name.Equals(className, StringComparison.OrdinalIgnoreCase) ||
            (t.DeclaringType != null &&
             (t.DeclaringType.Name + "seed").Equals(className, StringComparison.OrdinalIgnoreCase)));
        if (type == null)
        {
            return null;
        }

        var item = (Item)Activator.CreateInstance(type);
        if (item.Stackable)
        {
            item.Quantity(n);
        }

        return item;
    }

    // runs one command line exactly as if it had been typed, also used for startup commands
    public void Execute(string text)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            return;
        }

        Print(">, text");

        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (_commands.TryGetValue(parts[0], out var command))
        {
            try
            {
                command.Run(parts[1..]);
            }
            catch (Exception e)
            {
                Print("error: " + e.Message);
            }
        }
        else
        {
            Print($"unknown command '{parts[0]}'; try help");
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_console"))
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
        else if (IsOpen && @event.IsActionPressed("ui_cancel"))
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Toggle()
    {
        _panel.Visible = !_panel.Visible;
        if (_panel.Visible)
        {
            _input.Text = "";
            _input.GrabFocus();
        }

        OpenChanged?.Invoke(_panel.Visible);
    }

    private void OnSubmitted(string text)
    {
        _input.Text = "";
        Execute(text);
    }

    // echoed to stdout too, so headless runs can prove what command did
    private void Print(string line)
    {
        _output.AppendText(line + "\n");
        GD.Print("[console] " + line);
    }
}