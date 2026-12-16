#nullable enable
using System;
using System.Reflection;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Configuration.Project;
using CasaEngine.Framework.Rendering;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework.Graphics;
using Xunit;
using World = CasaEngine.Framework.Scene.World.World;
using Alundra.Session;
using Alundra.Entities;
using Alundra.Cameras;
using Alundra.Rendering.Backdrops;
using Alundra.Audio;
using Alundra.Transitions;
using Alundra.Maps;

namespace Alundra.Tests.Transitions;

/// <summary>
/// The camera-wiring assertion docs/plan-e10-fondu.md, slice E10.b makes mandatory (blocage de
/// relecture): E10.a's own <see cref="CasaEngine.Framework.Application.Components.ScreenEffectComponent"/>
/// reads the camera off <c>ViewManager.ActiveView.Camera</c>, but nothing under <c>Alundra/</c>
/// references <c>ActiveView</c> anywhere - <see cref="BackdropStage"/> instead reuses whatever
/// <see cref="CameraDirector"/> resolved (the FIRST <see cref="Camera2dComponent"/> found in
/// <c>World.Entities</c>, by component - see that class's own doc). This test proves, on the REAL
/// installation path (<see cref="DefaultRuntimeViewBootstrapper"/>, the same bootstrapper
/// <see cref="CasaEngineGame"/> always uses - nothing under <c>Alundra/</c> overrides
/// <c>RuntimeViewBootstrapper</c>), that both resolve the SAME <see cref="Camera2dComponent"/> instance:
/// The bootstrapper picks its camera the exact same way
/// (<c>world.Entities.Select(e =&gt; e.GetComponent&lt;CameraComponent&gt;()).FirstOrDefault(...)</c>) as
/// <see cref="CameraDirector.ResolveDebugCameraOnce"/> does for <see cref="Camera2dComponent"/> (a
/// subclass of <see cref="CameraComponent"/>) - same world, same entity order, same "first match" rule.
///
/// Outcome: <c>ActiveView</c> IS present and IS the resolved camera in the Alundra runtime (not absent,
/// not a different camera) - so no STOP is warranted here; the assertion is a passing test, not a
/// silent workaround.
/// </summary>
public class ScreenFadeCameraWiringTests : IDisposable
{
    public ScreenFadeCameraWiringTests()
    {
        // D-T-14 (docs/plan-transitions-carte.md, slice T1): this class constructs an WorldProxy,
        // so it shares the three session carriers T1 introduces - reset them here (constructor, the
        // isolation-carrying element) so no earlier test's state leaks in.
        GameState.Instance.ResetForTests();
        SpriteRecordCatalog.ResetForTests();
        SfxBank.ResetForTests();
        WarpDirector.Instance.ResetForTests(); // T4 (D-T-14): warp director joins the session carriers this class resets.
    }

    public void Dispose()
    {
        // D-T-14: hygiene, not covered by the acceptance (the constructor above is what carries
        // isolation) - kept for symmetry with the existing session-singleton test classes.
        GameState.Instance.ResetForTests();
        SpriteRecordCatalog.ResetForTests();
        SfxBank.ResetForTests();
        WarpDirector.Instance.ResetForTests(); // T4 (D-T-14): warp director joins the session carriers this class resets.
    }

    [Fact]
    public void ActiveViewCamera_IsTheSameInstance_AsTheCameraAlundraBackdropStageAlreadyResolves()
    {
        var world = new World { Name = "TestWorld" }; // no map id - BackdropLoader degrades to null, safe.

        var viewManager = new ViewManager();
        var camera = new Camera2dComponent();
        var cameraEntity = new Entity { Name = "camera", RootComponent = camera };
        world.Entities.Add(cameraEntity);

        // The launcher's public entry point forwards to this overload after reading the live graphics device.
        var bootstrap = typeof(DefaultRuntimeViewBootstrapper).GetMethod(
            nameof(DefaultRuntimeViewBootstrapper.BootstrapViews), BindingFlags.Instance | BindingFlags.NonPublic,
            [typeof(World), typeof(ViewManager), typeof(int), typeof(int), typeof(VirtualResolutionSettings), typeof(GraphicsDevice)]);
        Assert.NotNull(bootstrap);
        bootstrap.Invoke(DefaultRuntimeViewBootstrapper.Instance,
            [world, viewManager, 1280, 960, new VirtualResolutionSettings { Width = 320, Height = 240 }, null]);

        Assert.NotNull(viewManager.ActiveView);
        Assert.Same(camera, viewManager.ActiveView!.Camera);
        Assert.Equal(320f, camera.Viewport.Width / camera.Zoom);
        Assert.Equal(240f, camera.Viewport.Height / camera.Zoom);

        // The real install path: InitializeWithWorld arms the camera resolve lazily, consumed by the
        // first Update (ResolveDebugCameraOnce, called from CameraDirector).
        var proxy = new WorldProxy();
        proxy.InitializeWithWorld(world); // no "tileMap" entity -> early return, harmless for this proof.
        proxy.Update(0.02f);

        Assert.Same(camera, proxy._cameraDirector.ResolvedCamera);

        // The point of the whole test: BOTH seams resolved the exact SAME Camera2dComponent instance.
        Assert.Same(viewManager.ActiveView.Camera, proxy._cameraDirector.ResolvedCamera);
    }
}
