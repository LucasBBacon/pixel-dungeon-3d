namespace PixelDungeon.Core.View;

public sealed class NullCharView : ICharView
{
    public static readonly NullCharView Instance = new();

    public void Place(int cell)
    {
    }

    public void Move(int from, int to)
    {
    }

    public void InterruptMotion()
    {
    }

    public void Operate(int cell)
    {
    }

    public void Attack(int cell)
    {
    }

    public void Zap(int cell)
    {
    }

    public void ShowAlert()
    {
    }

    public void HideAlert()
    {
    }

    public void TurnTo(int from, int to)
    {
    }

    public void Idle()
    {
    }

    public void Die()
    {
    }

    public void ShowStatus(StatusColor color, string text)
    {
    }

    public void Burst(uint color, int n)
    {
    }

    public void BloodBurst(int damage)
    {
    }

    public void Flash()
    {
    }

    public void UpdateArmor(int tier)
    {
    }

    public void Read()
    {
    }

    public void Add(CharState state)
    {
    }

    public void Remove(CharState state)
    {
    }

    public void FadeIn()
    {
    }

    public void Fall()
    {
    }

    public void Slide(int from, int to, float duration, Action onComplete) => onComplete?.Invoke();
    public bool Sprint(bool on) => on;
    public void Jump(int from, int to, Action onComplete) => onComplete?.Invoke();
    public bool Visible { get; set; } = true;
    public bool IsMoving => false;
}