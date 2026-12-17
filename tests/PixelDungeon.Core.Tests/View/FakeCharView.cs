using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.View;

public class FakeCharView : ICharView
{
    public bool IsMovingFlag;
    public readonly List<(int From, int To)> Moves = [];
    public readonly List<int> Operations = [];
    public readonly List<(StatusColor Color, string Text)> Statuses = [];
    public readonly List<int> Placed = [];
    public int Interrupts;
    public int Bursts;
    public bool Died;
    public readonly List<int> Attacks = [];
    public readonly List<int> Zaps = [];
    public bool AlertShown;
    public readonly List<int> ArmorTiers = [];
    public int Reads;
    public int FadeIns;
    public int Falls;
    public readonly List<(CharState State, bool Added)> States = [];
    public readonly List<(uint Color, int N)> BurstLog = [];

    public void Place(int cell) => Placed.Add(cell);

    public void Move(int from, int to) => Moves.Add((from, to));


    public void InterruptMotion()
    {
        Interrupts++;
        IsMovingFlag = false;
    }

    public void Operate(int cell) => Operations.Add(cell);

    public void Attack(int cell) => Attacks.Add(cell);

    public void Zap(int cell) => Zaps.Add(cell);

    public void ShowAlert() => AlertShown = true;

    public void HideAlert() => AlertShown = false;

    public void TurnTo(int from, int to)
    {
    }

    public void Idle()
    {
    }

    public void Die() => Died = true;

    public void ShowStatus(StatusColor color, string text) => Statuses.Add((color, text));

    public void Burst(uint color, int n)
    {
        Bursts += n;
        BurstLog.Add((color, n));
    }

    public void BloodBurst(int damage)
    {
    }

    public int Flashes;
    public void Flash() => Flashes++;
    public void UpdateArmor(int tier) => ArmorTiers.Add(tier);
    public void Read() => Reads++;
    public void Add(CharState state) => States.Add((state, true));
    public void Remove(CharState state) => States.Add((state, false));
    public void FadeIn() => FadeIns++;
    public void Fall() => Falls++;
    public bool HoldSlides;
    public readonly List<(int From, int To, float Duration)> Slides = [];
    private readonly Queue<Action> _heldSlides = new();

    public void Slide(int from, int to, float duration, Action onComplete)
    {
        Slides.Add((from, to, duration));
        if (HoldSlides)
        {
            _heldSlides.Enqueue(onComplete);
        }
        else
        {
            onComplete();
        }
    }

    public void CompleteSlides()
    {
        while (_heldSlides.Count > 0)
        {
            _heldSlides.Dequeue()();
        }
    }

    public readonly List<bool> Sprints = new();

    public bool Sprint(bool on)
    {
        Sprints.Add(on);
        return on;
    }

    public readonly List<(int From, int To)> Jumps = new();
    public bool HoldJumps;
    private readonly Queue<Action> _heldJumps = new();

    public void Jump(int from, int to, Action onComplete)
    {
        Jumps.Add((from, to));
        if (HoldJumps)
        {
            _heldJumps.Enqueue(onComplete);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    public void CompleteJumps()
    {
        while (_heldJumps.Count > 0)
        {
            _heldJumps.Dequeue()?.Invoke();
        }
    }

    public bool Visible { get; set; } = true;

    public bool IsMoving => IsMovingFlag;
}