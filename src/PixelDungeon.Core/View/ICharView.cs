namespace PixelDungeon.Core.View;

public interface ICharView
{
    void Place(int cell);
    void Move(int from, int to); // must call Char.OnMotionComplete() when motion ends
    void InterruptMotion(); // must leave IsMoving false and never call OnMotionComplete
    void Operate(int cell); // must call Char.OnOperateComplete() when done
    void Attack(int cell); // must call Char.OnAttackComplete() when the swing ends
    void Zap(int cell); // turn toward the cell and play zap
    void ShowAlert();
    void HideAlert();
    void TurnTo(int from, int to);
    void Idle();
    void Die();
    void ShowStatus(StatusColor color, string text);
    void Burst(uint color, int n);
    void BloodBurst(int damage);
    void Flash();
    void UpdateArmor(int tier); // HeroSprite.updateArmor(), show armor tier 0 (none) to 5; Armor's equip hooks call it
    void Read(); // HeroSprite.read(), must call Char.OnOperateComplete() when done, as Operate does
    void Add(CharState state); // CharSprite.add(State)
    void Remove(CharState state); // CharSprite.remove(State)
    void FadeIn(); // WandOfBlink.appear: alpha from 0 to 1 over 0.4 s
    void Fall(); // MobSprite.fall(): shrink and fade the cube over FALL_TIME
    void Slide(int form, int to, float duration, Action onComplete); // Swap.Effect: decelerating move over duration; does not touch the motion gate
    bool Sprint(bool on); // HeroSprite.sprint(on): while set, move adds small vertical hop, returns on
    void Jump(int from, int to, Action onComplete); // CharSprite.jump: arc of Distance * 0.1 s ending at to, onComplete once if non-null
    bool Visible { get; set; }
    bool IsMoving { get; }
}