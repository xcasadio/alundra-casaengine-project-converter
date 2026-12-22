using System;
using System.Threading;
using Microsoft.Xna.Framework;

internal sealed class CaptureCadenceRegression : Game
{
    private int _updates;
    private int _draws;

    [STAThread]
    public static void Main()
    {
        using var game = new CaptureCadenceRegression { IsFixedTimeStep = true };
        Capture.ConfigureReplayClock(game);
        game.Tick();
        Thread.Sleep(game.TargetElapsedTime * 6);
        game.Tick();
        if (game._draws != 2)
            throw new InvalidOperationException($"Expected two draws, got {game._draws}.");
    }

    protected override void Update(GameTime time) => _updates++;

    protected override void Draw(GameTime time)
    {
        if (_updates != 1)
            throw new InvalidOperationException($"Draw {_draws + 1} received {_updates} updates.");
        _updates = 0;
        _draws++;
    }

    protected override void EndDraw() { }
}
