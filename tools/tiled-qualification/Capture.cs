using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CasaEngine.Core.Logging;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Input.Providers;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Rendering;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.UI;
using MGUI.Shared.Input.GamePad;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

public sealed class Capture : CasaEngineGame
{
    private sealed record Segment(int Ticks, string[] Keys);
    private sealed record Replay(int Ticks, Segment[] Input);
    private sealed record Frame(string World, int Tick, int[] Pose, float[] Camera);
    private sealed class ReplayInput : IWindowInputSource
    {
        public KeyboardState Keys { get; set; }
        public WindowInputSnapshot GetSnapshot() => new(Keys, default);
    }
    private sealed class NeutralGamePadProvider : IGamePadStateProvider
    {
        public GamePadState GetState(PlayerIndex playerIndex, GamePadDeadZone gamePadDeadZone) => default;
    }
    private sealed class ReplayUiFactory : IUIViewRuntimeFactory
    {
        public IUIViewRuntime Create(CasaEngineGame game, IRenderSurface surface, EngineRuntimeContext context)
        {
            var root = new UIRoot(game, surface, context);
            ConfigureReplayUi(root.Desktop.InputTracker.GamePad);
            return root;
        }
    }

    private readonly string _output;
    private readonly ReplayInput _input;
    private readonly KeyboardState[] _keys;
    private readonly List<Frame> _trace = new();
    private int _tick;

    private Capture(string project, string output, EngineRuntimeContext context, ReplayInput input, Replay replay)
        : base(project, runtimeContext: context)
    {
        _output = output;
        _input = input;
        _keys = replay.Input.SelectMany(segment => Enumerable.Repeat(
            new KeyboardState(segment.Keys.Select(Enum.Parse<Keys>).ToArray()), segment.Ticks))
            .Concat(Enumerable.Repeat(default(KeyboardState), replay.Ticks)).Take(replay.Ticks).ToArray();
        ContentPath = "Content";
        ConfigureReplayClock(this);
    }

    internal static void ConfigureReplayClock(Game game)
    {
        game.TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60);
        // Backdrop components submit on Update; a catch-up batches their sprites into the same Draw.
        game.MaxElapsedTime = game.TargetElapsedTime;
        game.InactiveSleepTime = TimeSpan.Zero;
    }

    internal static void ConfigureReplayInput(InputComponent component)
    {
        component.SetProviders(new KeyboardStateProvider(), new MouseStateProvider(), new NeutralGamePadProvider());
    }

    internal static void ConfigureReplayUi(GamePadTracker gamePad) => gamePad.Enabled = false;

    protected override void Initialize()
    {
        base.Initialize();
        ConfigureReplayInput(InputComponent);
    }

    [STAThread]
    public static void Main(string[] args)
    {
        Logs.AddLogger(new FileLogger(Path.ChangeExtension(args[1], ".engine.log")));
        var project = Path.GetFullPath(args[0]);
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(project)!, ".qualification-copy")))
            throw new InvalidDataException("Backbuffer capture requires a harness-created project copy.");
        EngineEnvironment.ProjectPath = Path.GetDirectoryName(project);
        var context = GameSettings.CreateRuntimeContext();
        context.UIViewRuntimeFactory = new ReplayUiFactory();
        var input = new ReplayInput();
        context.WindowInputSource = input;
        var replay = JsonSerializer.Deserialize<Replay>(File.ReadAllText(args[2]),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        using var game = new Capture(project, args[1], context, input, replay);
        game.Run();
    }

    protected override void Update(GameTime time)
    {
        if (_tick == _keys.Length)
            return;
        _input.Keys = _keys[_tick];
        base.Update(time);
        _tick++;
        if (GameManager.CurrentWorld is { } world && world.PlayerControllers.FirstOrDefault()?.Pawn?.GameplayProxy is { } hero &&
            world.Entities.Select(entity => entity.GetComponent<Camera2dComponent>()).FirstOrDefault(c => c != null) is { } camera)
        {
            int Pose(string name) => (int)hero.GetType().GetField(name)!.GetValue(hero)!;
            var p = camera.LocalPosition;
            _trace.Add(new Frame(world.Name, _tick, [Pose("PosX"), Pose("PosY"), Pose("PosZ")], [p.X, p.Y, p.Z]));
        }
    }

    protected override void Draw(GameTime time)
    {
        base.Draw(time);
        if (_tick < _keys.Length)
            return;
        if (_trace.Count == 0 || _trace[^1].Tick != _tick)
            throw new InvalidOperationException("No playable world at capture tick.");
        var settings = GraphicsDevice.PresentationParameters;
        int w = settings.BackBufferWidth, h = settings.BackBufferHeight;
        var colors = new Color[w * h];
        GraphicsDevice.GetBackBufferData(colors);
        using (var texture = new Texture2D(GraphicsDevice, w, h, false, SurfaceFormat.Color))
        {
            texture.SetData(colors);
            using var png = File.Create(_output);
            texture.SaveAsPng(png, w, h);
        }
        File.WriteAllText(Path.ChangeExtension(_output, ".json"),
            JsonSerializer.Serialize(new { Width = w, Height = h, Trace = _trace }));
        Exit();
    }
}
