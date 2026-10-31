#nullable enable
using System;
using Microsoft.Xna.Framework;
using Alundra.Ai.Objects;
using Alundra.Maps;
using Alundra.Maps.Loop;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using Alundra.Events;
using Alundra.Hero;

namespace Alundra.Physics;

/// <summary>
/// Shared fixed-step (50 Hz, matching the original PSX build's own physics tick rate) kinematic mover -
/// extracted from <see cref="PlayerManager"/>'s own E2 hero tick (<c>RunOneTick</c>/<c>IncrementForce</c>,
/// PhysicsEngine.cs:1445-1446/1490-1491/1551-1598) so E4.b's scripted-NPC mover
/// (<see cref="EntityScriptProxy.Update"/>'s own <c>!IsPlayer</c> branch) can reuse the exact same
/// generic pieces - <see cref="IncrementForce"/> and <see cref="AnimationTables"/>' own offset tables -
/// without duplicating them, and WITHOUT changing the hero's own behaviour: <see cref="PlayerManager.Tick"/>
/// now simply calls <see cref="TickPlayer"/>, running the same body <c>RunOneTick</c> used to run inline,
/// once per logic tick.
///
/// ONE-CLOCK fix (user-reported stall, sailor entity 12 of map 389 stuck on opcode 0x1F at pc 1470 -
/// see the commit message for the full diagnosis): this class used to own its OWN per-entity 50 Hz
/// accumulator (<c>PhysicsTickAccumulator</c>, fed a raw <c>elapsedTime</c> every RENDERED frame),
/// completely independent of <see cref="LogicClock"/>, the SAME clock that already gates the
/// script (pick/run) pass. The two accumulators phase-drifted against each other (they only agree on the
/// long-run RATE, not on which rendered frame carries a tick) - <see cref="EntityScriptProxy.ForceAdjusted"/>
/// was cleared on a render frame that carried no motion sub-step and set only on a frame that did, so a
/// 0x1F (Walk with collision)'s own script-side read of <c>ForceAdjusted</c> usually saw a stale 0 and
/// never took its "movement was curtailed" exit - the entity walked into geometry and stalled forever.
/// <see cref="TickPlayer"/>/<see cref="TickScriptedNpc"/> no longer accumulate time themselves: the
/// caller (<see cref="EntityScriptProxy.Update"/>) passes the SAME <c>ticksThisFrame</c> count
/// <see cref="IScriptHost.LogicTicksThisFrame"/> already handed the script pass this frame, so one
/// logic tick is always exactly one script pass followed by one motion sub-step (and, for an NPC, one
/// <see cref="EntityScriptProxy.EvaluateEntitySupport"/> vertical step) - never more, never fewer,
/// never on a different frame.
///
/// The ONE deliberate difference between the two callers is which field feeds the per-tick
/// <c>AnimSetsByAnim</c> lookup - <see cref="TickPlayer"/> keeps E2's own <c>TargetAnimationId</c> (out of
/// this chantier's scope to change, and still the closest available equivalent for a hero with no
/// <c>AnimationSet</c>-reassignment-site port of its own); <see cref="TickScriptedNpc"/> uses
/// <c>CurrentAnimationId</c> instead, matching the original's own <c>entity.AnimationSet</c> read (see
/// <see cref="EntityScriptProxy.Update"/>'s own E4.b doc for the full pre-read finding and the
/// documented one-frame-latency deviation this implies). <see cref="RunOneKinematicTick"/> below takes the
/// animation id as a parameter precisely so this one distinction stays a one-line difference at each call
/// site rather than two near-duplicate tick bodies.
///
/// No delegate/closure of any kind is used anywhere here (both callers inline their own tiny loop/call
/// instead of sharing one through an <c>Action</c>) - both run every frame for potentially many entities,
/// and a captured lambda would allocate per call, violating this codebase's no-per-frame-allocation rule
/// (see e.g. <see cref="EventProgramRunner"/>'s own <c>_fetchScratch</c> doc for the same
/// constraint applied elsewhere).
/// </summary>
internal static class ScriptedMotion
{
    /// <summary>Original engine tick rate the PSX build ran physics at (50 Hz).</summary>
    internal const float FixedTickSeconds = 1f / 50f;

    /// <summary>Caps the catch-up run at this many 50 Hz steps per engine frame - see
    /// <see cref="PlayerManager"/>'s own (former) doc on this same constant for the full rationale
    /// (documented fixed-step deviation, docs/plan-conversion-totale.md §4 E2).</summary>
    internal const int MaxTicksPerFrame = 4;

    // EntityRecordMapper's own tile constants (StaticVariables.MapTileWidth/Height) - see
    // PlayerManager's own (former) duplicate of these for the same reasoning.
    private const int TileWidth = 24;
    private const int TileHeight = 16;

    /// <summary>Fixed positive value <see cref="TickPlayer"/> latches through
    /// <see cref="CasaEngine.Framework.Scene.Entities.Components.CharacterControllerComponent.SetExternalVerticalDisplacement"/>
    /// for EVERY tick the hero spends Climbing/ClimbStill, regardless of the real signed
    /// <see cref="EntityScriptProxy.ForceZ"/> for that tick (verifier F1/F2 fix) - see that call
    /// site's own doc for the full rationale (the engine's own `UpdateGround` only reads this latch's SIGN,
    /// never its magnitude). Not a physical distance; any positive value would do.</summary>
    internal const float ClimbingExternalDisplacementSentinel = 1f;

    /// <summary>Fixed positive value the hero's air state (E19.d2c1 R6) latches through
    /// <see cref="CasaEngine.Framework.Scene.Entities.Components.CharacterControllerComponent.SetExternalVerticalDisplacement"/> at every tick, for the same reason as
    /// <see cref="ClimbingExternalDisplacementSentinel"/>: the engine only reads the SIGN of the latch (a positive one means airborne, no ground snap).</summary>
    internal const float AirborneExternalDisplacementSentinel = 1f;

    /// <summary>Runs <paramref name="ticks"/> whole 50 Hz kinematic ticks for the hero pawn - the tick
    /// COUNT is owned entirely by the caller now (this class' own doc, ONE-CLOCK fix): it is always the
    /// same <c>ticksThisFrame</c> the shared <see cref="LogicClock"/> already handed the script
    /// pass this same frame, never a separately-accumulated value. Called from
    /// <see cref="PlayerManager.Tick"/>.</summary>
    internal static void TickPlayer(EntityScriptProxy player, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            RunOneMotionTick(player, player.TargetAnimationId);

            // E4 (docs/plan-echelles-chiffrage.md É4): the hero's vertical is normally the ENGINE's own
            // continuous Settings.Gravity/MaxFallSpeed integrator (WorldProxy.AdoptPlayerPawn,
            // E3.d) - deliberately UNCHANGED by this method (see this class' own doc, "no jump/gravity
            // system"). Climbing is the ONE documented exception: while PlayerManager.MovePlayer
            // set TargetAnimationId to Climbing/ClimbStill THIS frame (it also suspended
            // Controller.Settings.Gravity/MaxFallSpeed to 0 for the same duration, see
            // PlayerManager's own SuspendGravityForClimb), the ladder's own vertical step is pushed
            // through the controller HERE, once per LOGIC TICK (not once per rendered frame like
            // MovePlayer itself runs) - the exact reason player.ForceZ is a per-tick +-0x10000 (+-1px)
            // quantity, not a per-frame one: a render frame carrying 2 logic ticks climbs 2px this frame,
            // matching how the horizontal RunOneMotionTick call just above already applies its own
            // per-tick step ticks times. Reuses EntityScriptProxy.MoveVerticalAndPullPosition - the
            // SAME primitive EvaluateEntitySupport's own "not found" tail already uses for every
            // controller-driven scripted NPC's per-tick vertical (proven pattern - see that method's own
            // doc); wasSupportedEnteringThisTick is always false here because EntitySupport/
            // EvaluateEntitySupport is never called for the player (WasEntitySupportedLastTick stays false
            // for the hero the whole session - see that field's own doc), so this always takes the normal
            // "pull PosZ from the post-Move root" branch. ForceZ is 0 while ClimbStill (frozen) or at
            // either climbable boundary (see MovePlayer's own DESC/MONT "else" branches) - a harmless
            // zero-displacement Move() call in that case, still needed to re-pull PosZ from the root every
            // tick the SAME way the "moving" case does. This entire block is unreachable for every OTHER
            // TargetAnimationId (Idle/Moving/LoadingMap/anything not ported) - the hero's own four golden
            // traces never set TargetAnimationId to either climbing value (no ladder cell lies on any of
            // them), so this addition leaves them byte-identical.
            //
            // CORRECTED (verifier F1/F2): MoveVerticalAndPullPosition's own Controller.Move call alone is
            // NOT enough - it only advances the root along a per-tick displacement, it does not stop
            // CharacterControllerComponent.UpdateGround from re-snapping that same root back to the
            // ground field on the very next RENDERED frame's Update. PlayerManager.
            // SuspendGravityForClimb now also claims Controller.IsVerticalOwnedExternally for the
            // duration of the climb (see that method's own doc) - the SAME latched declaration every
            // controller-driven scripted NPC already makes each tick
            // (EntityScriptProxy.Update's own trailing SetExternalVerticalDisplacement call), so
            // UpdateGround treats the hero as airborne instead of re-grounding it while on the ladder.
            //
            // Declares a FIXED positive sentinel, not player.ForceZ/65536f (measured, verifier F1
            // regression): CharacterControllerComponent.UpdateGround's own gate
            // (`IsVerticalOwnedExternally && _externalVerticalDisplacement > 0f`) only treats a POSITIVE
            // declaration as airborne - "Ground resolution ... on non-rising ticks are unaffected" is
            // that method's own documented contract, i.e. a zero or negative declaration deliberately lets
            // the engine's normal ground-field snap run. That is exactly wrong for THIS state machine:
            // ClimbStill (pad released, ForceZ == 0, holding position mid-ladder) and DESC (ForceZ < 0)
            // are just as much "clinging to the wall, not resting on real terrain" as an ascending tick is
            // - the hero is never actually standing on the ground while Climbing/ClimbStill, regardless of
            // which way ForceZ currently points or whether it is momentarily zero. Measured: with the real
            // exported GroundSnapDistance (4.0px, F1's own fixture fix), declaring the true signed
            // ForceZ/65536f let a frozen ClimbStill 3px above the ladder's own ground height get silently
            // pulled back down to that ground height the very next frame (GroundSnapDistance covers the
            // gap) - defeating the freeze entirely. A fixed positive sentinel here is NOT a fabricated
            // physical value: grep of CharacterControllerComponent.cs confirms the ONLY reader of the
            // latched field this call sets is that single `> 0f` sign check (UpdateGround), never its
            // magnitude - so any positive constant conveys the exact same "airborne, owner-controlled"
            // signal PlayerManager.MovePlayer's own explicit FloorHeight/tileHeightAbove guards
            // (not this engine field) already own as the SOLE ground-detection authority for the whole
            // climb, matching the original PS1 code's own slope-switch logic (no continuous ground-field
            // physics at all while climbing). The REAL per-tick displacement/direction is still exactly
            // player.ForceZ, applied unchanged by MoveVerticalAndPullPosition just above - only the
            // separate airborne-signal latch uses this fixed value.
            if (player.TargetAnimationId is PlayerManager.ClimbingAnimationId or PlayerManager.ClimbStillAnimationId)
            {
                player.MoveVerticalAndPullPosition(player.ForceZ / 65536f, wasSupportedEnteringThisTick: false);
                player.Controller?.SetExternalVerticalDisplacement(ClimbingExternalDisplacementSentinel);
            }
        }
    }

    /// <summary>Runs ONE 50 Hz kinematic tick for a controller-driven, non-player entity (E4.b,
    /// docs/plan-e4-deplacement-scripte.md "Mover scripte par frame") - same shape as
    /// <see cref="TickPlayer"/>, keyed off <see cref="EntityScriptProxy.CurrentAnimationId"/> instead
    /// of <see cref="EntityScriptProxy.TargetAnimationId"/> - see this class' own doc for why.
    /// Called once per logic tick from <see cref="EntityScriptProxy.Update"/>'s own <c>!IsPlayer</c>
    /// branch, inside the SAME per-tick loop that runs this entity's script pass immediately before it and
    /// its <see cref="EntityScriptProxy.EvaluateEntitySupport"/> immediately after (this class' own
    /// doc, ONE-CLOCK fix) - unconditionally (E4.e), not gated on <see cref="EntityScriptProxy.Controller"/>:
    /// <see cref="RunOneKinematicTick"/>'s own controller-null branch integrates <c>Pos*</c> directly, same
    /// as it always did for the pre-E3 hero, so this is safe to call for every non-player entity regardless
    /// of whether it carries a controller.</summary>
    internal static void TickScriptedNpc(EntityScriptProxy entity)
    {
        // E20.e0a3b (D-E0A-8, ADR-0065): an entity born by the interface of the sprite index (and, since E20.e0a4, by a script opcode from a record) whose first animation is not validated yet (CurrentAnimationId still ~0, as the creation leaves it) takes its
        // animation set from the target: the binary's creation has switched to it already (0x80038AB4). Guarded by the marker, so no entity of the map load ever sees this line; the entities from a record made by the script opcodes 0x2D, 0x8A and 0x8B do since E20.e0a4.
        // E20.f5 (D-F5-5): an entity born by the interface of the sprite index (marked by its logical Z, E20.e0k1) takes the speed of the animation asked, the one the tick's clock loads (the binary's UpdateAnimation switches at the tick that sees the request), not of the one the end of the frame validated;
        // the motion of the tick is then exact at the tick of a switch (the bounce of an arrow, the explosion of a ball) whatever the number of ticks per frame. The entities of the map load keep the key of the last frame (D-E19-13).
        // E20.h3e0 (D-H3E0-2, D-E20-104): the objects of the pickup program C255 (the sack the secret rock gives birth to, born by 0x8B) take it too, marked or not: an object the script stops (0x59 [137, 0], the animation 0, speed zero) does not make one
        // more step. The scripted NPCs born by 0x2D, 0x8A and 0x8B keep the key of the last frame (D-E19-13 stays whole, ADR-0018; the discovery's measure B, which widened it to them, moved nine story arcs).
        RunOneMotionTick(entity, KeyAnimationOf(entity));
    }

    /// <summary>The animation whose set the kinematic tick of an entity that is not the hero reads (see <see cref="TickScriptedNpc"/>): shared with <see cref="PeekAdjustedForce"/>, which plans the tick of a carrier before it runs. The target for the hero, for an entity marked by its logical Z, for an entity born in this tick, and (E20.h3e0, D-H3E0-2) for a pickup object born by a script opcode; the animation the last frame validated for the others.</summary>
    private static uint KeyAnimationOf(EntityScriptProxy entity)
        => entity.IsPlayer || (entity.JoinsBirthTick && (entity.CurrentAnimationId == ~0u || PickupAi.IsPickupType(entity.SpriteType))) || entity.HasLogicalZ ? entity.TargetAnimationId : entity.CurrentAnimationId;

    /// <summary>One logic tick's worth of motion for either caller - PhysicsEngine.cs:17 (top of
    /// UpdateEntitiesPhysics): <see cref="EntityScriptProxy.ForceAdjusted"/> is cleared exactly once
    /// per TICK, immediately before that tick's own kinematic step - see that field's own doc. A curtailed
    /// step (<see cref="EntityScriptProxy.MoveControllerAndPullPosition"/>) sets it back within this
    /// SAME tick; it then stays set until the very next tick's own clear, which is exactly what makes it a
    /// reliable "last completed tick was curtailed" signal for the NEXT tick's script pass to read (see
    /// <see cref="EntityScriptProxy.ForceAdjusted"/>'s own doc and this class' own doc, ONE-CLOCK
    /// fix).</summary>
    private static void RunOneMotionTick(EntityScriptProxy entity, uint animSetAnimationId)
    {
        entity.ForceAdjusted = 0;
        // E19.d2c1 R5 (the binary clears +0x140 and +0x13C together at the head of the physics pass, 0x800383B4/0x800383B8).
        entity.CollidedWithEntityZ = 0;
        entity.ZHeldByTick = false;

        // E19.d2c2 S4 (the binary resets the field at 0x80038998 and sets it again at 0x800364C8, at the head of the tick): what carries the hero is recalculated
        // at the head of EVERY tick of the hero from the position it has before this tick's movement, never kept. The other passengers' is cleared by the counters pass and recomputed at the lists step
        // (WorldProxy.RefreshUpdateProxiesAndCollidables), before any entity moves (D5b M4).
        if (entity.IsPlayer)
        {
            EntitySupport.UpdateRidingEntityOfHero(entity);
        }

        // E19.d2c1 R6: the hero's vertical belongs to the tick while it is in the air state (a scripted jump, 0x1B): after the clears above and BEFORE the XY
        // step, the binary's order (Z before XY, 0x80037E34).
        var airborne = entity.IsPlayer && RunHeroVerticalTick(entity);

        // R5 d: the hero outside the airborne state lands on every tick of its rest with gravity (+0x140 stays 1 on the ground). The state
        // itself raises it at its own landing.
        if (entity.IsPlayer && !airborne && (entity.Flags & EntityFlags.Gravity) != 0 && entity.IsOnGround == 1)
        {
            entity.CollidedWithEntityZ = 1;
        }

        // E20.e0k2 W1 (D-E0K-4): an entity marked HasLogicalZ takes its vertical step BEFORE the XY step and its magnet and IsOnGround AFTER it, as the binary's MoveEntity (0x80037E34).
        var logicalZ = entity.HasLogicalZ && RunLogicalZPreXyStep(entity);
        RunOneKinematicTick(entity, animSetAnimationId);
        if (logicalZ)
        {
            RunLogicalZPostXyStep(entity);
        }

        // E19.h3 (H3-R1): after the XY step, a hero still in the state snaps at the top of its jump. E19.m13 (M-11): only with an XY force and an accepted step.
        if (airborne && entity.HeroAirborne)
        {
            SnapHeroAtApex(entity);
        }

        // R6: after each tick of the state, IsOnGround is derived from the position after the XY step, not pulled from the engine: PosZ <= the floor (the binary's
        // !(FloorHeight < PosZ), 0x800380F8, without its +1). E19.d2c2 S3: the floor is the higher of the terrain and the top of an entity under the box.
        // E19.d2c2 D5b M3: a host that tracks the physics passes reads it AGAIN at the end pass (EntityScriptProxy.EndPhysicsTick), once the carrier has moved; the value of the tick is what the later ticks of a
        // self-driven frame and the rest of this tick read.
        if (entity.ZHeldByTick)
        {
            entity.IsOnGround = entity.PosZ + entity.ModZ <= entity.ComputeFloorHeight(entity.ComputeTerrainHeight()) ? 1 : 0;
        }

        entity.MotionTickCount++; // see that field's own doc (ONE-CLOCK invariant instrumentation).
    }

    /// <summary>
    /// E19.d2c1 R6 (docs/plan-e19-opcodes.md §1.2h.3.1): the vertical step of the hero in the air state the logic tick holds, ported from the binary (the force
    /// of the hero <c>0x80036884</c>-<c>0x80036948</c>, the strict landing test <c>0x80036C20</c>-<c>0x80036C34</c> and <c>0x800376E0</c>/<c>0x80037700</c>). Returns
    /// true when the state ran this tick.
    /// <list type="bullet">
    /// <item><description>Entry: the impulse of an animation taken at this tick (<see cref="EntityScriptProxy.IsZForceApplied"/>, R1) or the mark of
    /// <c>0x1B</c> on the hero. The live values of the engine (its gravity, <c>MaxFallSpeed</c>, vertical ownership) are captured, then gravity and fall speed
    /// go to 0 and the vertical becomes external; they are given back AS CAPTURED at the landing (a gravity already at 0 by a <c>0x17</c> stays 0).</description></item>
    /// <item><description>Force: impulse tick, <c>ForceZ = IZF &lt;&lt; 8</c> with no decay; otherwise, with <see cref="EntityFlags.Gravity"/>, the decay
    /// <c>ForceZ -= Gravity &lt;&lt; 8</c> bounded on both sides by <c>ZViscosity &lt;&lt; 8</c>; without Gravity, unchanged.</description></item>
    /// <item><description>Step: <c>F &gt; 0</c> rises (E19.h3: stopped under the bottom of a collidable above or at the absolute ceiling, <see cref="EntitySupport.TryFindCeiling"/>); otherwise the STRICT test <c>PosZ + F &lt; T</c> (<c>T</c>, the terrain under the box at the
    /// position before the XY step): landed means <c>PosZ = T</c>, <c>ForceZ = 0</c> with gravity, <see cref="EntityScriptProxy.CollidedWithEntityZ"/> 1 and
    /// the state ends; not landed, <c>PosZ += F</c>. The logical <see cref="EntityScriptProxy.PosZ"/> is the truth; the root follows by a vertical
    /// displacement of the controller (never a teleport: X and Y keep their fraction).</description></item>
    /// </list>
    /// </summary>
    private static bool RunHeroVerticalTick(EntityScriptProxy hero)
    {
        var impulse = hero.IsZForceApplied != 0;

        var controller = hero.Controller;
        if (controller == null || hero.OwnerEntity?.RootComponent == null)
        {
            hero.HeroFlyMarked = false;
            return false;
        }

        // E19.d2c2 S2 (a fall): outside the air state and without impulse, the first tick of a frame enters it when the head-of-frame pull of that frame found the
        // hero not on the ground and was reliable (the vertical not held elsewhere). Only with the gravity bit (the binary applies no gravity without it). The
        // decision is taken once per frame: the pull's flag is consumed here.
        var fall = !hero.HeroAirborne && !impulse && !hero.HeroFlyMarked && hero.HeadPullGroundTrusted && hero.IsOnGround == 0
            && (hero.Flags & EntityFlags.Gravity) != 0;
        hero.HeadPullGroundTrusted = false;

        // E19.d2c2 F3: the head-of-frame pull held the hero on the flush top of an entity the engine does not see: the state is entered at rest on it (the same entry as a
        // fall, ForceZ 0, but the hero is on the ground: IsOnGround 1 was given by the pull).
        var restOnEntity = !hero.HeroAirborne && !impulse && !hero.HeroFlyMarked && hero.HeadPullFlushOnEntity && (hero.Flags & EntityFlags.Gravity) != 0;
        // E19.d2c2 D5b M1 (D-D5B-3, the entry rule): a hero carried by an entity whose force of the tick is not 0 enters the state held by the tick whatever the engine says of the ground under it (a block that rises
        // under a hero straddling the floor: the engine's ground is the terrain, the carrier is above it).
        if (!restOnEntity && !hero.HeroAirborne && !impulse && !hero.HeroFlyMarked && (hero.Flags & EntityFlags.Gravity) != 0
            && hero.RidingEntity?.GameplayProxy is EntityScriptProxy movingCarrier && movingCarrier.CarrierTickForceZ() != 0)
        {
            restOnEntity = true;
        }

        hero.HeadPullFlushOnEntity = false;

        if (!hero.HeroAirborne)
        {
            if (!impulse && !hero.HeroFlyMarked && !fall && !restOnEntity)
            {
                return false;
            }

            hero.AirborneSavedGravity = controller.Settings.Gravity;
            hero.AirborneSavedMaxFallSpeed = controller.Settings.MaxFallSpeed;
            hero.AirborneSavedVerticalOwned = controller.IsVerticalOwnedExternally;
            hero.AirborneSavedStepHeight = controller.Settings.StepHeight;
            controller.Settings.Gravity = 0f;
            controller.Settings.MaxFallSpeed = 0f;
            controller.IsVerticalOwnedExternally = true;
            hero.HeroAirborne = true;
            if (fall || restOnEntity)
            {
                // The binary at rest lands at every tick (ForceZ 0); the climb leaves +-0x10000. The map's gravity then plays from this very tick.
                hero.ForceZ = 0;
            }
        }

        hero.HeroFlyMarked = false;
        var gravity = (hero.Flags & EntityFlags.Gravity) != 0;
        if (impulse)
        {
            // The lower jump (the binary, 0x80036884-0x80036948): with gravity, on the cells of the x160 bit (VramOR & 0x10) and without boots, the impulse is IZF * 160
            // instead of IZF << 8 (the water of the 0x18 cells). VramOR is the one of the previous tick (it is 0 in the air).
            hero.ForceZ = gravity && (hero.CombinedVramFlagsOR & 0x10) != 0 && BootsLevel(hero) <= 0
                ? hero.IsZForceApplied * 160
                : hero.IsZForceApplied << 8;
        }
        else if (gravity)
        {
            var force = hero.ForceZ - (hero.MapGravityRaw << 8);
            var terminal = hero.MapZViscosityRaw << 8;
            hero.ForceZ = Math.Clamp(force, -terminal, terminal);
        }

        // E19.d2c2 S4 (the binary, 0x80037364): carried and without impulse this tick, the force of the hero is the platform's (0 for an object at rest), taken BEFORE the
        // landing test. The platform is the entity whose logic entity the hero's RidingEntity holds (recalculated at the head of this tick). F2b: the force of the tick it
        // copies is the one the carrier had BEFORE its own landing: the binary computes the forces of all the entities first, so a carrier with gravity at rest
        // gives -(Gravity << 8) and the hero lands on it at every tick. D5b M1 (D-D5B-2): that force is the one of THIS tick even when the carrier has not moved yet (the hero is
        // updated before it), recursive on a pile; the hero's ForceZ and FinalForceZ both take it (the copy of 0x800373BC-C8 is one assignment of the two).
        if (!impulse && hero.RidingEntity?.GameplayProxy is EntityScriptProxy carrier)
        {
            var carried = carrier.CarrierTickForceZ();
            hero.ForceZ = carried;
            hero.FinalForceZ = carried;
        }
        else
        {
            hero.FinalForceZ = hero.ForceZ;
        }

        var tickForce = hero.FinalForceZ;
        var terrain = hero.ComputeTerrainHeight();

        // E19.d2c2 S3: the height to land on is the higher of the terrain and the top of an entity under the box, found by the very call of the binary's support
        // (EvaluateEntitySupport of an NPC: the seed is the reach of this tick's step, clamped up to the terrain + 1).
        var landingHeight = terrain;
        var onEntity = false;
        if (tickForce <= 0 && hero.ScriptHost != null && EntitySupport.IsEligibleSubject(hero))
        {
            var seed = Math.Max(hero.PosZ + hero.ModZ + tickForce, terrain + 1);
            if (hero.TryFindSupportMovingFirst(hero.ScriptHost.Collidables, seed, out var supportTopZ)) // D5b M2: the support moves first when it has not moved in this pass.
            {
                landingHeight = supportTopZ;
                onEntity = true;
            }
        }

        var landed = false;
        if (tickForce <= 0 && hero.PosZ + hero.ModZ + tickForce < landingHeight)
        {
            hero.PosZ = landingHeight - hero.ModZ;
            if (gravity)
            {
                hero.ForceZ = 0;
                hero.FinalForceZ = 0;
            }

            hero.CollidedWithEntityZ = 1;

            // On an entity the hero stays in the state the tick holds (the engine does not see the boxes of entities), with IsOnGround 1; it leaves it only when its
            // support is the terrain again.
            landed = !onEntity;
        }
        else if (tickForce > 0 && hero.TryFindCeilingMovingFirst(hero.ScriptHost?.Collidables ?? Array.Empty<EntityScriptProxy>(), tickForce, out var ceilingPosZ))
        {
            // E19.h3 (H3-R2, binary 0x80036D94): a rise stops under the bottom of a collidable above (or at the absolute ceiling of 1920 px): contact, ForceZ 0 with gravity.
            // D5b M2: the collidable above moves first when it has not moved in this pass.
            hero.PosZ = ceilingPosZ;
            if (gravity)
            {
                hero.ForceZ = 0;
                hero.FinalForceZ = 0;
            }

            hero.CollidedWithEntityZ = 1;
        }
        else
        {
            hero.PosZ += tickForce;
        }

        hero.TileZ = hero.PosZ >> 20;
        hero.ZHeldByTick = true;
        hero.FollowPosZOnRoot();

        if (landed)
        {
            hero.HeroAirborne = false;
            RestoreAirborneEngineValues(hero, controller);
            if (hero.AirborneSavedVerticalOwned)
            {
                controller.SetExternalVerticalDisplacement(GameplayFreeze.OwnerExternalVerticalDisplacement(hero));
            }
        }
        else
        {
            controller.SetExternalVerticalDisplacement(AirborneExternalDisplacementSentinel);

            // E19.d2c2 S6 (binary 0x80037524-0x80037538): no step tolerance in the air - a corner of a cell blocks when its height is above the foot; the 3 px of
            // tolerance only play at ForceZ == 0 (0x80037848). The engine's rule (ground height above foot + StepHeight) then gives the binary's exactly.
            controller.Settings.StepHeight = hero.ForceZ != 0 ? 0f : hero.AirborneSavedStepHeight;
        }

        return true;
    }

    /// <summary>
    /// E19.h3 (H3-R1, binary <c>0x80037848</c>), after the XY step of a tick of the air state: with <see cref="EntityFlags.Gravity"/> and <c>ForceZ == 0</c>, the terrain <c>T'</c>
    /// under the box at the position after the step; if the hero is at most 3 px above it (<c>PosZ - T' &lt;= 0x30000</c>) or at most 3 px + 1 unit under it
    /// (<c>T' - PosZ &lt;= 0x30001</c>), <c>PosZ = T'</c> unless an entity occupies the box at <c>T'</c> (the positional search of
    /// <see cref="EntityCollision"/>, no skipped flags: the snap is then undone, <c>PosZ</c> unchanged). The state is not left: the next tick lands by the strict test.
    /// E19.m13 (M-11): the binary reaches the snap only through two more gates. Gate 1 (<c>0x800377A0</c>, <c>0x800377A8</c>): <c>FinalForceX</c> or <c>FinalForceY</c> non zero,
    /// else it jumps to <c>0x80037DC0</c>. Gate 2 (<c>0x80037938</c>-<c>0x80037948</c>): at least one step attempt accepted, since a refused attempt gives back X, Y and Z (the single
    /// slide, <c>0x800379A0</c>, rewrites the forces and re-enters at <c>0x80037798</c>). Gate 2 is an APPROXIMATION of the binary's per-attempt test (which propagates Z from one
    /// attempt to the next): it reads the real displacement of the tick, <c>LastTickDeltaX/Y</c> (slide included); the gap is bounded and no case of the corpus tells them apart.
    /// Gate 1 is kept for fidelity although it is an equivalent mutant in this model (no force implies no displacement, so gate 2 already returns).
    /// </summary>
    private static void SnapHeroAtApex(EntityScriptProxy hero)
    {
        if ((hero.Flags & EntityFlags.Gravity) == 0 || hero.ForceZ != 0)
        {
            return;
        }

        // Gate 1 (0x800377A0/0x800377A8): no XY force, no snap.
        if (hero.FinalForceX == 0 && hero.FinalForceY == 0)
        {
            return;
        }

        // Gate 2 (0x80037938-0x80037948): no accepted step (the slide included), no snap.
        if (hero.LastTickDeltaX == 0 && hero.LastTickDeltaY == 0)
        {
            return;
        }

        var terrain = hero.ComputeTerrainHeight();
        if (hero.PosZ == terrain || hero.PosZ - terrain > 0x30000 || terrain - hero.PosZ > 0x30001)
        {
            return;
        }

        if (hero.ScriptHost != null && EntityCollision.FindEntityCollisionCandidate(hero, hero.PosX, hero.PosY, terrain, hero.ScriptHost.Collidables) != null)
        {
            return;
        }

        hero.PosZ = terrain;
        hero.TileZ = hero.PosZ >> 20;
        hero.FollowPosZOnRoot();
    }

    /// <summary>
    /// E20.e0k2 (docs/plan-e20-heros.md section 1.18.2, D-E0K-3 to D-E0K-5), the first half of the logical step of an entity that is not the hero: the vertical step the binary takes BEFORE the XY step
    /// (<c>MoveEntity</c> <c>0x80037E34</c>: <c>ComputeZ</c> <c>0x800375E0</c> then <c>ComputeXY</c> <c>0x80037730</c>), in the DLL's frame (the binary's minus one raw unit, ADR-0026). <see cref="RunOneMotionTick"/> calls it,
    /// before the XY step, for an entity marked <see cref="EntityScriptProxy.HasLogicalZ"/> (phase B, W1). Returns false, and changes nothing, for the hero and for an entity without a
    /// controller or a root (the 12 prefabs without a controller keep <c>StepVerticalWithoutController</c>). The model is the hero's air state (<see cref="RunHeroVerticalTick"/>, which it does not touch):
    /// <list type="bullet">
    /// <item><description>Force: the law of the binary, <see cref="EntityScriptProxy.ApplyVerticalForceLaw"/> (the ONE decay site, shared with the support block of the controller); the force of the tick is kept in
    /// <see cref="EntityScriptProxy.TickForceZ"/> before any landing resets it.</description></item>
    /// <item><description>Step: <c>F &gt; 0</c> rises and stops at the absolute ceiling of 1 920 px (<see cref="EntitySupport.TryFindCeiling"/> with the other collidables since E19.d2c2 D5b, moved first when they had not moved in the pass; contact,
    /// <c>ForceZ</c> to 0 with gravity); otherwise the STRICT test <c>PosZ + ModZ + F &lt; T</c>, <c>T</c> being the terrain under the box at the position before the XY step, computed here (never the stale field), or the top
    /// of the entity under the box for a subject (the very call of the binary's support, <see cref="EntitySupport.TryFindSupport"/>): landed means <c>PosZ = T - ModZ</c>, <c>ForceZ</c> and the force of the tick to 0 with
    /// gravity, <see cref="EntityScriptProxy.CollidedWithEntityZ"/> 1; not landed, <c>PosZ += F</c>. Reaching <c>T</c> exactly is not a landing: the contact comes one tick later.</description></item>
    /// <item><description>The logical <see cref="EntityScriptProxy.PosZ"/> is the truth: the root follows by a vertical displacement of the controller (<see cref="EntityScriptProxy.FollowPosZOnRoot"/>, never a
    /// teleport), <see cref="EntityScriptProxy.ZHeldByTick"/> is raised so the horizontal pull does not rewrite it, and the positive latch of the vertical is declared
    /// (<see cref="AirborneExternalDisplacementSentinel"/>) so the engine never anchors the root to the ground.</description></item>
    /// </list>
    /// </summary>
    internal static bool RunLogicalZPreXyStep(EntityScriptProxy entity)
    {
        var controller = entity.Controller;
        if (entity.IsPlayer || controller == null || entity.OwnerEntity?.RootComponent == null)
        {
            return false;
        }

        // The force of the tick. Without gravity and without an impulse the law leaves the force as it is (the flight at constant Z), so the force of the tick starts from it.
        entity.FinalForceZ = entity.ForceZ;
        entity.ApplyVerticalForceLaw();
        entity.CopyCarrierForceZ(); // D5b T6B: a passenger without an impulse takes the force its carrier hands over (0x80037364).
        entity.TickForceZ = entity.FinalForceZ;

        var tickForce = entity.FinalForceZ;
        var gravity = (entity.Flags & EntityFlags.Gravity) != 0;
        var terrain = entity.ComputeTerrainHeight();

        // The height to land on is the higher of the terrain and the top of an entity under the box, found by the very call of the binary's support (the seed is the reach of this tick's step, clamped up to the terrain + 1).
        var landingHeight = terrain;
        if (tickForce <= 0 && entity.ScriptHost != null && EntitySupport.IsEligibleSubject(entity))
        {
            var seed = Math.Max(entity.PosZ + entity.ModZ + tickForce, terrain + 1);
            if (entity.TryFindSupportMovingFirst(entity.ScriptHost.Collidables, seed, out var supportTopZ)) // D5b M2: the support moves first when it has not moved in this pass.
            {
                landingHeight = supportTopZ;
            }
        }

        if (tickForce <= 0 && entity.PosZ + entity.ModZ + tickForce < landingHeight)
        {
            entity.PosZ = landingHeight - entity.ModZ;
            if (gravity)
            {
                entity.ForceZ = 0;
                entity.FinalForceZ = 0;
            }

            entity.CollidedWithEntityZ = 1;
        }
        else if (tickForce > 0 && entity.TryFindCeilingMovingFirst(entity.ScriptHost?.Collidables ?? Array.Empty<EntityScriptProxy>(), tickForce, out var ceilingPosZ)) // D5b M2 (D-D5B-4): the ceilings of the other collidables are ported (O-E0K-6).
        {
            entity.PosZ = ceilingPosZ;
            if (gravity)
            {
                entity.ForceZ = 0;
                entity.FinalForceZ = 0;
            }

            entity.CollidedWithEntityZ = 1;
        }
        else
        {
            entity.PosZ += tickForce;
        }

        entity.TileZ = entity.PosZ >> 20;
        entity.ZHeldByTick = true;
        entity.FollowPosZOnRoot();
        controller.SetExternalVerticalDisplacement(AirborneExternalDisplacementSentinel);
        // W4: the step height of the controller (the hero's S6, generalised): the prefab's value only with gravity and no vertical force.
        if (entity.LogicalZStepHeight < 0f)
        {
            entity.LogicalZStepHeight = controller.Settings.StepHeight;
        }

        controller.Settings.StepHeight = gravity && entity.ForceZ == 0 ? entity.LogicalZStepHeight : 0f;
        return true;
    }

    /// <summary>
    /// E20.e0k2 (D-E0K-4), the second half of the logical step: after the XY step of the tick, the magnet of 3 px (<c>0x80037848</c>, the body of <see cref="SnapHeroAtApex"/>, which stays untouched), then
    /// <see cref="EntityScriptProxy.IsOnGround"/> derived from the position after the step, not pulled from the engine: <c>PosZ + ModZ &lt;=</c> the floor (the binary's <c>!(FloorHeight &lt; PosZ)</c>,
    /// <c>0x800380F8</c>, without its +1; the floor is the higher of the terrain and the top of an entity under the box, <see cref="EntityScriptProxy.ComputeFloorHeight"/>). Same applicability as
    /// <see cref="RunLogicalZPreXyStep"/>; <see cref="RunOneMotionTick"/> calls it after the XY step (W1).
    /// </summary>
    internal static void RunLogicalZPostXyStep(EntityScriptProxy entity)
    {
        if (entity.IsPlayer || entity.Controller == null || entity.OwnerEntity?.RootComponent == null)
        {
            return;
        }

        SnapAtApex(entity);
        entity.IsOnGround = entity.PosZ + entity.ModZ <= entity.ComputeFloorHeight(entity.ComputeTerrainHeight()) ? 1 : 0;
    }

    /// <summary>
    /// The magnet of <see cref="RunLogicalZPostXyStep"/> (binary <c>0x80037848</c>), the same rule as <see cref="SnapHeroAtApex"/> for an entity that is not the hero: with <see cref="EntityFlags.Gravity"/> and
    /// <c>ForceZ == 0</c>, an XY force (gate 1, <c>0x800377A0</c>) and an accepted step (gate 2, <c>0x80037938</c>, read from <c>LastTickDeltaX/Y</c>), the terrain <c>T'</c> under the box at the position after the step;
    /// if the entity is at most 3 px above it (<c>PosZ - T' &lt;= 0x30000</c>) or at most 3 px + 1 unit under it (<c>T' - PosZ &lt;= 0x30001</c>, the window of the binary in the DLL's frame),
    /// <c>PosZ = T'</c> unless an entity occupies the box at <c>T'</c> (the snap is then undone).
    /// </summary>
    private static void SnapAtApex(EntityScriptProxy entity)
    {
        if ((entity.Flags & EntityFlags.Gravity) == 0 || entity.ForceZ != 0)
        {
            return;
        }

        if (entity.FinalForceX == 0 && entity.FinalForceY == 0)
        {
            return;
        }

        if (entity.LastTickDeltaX == 0 && entity.LastTickDeltaY == 0)
        {
            return;
        }

        var terrain = entity.ComputeTerrainHeight();
        if (entity.PosZ == terrain || entity.PosZ - terrain > 0x30000 || terrain - entity.PosZ > 0x30001)
        {
            return;
        }

        if (entity.ScriptHost != null && EntityCollision.FindEntityCollisionCandidate(entity, entity.PosX, entity.PosY, terrain, entity.ScriptHost.Collidables) != null)
        {
            return;
        }

        entity.PosZ = terrain;
        entity.TileZ = entity.PosZ >> 20;
        entity.FollowPosZOnRoot();
    }

    /// <summary>
    /// Gives the engine the values captured at the entry of the air state (its gravity, <c>MaxFallSpeed</c>, vertical ownership and, E19.d2c2 S6,
    /// <c>StepHeight</c>): the landing, and the adoption of a new pawn while the state is up (<c>WorldProxy.AdoptPlayerPawn</c>).
    /// </summary>
    internal static void RestoreAirborneEngineValues(EntityScriptProxy hero, CasaEngine.Framework.Scene.Entities.Components.CharacterControllerComponent controller)
    {
        controller.Settings.Gravity = hero.AirborneSavedGravity;
        controller.Settings.MaxFallSpeed = hero.AirborneSavedMaxFallSpeed;
        controller.Settings.StepHeight = hero.AirborneSavedStepHeight;
        controller.IsVerticalOwnedExternally = hero.AirborneSavedVerticalOwned;
    }

    /// <summary>
    /// One 50 Hz kinematic step - port of <c>PhysicsEngine.UpdateEntityPhysics</c> (PhysicsEngine.cs:1579-1598),
    /// the <c>IncrementForce</c> calls (PhysicsEngine.cs:1445-1446/1490-1491), and the flat-ground half of
    /// <c>ApplyEntityForces</c> (PhysicsEngine.cs:1514-1547) plus the position update (PhysicsEngine.cs:421-422) -
    /// bit-for-bit the former <c>PlayerManager.RunOneTick</c> body, generalized only by which field
    /// supplies the <c>AnimSetsByAnim</c> lookup key (<paramref name="animSetAnimationId"/> - see this
    /// class' own doc for <see cref="TickPlayer"/> vs <see cref="TickScriptedNpc"/>'s own choice). Same V1
    /// scope as before this extraction (E20.i2b: the push <c>PreviousAdjustedForceX/Y</c> is consumed here, <see cref="SlideForce"/>), and the
    /// <c>ApplyEntityForces</c> NegModX/Y/ScreenClipX/Y clamp of the step is ported only for an entity marked
    /// <see cref="EntityScriptProxy.HasLogicalZ"/> (E20.e0k3, <see cref="ClampStepToMapEdge"/>); the hero and the entities born
    /// from a record keep their unbounded step (O-E19-17, D-E19-25) - until E20.g1a marks one that is put in the hands of the hero (<see cref="PlayerManager.PutInHands"/>), which takes the clamp once let go.
    /// </summary>
    private static void RunOneKinematicTick(EntityScriptProxy entity, uint animSetAnimationId)
    {
        PlanForce(entity, animSetAnimationId, commit: true, out var plannedX, out var plannedY);
        entity.ForceX = plannedX;
        entity.ForceY = plannedY;

        // PhysicsEngine.ApplyEntityForces (PhysicsEngine.cs:1514-1547), flat-ground-only - see this
        // method's own doc for what stays out. E20.i2b (D-I2B-1, D-I2B-3): the adjusted force is the function of the binary (0x800366FC): the table of the cell, the shift of the map (SlideEffectId) and the push, which is read once and left at 0
        // for every entity that passes here. The clamp to the map that the binary does inside the same function stays below (ClampStepToMapEdge, for the marked entities only: the step is clamped after the carriers are added, a minimal gap kept, E20.i2d).
        var slide = SlideForce.Compute(entity.ForceX, entity.ForceY, entity.PreviousAdjustedForceX, entity.PreviousAdjustedForceY, entity.TileAttributes & 0xF, entity.SlideEffectId);
        entity.AdjustedForceX = slide.AdjustedX;
        entity.AdjustedForceY = slide.AdjustedY;
        entity.PreviousAdjustedForceX = slide.RemainingPushX;
        entity.PreviousAdjustedForceY = slide.RemainingPushY;
        entity.FinalForceX = entity.AdjustedForceX;
        entity.FinalForceY = entity.AdjustedForceY;
        entity.FinalForceZ = entity.ForceZ;

        // E19.d2c2 S4 (the binary, 0x80037364): the hero carried by an entity adds the AdjustedForce of that entity to its own XY step (D5b M5: the one the carrier has at THIS tick, planned, whether or not it has moved
        // yet; S4 had read the displacement it realized at its previous tick, one tick of phase late).
        // E19.d2c2 D5b T6 (D-D5B-7): every passenger, not only the hero, and every carrier of its chain, once each: the binary's recursion (0x80037388) re-adds the force of the carrier of the carrier to the
        // carrier itself, so the middle of a pile received it twice and its passenger none (the defect of the binary, corrected: D-E19-117); here the passenger adds the planned force of each carrier above it
        // (planned, as the binary, even for a carrier a wall then stops). The depth is bounded to 8 (the corpus has 3 levels at most).
        var carrierDepth = 0;
        for (var carrier = entity.RidingEntity?.GameplayProxy as EntityScriptProxy; carrier != null && carrierDepth < 8; carrier = carrier.RidingEntity?.GameplayProxy as EntityScriptProxy, carrierDepth++)
        {
            PeekAdjustedForce(carrier, out var carriedX, out var carriedY);
            entity.FinalForceX += carriedX;
            entity.FinalForceY += carriedY;
        }

        // E20.e0k3 (D-E0K-7): an entity marked HasLogicalZ has its step bounded to the grid of the map BEFORE the mover, as the forces pass of the binary (0x800366FC-0x800367E0).
        var edgeAdjusted = false;
        if (entity.HasLogicalZ)
        {
            var clamp = ClampStepToMapEdge(entity, entity.FinalForceX, entity.FinalForceY);
            entity.FinalForceX = clamp.StepX;
            entity.FinalForceY = clamp.StepY;
            edgeAdjusted = clamp.Adjusted;
        }

        // E20.e0k5 (D-E0K5-2): an entity born in the game is not yet in the world of the engine (World.AddEntity queues it until the head of the next World.Update) and the mover then adds the step without any test; the step is bounded here by the halving
        // search of the binary (ComputeXYPosition 0x80037730, HalvingStepSearch) on the field of the host, at every tick it runs unintegrated. ForceAdjusted (+0x13C) is raised when no sub-step is accepted. Once integrated, the mover of the engine decides (D-E19-58, D-E20-38).
        var noStepAccepted = false;
        if (entity.Controller != null && entity.HasLogicalZ && entity.SelfEntity?.World == null && (entity.FinalForceX != 0 || entity.FinalForceY != 0))
        {
            var bounded = HalvingStepSearch.Search(entity.FinalForceX, entity.FinalForceY, (entity.TargetDirection & 7) == 0, (dx, dy) => BlockedCorners(entity, dx, dy) != 0);
            entity.FinalForceX = bounded.X;
            entity.FinalForceY = bounded.Y;
            noStepAccepted = !bounded.Accepted;
        }

        var startX = entity.PosX;
        var startY = entity.PosY;

        // PhysicsEngine.cs:421-422 (position update) - E3.d/E4.b: for a controller-driven entity,
        // FinalForceX/Y is routed through the mover's own Move instead of committed directly (see
        // EntityScriptProxy.MoveControllerAndPullPosition's own doc); every other entity (no
        // controller) keeps E2's original collision-free integration, unchanged.
        if (entity.Controller != null)
        {
            var firstStep = entity.MoveControllerAndPullPosition(entity.FinalForceX / 65536f, entity.FinalForceY / 65536f);
            SlideAlongWall(entity, firstStep);
        }
        else
        {
            entity.PosX += entity.FinalForceX;
            entity.PosY += entity.FinalForceY;
        }

        // E20.e0k3: the flag of the clamp is raised AFTER SlideAlongWall, which rewrites ForceAdjusted (0 on an axis that progressed); the binary raises +0x13C in the same tick as the clamp.
        if (edgeAdjusted || noStepAccepted)
        {
            entity.ForceAdjusted = 1;
        }

        entity.LastTickDeltaX = entity.PosX - startX;
        entity.LastTickDeltaY = entity.PosY - startY;

        // PhysicsEngine.cs:1698-1700, same formula EntityRecordMapper/WorldProxy already use to seed
        // TileX/TileY from PosX/PosY elsewhere - kept in sync every tick. TileZ (E4.c deferral, fixed in
        // E4.d - docs/plan-e4-deplacement-scripte.md) was previously refreshed only at spawn; it is now
        // refreshed here every tick too, alongside TileX/TileY, for BOTH callers (TickPlayer/
        // TickScriptedNpc both funnel through this one shared method).
        entity.TileX = (entity.PosX >> 16) / TileWidth;
        entity.TileY = (entity.PosY >> 16) / TileHeight;
        entity.TileZ = entity.PosZ >> 20;
    }

    /// <summary>
    /// The ONE function of the horizontal force of a tick: the target and the step of the animation, then the increment of the force, as the original's UpdateEntityPhysics does. <paramref name="commit"/> true
    /// (<see cref="RunOneKinematicTick"/>) writes the caches of the target and of the step; false (<see cref="PeekAdjustedForce"/>) writes nothing, so a passenger can read the force a carrier is going to have this
    /// tick before the carrier has moved (D-D5B-2: the tick and the calculation cannot diverge). The force returned is the one AFTER the increment; the caller writes <see cref="EntityScriptProxy.ForceX"/>/<see cref="EntityScriptProxy.ForceY"/>.
    /// </summary>
    private static void PlanForce(EntityScriptProxy entity, uint animSetAnimationId, bool commit, out int forceX, out int forceY)
    {
        AnimSetEntry animSet = default;
        var hasAnimSet = entity.AnimSetsByAnim != null
            && entity.AnimSetsByAnim.TryGetValue((int)animSetAnimationId, out animSet);
        var speed = hasAnimSet ? animSet.Speed : 0;
        var acceleration = (hasAnimSet ? animSet.Acceleration : 0) & 0xf;

        var targetX = entity.TargetForceX;
        var targetY = entity.TargetForceY;
        var stepX = entity.ForceStepX;
        var stepY = entity.ForceStepY;

        // PhysicsEngine.UpdateEntityPhysics (PhysicsEngine.cs:1579-1597): only recompute the target
        // force/step when speed, direction or acceleration actually changed since the last tick - exactly
        // the original's own early-out.
        if (entity.Speed != speed || entity.TargetDirection != entity.CurrentDirection || entity.Acceleration != acceleration)
        {
            var dirIndex = (int)entity.TargetDirection;
            var offsetX = dirIndex >= 0 && dirIndex < AnimationTables.OffsetXList.Length ? AnimationTables.OffsetXList[dirIndex] : (short)0;
            var offsetY = dirIndex >= 0 && dirIndex < AnimationTables.OffsetYList.Length ? AnimationTables.OffsetYList[dirIndex] : (short)0;

            targetX = offsetX * speed;
            targetY = offsetY * speed;
            stepX = Math.Abs(targetX - entity.ForceX) >> acceleration;
            stepY = Math.Abs(targetY - entity.ForceY) >> acceleration;

            if (commit)
            {
                entity.CurrentDirection = entity.TargetDirection;
                entity.Speed = speed;
                entity.Acceleration = acceleration;
                entity.TargetForceX = targetX;
                entity.TargetForceY = targetY;
                entity.ForceStepX = stepX;
                entity.ForceStepY = stepY;
            }
        }

        // E19.d2c1 R7 (the binary, 0x80036954-0x80036A50), the hero alone: on LOCAL copies of the target and of the step (the caches above stay those of the
        // animation), the ice (VramOR & 0x20) divides the step by 16 and the water (VramOR & 0x08, without boots) halves the target, both with the signed
        // arithmetic shift of the binary (rounded down). The boots level is read only when the water asks for it.
        if (entity.IsPlayer)
        {
            var vramFlags = entity.CombinedVramFlagsOR;
            if ((vramFlags & 0x20) != 0)
            {
                stepX = (int)(((long)stepX * 0x1000) >> 16);
                stepY = (int)(((long)stepY * 0x1000) >> 16);
            }

            if ((vramFlags & 0x08) != 0 && BootsLevel(entity) <= 0)
            {
                targetX = (int)(((long)targetX * 0x8000) >> 16);
                targetY = (int)(((long)targetY * 0x8000) >> 16);
            }
        }

        // PhysicsEngine.cs:1445-1446/1490-1491.
        forceX = IncrementForce(entity.ForceX, targetX, stepX);
        forceY = IncrementForce(entity.ForceY, targetY, stepY);
    }

    /// <summary>
    /// E19.d2c2 D5b M5 (D-D5B-2, D-E19-117): the planned horizontal force of <paramref name="carrier"/> at the CURRENT tick (<see cref="EntityScriptProxy.AdjustedForceX"/>/<see cref="EntityScriptProxy.AdjustedForceY"/>, the force
    /// the binary's passenger adds to its own, <c>0x8003739C-B0</c>, planned and not realized: a carrier stopped by a wall still hands it over). When the carrier has already moved in this pass it is the one it used; else it is
    /// calculated by <see cref="PlanForce"/> without writing anything, with the animation key of its own tick. A carrier that does not move at this tick (not active, or blocked by another entity) hands over 0.
    /// </summary>
    internal static void PeekAdjustedForce(EntityScriptProxy carrier, out int adjustedX, out int adjustedY)
    {
        var pass = carrier.ScriptHost?.PhysicsPassId ?? 0;
        if (pass != 0 && carrier.PhysicsDoneInPass == pass)
        {
            adjustedX = carrier.AdjustedForceX;
            adjustedY = carrier.AdjustedForceY;
            return;
        }

        if (!carrier.Status.IsActive() || carrier.BlockedByEntity != null)
        {
            adjustedX = 0;
            adjustedY = 0;
            return;
        }

        // E20.i2b (D-I2B-4): the same function as the tick, nothing written (the push stays for the carrier's own tick).
        PlanForce(carrier, KeyAnimationOf(carrier), commit: false, out var plannedX, out var plannedY);
        var slide = SlideForce.Compute(plannedX, plannedY, carrier.PreviousAdjustedForceX, carrier.PreviousAdjustedForceY, carrier.TileAttributes & 0xF, carrier.SlideEffectId);
        adjustedX = slide.AdjustedX;
        adjustedY = slide.AdjustedY;
    }

    /// <summary>The result of <see cref="ClampStepToMapEdge"/>: the step to take on each axis and whether an edge bounded it.</summary>
    internal readonly record struct MapEdgeClamp(int StepX, int StepY, bool Adjusted);

    /// <summary>
    /// E20.e0k3 (docs/plan-e20-heros.md section 1.18.3, D-E0K-7, phase A): the clamp of the step to the grid of the map (52 x 60 cells), ported from the forces pass of the binary (<c>0x800366FC</c>-<c>0x800367E0</c>). Pure: it reads
    /// the position and the bounds the entity already carries (<see cref="EntityScriptProxy.NegModX"/>/<see cref="EntityScriptProxy.NegModY"/> = <c>+0x108</c>/<c>+0x10C</c>, <see cref="EntityScriptProxy.ScreenClipX"/>/
    /// <see cref="EntityScriptProxy.ScreenClipY"/> = <c>+0xFC</c>/<c>+0x100</c>, set by <see cref="EntitySpawnFactory.SetEntityDimensions"/>) and moves nothing. Per axis the arrival <c>Pos + step</c> is compared
    /// STRICTLY (the two <c>slt</c> of the binary, <c>0x80036774</c>/<c>0x80036788</c> on X and <c>0x800367AC</c>/<c>0x800367C0</c> on Y): below the low bound it is brought back to it, else above the high bound it is brought back to it,
    /// and the flag is raised (<c>+0x13C</c>, the same tick); an arrival exactly ON a bound is neither bounded nor flagged. The two axes are independent (a diagonal step bounded on X keeps its Y). Phase B calls it before the mover for an
    /// entity marked <see cref="EntityScriptProxy.HasLogicalZ"/> only (see <see cref="RunOneKinematicTick"/>).
    /// </summary>
    internal static MapEdgeClamp ClampStepToMapEdge(EntityScriptProxy entity, int stepX, int stepY)
    {
        var x = ClampAxisToMapEdge(entity.PosX, stepX, entity.NegModX, entity.ScreenClipX);
        var y = ClampAxisToMapEdge(entity.PosY, stepY, entity.NegModY, entity.ScreenClipY);
        return new MapEdgeClamp(x.Step, y.Step, x.Bounded || y.Bounded);
    }

    private static (int Step, bool Bounded) ClampAxisToMapEdge(int position, int step, int low, int high)
    {
        var arrival = (long)position + step;
        if (arrival < low)
        {
            return (low - position, true);
        }

        if (high < arrival)
        {
            return (high - position, true);
        }

        return (step, false);
    }

    /// <summary>
    /// E19.h4 H4-R2/H4-R4 (docs/plan-e19-opcodes.md §1.2n.4), step 1 of the slide along walls: what the binary's <c>ComputeXYPosition</c> (<c>0x80037730</c>) does once no half
    /// step of the tick is accepted. Run right after the controller's first step of the kinematic tick, and only when <c>TargetDirection</c> and the requested displacement
    /// agree (a cardinal direction asks its axis alone with its sign, an oblique one both axes with the signs of its quadrant; <c>TargetDirection &gt;= 32</c> never does):
    /// then it replaces the <see cref="EntityScriptProxy.ForceAdjusted"/> the first step posted, which stays as it is otherwise (and for every direct call of
    /// <see cref="EntityScriptProxy.MoveControllerAndPullPosition"/>).
    /// <list type="bullet">
    /// <item><description>Cardinal: when the first step made no progress on its axis, no entity touched it and the slide is not forbidden (<c>NoObstacleSlide</c>, bit <c>0x2000</c>),
    /// the four corners of the box, taken one 16.16 unit further in the walking direction, give the table of <c>0x80023734</c>: <c>ForceAdjusted</c>, or ONE second step along
    /// the wall (a quarter pixel less than a pixel to the side for a step north or south, half a pixel for east or west; <see cref="EntityScriptProxy.SlideCount"/>
    /// counts it). A tick that progressed leaves <c>ForceAdjusted</c> at 0.</description></item>
    /// <item><description>Oblique: no second step (the engine already advanced the free axis, O-E19-28 a); <c>ForceAdjusted</c> only when an axis made no progress AND (the slide is
    /// forbidden, or the table of the corners at the position reached says so, or no axis progressed).</description></item>
    /// </list>
    /// A corner is blocked like the engine blocks it (<c>IsHorizontalMoveBlocked</c>): its cell is not walkable for the entity's mask, or its ground is higher than the foot plus
    /// the step height of the controller.
    /// </summary>
    private static void SlideAlongWall(EntityScriptProxy entity, Vector3 firstStep)
    {
        var direction = entity.TargetDirection;
        var forceX = entity.FinalForceX;
        var forceY = entity.FinalForceY;
        if (direction >= 32)
        {
            return;
        }

        var cardinal = (direction & 7) == 0;
        bool agrees;
        if (cardinal)
        {
            agrees = direction switch
            {
                0 => forceY > 0 && forceX == 0,
                8 => forceX < 0 && forceY == 0,
                16 => forceY < 0 && forceX == 0,
                _ => forceX > 0 && forceY == 0,
            };
        }
        else
        {
            var west = direction < 16;
            var south = direction < 8 || direction > 24;
            agrees = (west ? forceX < 0 : forceX > 0) && (south ? forceY > 0 : forceY < 0);
        }

        if (!agrees)
        {
            return;
        }

        var requestedX = forceX / 65536f;
        var requestedY = forceY / 65536f;
        var noProgressX = EntityScriptProxy.AxisMadeNoProgress(requestedX, firstStep.X);
        var noProgressY = EntityScriptProxy.AxisMadeNoProgress(requestedY, firstStep.Y);
        var forbidden = entity.XCollisionEntity != null || (entity.Flags & EntityFlags.NoObstacleSlide) != 0;

        if (!cardinal)
        {
            if (!noProgressX && !noProgressY)
            {
                entity.ForceAdjusted = 0;
                return;
            }

            var adjusted = forbidden || (noProgressX && noProgressY);
            if (!adjusted)
            {
                var corners = BlockedCorners(entity, 0, 0);
                adjusted = direction switch
                {
                    < 8 or > 16 and < 24 => Corner(corners, 0) && Corner(corners, 3),
                    _ => Corner(corners, 1) && Corner(corners, 2),
                };
            }

            entity.ForceAdjusted = adjusted ? 1 : 0;
            return;
        }

        var alongX = direction is 8 or 24;
        if (!(alongX ? noProgressX : noProgressY))
        {
            entity.ForceAdjusted = 0;
            return;
        }

        if (forbidden)
        {
            entity.ForceAdjusted = 1;
            return;
        }

        var blocked = BlockedCorners(entity, direction == 24 ? 1 : direction == 8 ? -1 : 0, direction == 0 ? 1 : direction == 16 ? -1 : 0);
        bool c0 = Corner(blocked, 0), c1 = Corner(blocked, 1), c2 = Corner(blocked, 2), c3 = Corner(blocked, 3);
        int slideX = 0, slideY = 0;
        bool tableAdjusts;
        switch (direction)
        {
            case 0:
                tableAdjusts = (c2 && c3) || c0 || c1;
                slideX = c2 && !c3 ? 0xC000 : c3 && !c2 ? -0xC000 : 0;
                break;
            case 8:
                tableAdjusts = (c0 && c2) || c1 || c3;
                slideY = c0 && !c2 ? 0x8000 : c2 && !c0 ? -0x8000 : 0;
                break;
            case 16:
                tableAdjusts = (c0 && c1) || c2 || c3;
                slideX = c0 && !c1 ? 0xC000 : c1 && !c0 ? -0xC000 : 0;
                break;
            default:
                tableAdjusts = (c1 && c3) || c0 || c2;
                slideY = c1 && !c3 ? 0x8000 : c3 && !c1 ? -0x8000 : 0;
                break;
        }

        if (tableAdjusts || (slideX == 0 && slideY == 0))
        {
            entity.ForceAdjusted = 1;
            return;
        }

        var slide = entity.MoveControllerAndPullPosition(slideX / 65536f, slideY / 65536f);
        entity.SlideCount++;
        var slidAlongX = slideX != 0;
        var slideRequested = (slidAlongX ? slideX : slideY) / 65536f;
        entity.ForceAdjusted = EntityScriptProxy.AxisMadeNoProgress(slideRequested, slidAlongX ? slide.X : slide.Y) ? 1 : 0;
    }

    private static bool Corner(int mask, int index) => (mask & (1 << index)) != 0;

    /// <summary>
    /// The blocked corners (bit i of the result: corner [i], with [0] = (x1, y1), [1] = (x2, y1), [2] = (x1, y2), [3] = (x2, y2), as <c>ComputeEntityGroundHeight</c> <c>0x800370C4</c>
    /// takes them) of the box of <paramref name="entity"/> at its position moved by (<paramref name="advanceX"/>, <paramref name="advanceY"/>) 16.16 units; none without a cell field.
    /// </summary>
    internal static int BlockedCorners(EntityScriptProxy entity, int advanceX, int advanceY)
    {
        if (entity.ReadCollisionField() is not CellsCollisionField field || entity.Controller == null)
        {
            return 0;
        }

        var left = entity.PosX + advanceX + entity.ModX;
        var top = entity.PosY + advanceY + entity.ModY;
        var xs = new[] { left >> 16, (left + entity.Width) >> 16 };
        var ys = new[] { top >> 16, (top + entity.Height) >> 16 };
        // E20.i2a (D-I2A-3): the LIVE mask of the controller, not the one rebuilt from the flags - the hero's carries the wall of the deep water (CellsCollisionField.DeepWaterWallMaskBit), without which the slide along the edge of the water
        // would be judged on other corners than the mover's. For every other entity the controller's mask is WalkabilityMaskFor(Flags) (spawn and ResyncControllerFromFlags), the same value.
        var mask = entity.Controller.Settings.WalkabilityMask;
        var reach = entity.PosZ / 65536f + entity.Controller.Settings.StepHeight;
        var blocked = 0;
        for (var i = 0; i < 4; i++)
        {
            // E20.h2 (D-H2-6): under the sand cape the corners are judged at the foot of the hero (the rule of the level), as the engine's own sweep samples them; every other mask at Z = 0.
            var point = new Vector3(xs[i & 1], ys[i >> 1], (mask & CellsCollisionField.SandCapeWallMaskBit) != 0 ? reach : 0f);
            if (!field.TrySampleGround(point, float.MaxValue, mask, out var sample) || !sample.IsWalkable || sample.GroundHeight > reach)
            {
                blocked |= 1 << i;
            }
        }

        return blocked;
    }

    /// <summary>
    /// E19.d2c1 R7: the boots level of the hero, 3, 2 or 1 when the object <c>0x1C</c>, <c>0x1B</c> or <c>0x1A</c> is owned (<see cref="PlayerManager.GetNumberOfItem"/>,
    /// <c>NumberOfItems[id * 2 + 1]</c>), else 0; 0 too without a script host (a bare proxy), without exception.
    /// </summary>
    private static int BootsLevel(EntityScriptProxy hero)
    {
        var state = hero.ScriptHost?.GameState;
        return state == null ? 0 : PlayerManager.BootsLevelOf(state); // E20.c2a T2: the step 1 of UpdateItemEffectState, shared.
    }

    /// <summary>Bit-for-bit port of <c>PhysicsEngine.IncrementForce</c> (PhysicsEngine.cs:1551-1576,
    /// address 0x800367e4) - moved here verbatim from <see cref="PlayerManager"/>.</summary>
    internal static int IncrementForce(int force, int targetForce, int step)
    {
        if (targetForce != force)
        {
            if (force < targetForce)
            {
                force += step;

                if (targetForce < force)
                {
                    return targetForce;
                }
            }
            else
            {
                force -= step;

                if (force < targetForce)
                {
                    return targetForce;
                }
            }
        }

        return force;
    }
}
