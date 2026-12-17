using PixelDungeon.Core.Actors.Hero;

namespace PixelDungeon.Core.Scenes;

// TODO: scene, Load and Erase buttons, intro, lastClass preference
public class StartScene
{
    // deviation: java's default comes from lastClass preference (warrior), we're doing Rogue
    public static HeroClass CurClass = HeroClass.Rogue;
}