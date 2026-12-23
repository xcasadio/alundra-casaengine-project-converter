using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using CasaEngine.Engine.Input;
using CasaEngine.Engine.Input.Providers;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Rendering;
using MGUI.Shared.Input;
using MGUI.Shared.Input.GamePad;
using MGUI.Shared.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

internal sealed class CaptureInputRegression : Game
{
    private sealed class ReplayInput : IWindowInputSource
    {
        public KeyboardState Keys { get; set; }
        public WindowInputSnapshot GetSnapshot() => new(Keys, default);
    }

    private sealed class FakePad : IGamePadStateProvider
    {
        public int Calls { get; private set; }
        public GamePadState GetState(PlayerIndex index, GamePadDeadZone deadZone)
        {
            Calls++;
            return new GamePadState(new Vector2(0, 1), Vector2.Zero, 0, 0, Buttons.DPadDown);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static InputMapping Digital(string name, Keys key, Buttons button) => new()
    {
        Name = name,
        ButtonBehavior = ButtonBehaviors.DigitalInput,
        GamePadNumber = PlayerIndex.One,
        KeyButton = new KeyButton(key),
        AlternativeKeyButton = new KeyButton(button),
    };

    private static void Tick(InputComponent component) =>
        component.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60)));

    public static void Main()
    {
        var ui = new InputTracker();
        var uiPad = new GamePadState(new Vector2(0, 1), Vector2.Zero, 0, 0, Buttons.DPadDown);
        typeof(GamePadTracker).GetProperty("StateOverride", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(ui.GamePad, uiPad);
        var uiTime = new UpdateBaseArgs(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1.0 / 60),
            default, new KeyboardState(Keys.Down));
        ui.Update(uiTime);
        Check(ui.GamePad.IsConnected && ui.GamePad.IsPressed(GamePadButton.DPadDown) && ui.GamePad.HasActivity(),
            "Expected the UI tracker to consume the simulated physical pad before isolation.");
        Capture.ConfigureReplayUi(ui.GamePad);
        ui.Update(uiTime);
        Check(!ui.GamePad.Enabled && !ui.GamePad.IsConnected &&
              !ui.GamePad.IsPressed(GamePadButton.DPadDown) &&
              ui.Keyboard.CurrentState.IsKeyDown(Keys.Down),
            "UI tracker still exposes pad input or lost routed keyboard input.");

        // Avoid Game's platform/window constructor while exercising the real InputComponent.
        var game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(CaptureInputRegression));
        typeof(Game).GetField("_components", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(game, new GameComponentCollection());
        var component = new InputComponent(game);
        var input = new ReplayInput();
        component.InputRouter = new InputRouter(new ViewManager());
        component.SetFallbackInputSource(input);
        component.InputMappingManager.AddInputMapping(Digital("MoveDown", Keys.Down, Buttons.DPadDown));
        component.InputMappingManager.AddInputMapping(Digital("MoveLeft", Keys.Left, Buttons.DPadLeft));
        component.InputMappingManager.AddInputMapping(new InputMapping
        {
            Name = "MoveUpStick",
            GamePadNumber = PlayerIndex.One,
            ButtonBehavior = ButtonBehaviors.AnalogInput,
            AnalogAxis = AnalogAxis.LeftStickY,
            DeadZone = 0.5f,
        });

        var physical = new FakePad();
        component.SetProviders(new KeyboardStateProvider(), new MouseStateProvider(), physical);
        Tick(component);
        Check(physical.Calls == 4 && component.GamePadManager.IsGamePadConnected(PlayerIndex.One),
            "Expected the engine to poll all four physical pad slots.");
        Check(component.InputMappingManager.GetButtonState("MoveDown").IsKeyPressed,
            "Injected neutral keyboard did not isolate the D-pad before the fix.");
        Check(component.InputMappingManager.GetButtonState("MoveUpStick").Value == 1,
            "Injected neutral keyboard did not isolate the left stick before the fix.");

        Capture.ConfigureReplayInput(component);
        Tick(component);
        Check(physical.Calls == 4, "Replay still polls the physical pad provider.");
        foreach (var index in new[] { PlayerIndex.One, PlayerIndex.Two, PlayerIndex.Three, PlayerIndex.Four })
        {
            var state = component.GamePadManager.GamePadState(index);
            Check(!state.IsConnected && !state.IsButtonDown(Buttons.DPadDown) &&
                  state.ThumbSticks.Left == Vector2.Zero && state.ThumbSticks.Right == Vector2.Zero &&
                  state.Triggers.Left == 0 && state.Triggers.Right == 0, $"Pad {index} is not neutral.");
        }
        Check(!component.InputMappingManager.GetButtonState("MoveDown").IsKeyPressed &&
              component.InputMappingManager.GetButtonState("MoveUpStick").Value == 0,
            "Pad input reached the mappings after replay isolation.");

        input.Keys = new KeyboardState(Keys.Down, Keys.Left);
        Check(!component.Keyboard.IsKeyDown(Keys.Down), "Keyboard advanced before component update.");
        Tick(component);
        Check(component.Keyboard.IsKeyDown(Keys.Down) && component.Keyboard.IsKeyDown(Keys.Left) &&
              component.InputMappingManager.GetButtonState("MoveDown").IsKeyJustPressed &&
              component.InputMappingManager.GetButtonState("MoveLeft").IsKeyJustPressed,
            "Scripted diagonal keys did not reach the existing router.");
        Tick(component);
        Check(component.InputMappingManager.GetButtonState("MoveDown").IsKeyPressed &&
              !component.InputMappingManager.GetButtonState("MoveDown").IsKeyJustPressed,
            "Held replay key edge changed.");
        input.Keys = default;
        Tick(component);
        Check(!component.InputMappingManager.GetButtonState("MoveDown").IsKeyPressed &&
              !component.InputMappingManager.GetButtonState("MoveLeft").IsKeyPressed,
            "Released replay keys remain pressed.");
        Console.WriteLine("PASS: gameplay and UI pads leak before isolation; pads neutral after; routed keys and timing preserved");
    }
}
