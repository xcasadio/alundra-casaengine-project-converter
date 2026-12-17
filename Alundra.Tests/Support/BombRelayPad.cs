#nullable enable
using System;
using Alundra.Entities;
using Alundra.Hero;
using Xunit;

namespace Alundra.Tests.Support;

internal static class BombRelayPad
{
    private const int BombItem = 0x23;

    internal static (EntityScriptProxy Bomb, int ThrowFrame) ThrowEast(
        ArcRun arc, int x, int y, int z, Action<EntityScriptProxy>? onHeld = null)
    {
        arc.Give(BombItem);
        arc.SetItem(BombItem);
        FaceEast(arc, x, y, z);
        arc.Press(PadState.Circle);
        var bomb = Assert.Single(arc.Entities, e => e.SpriteType == 2);
        Assert.Same(bomb, arc.Hero.CarriedEntity?.GameplayProxy);
        onHeld?.Invoke(bomb);
        arc.RunUntil(() => arc.Hero.TargetAnimationId == 12, "hero is ready to throw the bomb");
        int frame = arc.Frame;
        arc.HoldDirections(PadState.Right);
        arc.Press(PadState.Square);
        arc.ReleaseDirections();
        arc.RunUntil(() => arc.Hero.CarriedEntity == null, "pad releases the bomb");
        Assert.Same(arc.Hero, bomb.ThrownBy);
        return (bomb, frame);
    }

    internal static void FaceEast(ArcRun arc, int x, int y, int z)
    {
        arc.PlaceHero(x, y, z);
        Walk(arc, PadState.Right, 3);
    }

    internal static void Walk(ArcRun arc, uint direction, int ticks)
    {
        arc.HoldDirections(direction);
        for (int tick = 0; tick < ticks; tick++)
        {
            arc.OneFrame();
        }

        arc.ReleaseDirections();
    }
}
