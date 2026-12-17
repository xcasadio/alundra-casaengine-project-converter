using System;
using Alundra.Entities;
using Alundra.Hero;
using Alundra.Maps;

namespace Alundra.Events;

public sealed partial class EventProgramRunner
{
    private const int HatchSound = 61;
    private const int HatchGroundPropertyMask = 0x80;
    private const int HatchTemplateStride = 3;

    internal bool ShipDoorsEnabled { get; init; }

    private readonly record struct ShipDoor(int X, int Y, int Z, int ClosedTemplateY);

    internal enum ShipDoorPhase
    {
        Initialize,
        WaitingForPlayer,
        BeginOpening,
        ShowOpenTemplate,
        ReleasePlayer,
        Complete,
    }

    internal struct ShipDoorProgress
    {
        public ShipDoorPhase Phase;
        public int PassesUntilNextPhase;
    }

    private ShipDoor? FindShipDoor(MapEvent mapEvent)
    {
        if (!ShipDoorsEnabled || mapEvent.ProgramBMap != mapEvent.OriginalProgramBMap)
        {
            return null;
        }

        return (mapEvent.Id, mapEvent.ProgramBMap) switch
        {
            (1, 130) => new(18, 38, 8, 20),
            (2, 131) => new(15, 28, 7, 29),
            (3, 132) => new(21, 28, 7, 39),
            (4, 133) => new(16, 42, 5, 48),
            _ => null,
        };
    }

    private void RunShipDoor(EntityScriptProxy player, ShipDoor door, ref ShipDoorProgress progress)
    {
        if (progress.PassesUntilNextPhase > 0 && --progress.PassesUntilNextPhase > 0)
        {
            return;
        }

        switch (progress.Phase)
        {
            case ShipDoorPhase.Initialize:
                SetScriptCellBits(door.X, door.Y, 0, HatchGroundPropertyMask, set: false);
                CopyHatchTemplate(door, door.ClosedTemplateY);
                progress.Phase = ShipDoorPhase.WaitingForPlayer;
                break;

            case ShipDoorPhase.WaitingForPlayer:
                var logic = player.LogicEntity ?? player;
                var canOpen = IsPlayerInArea(door.X, door.X, door.Y, door.Y, door.Z, door.Z)
                    && logic.IsOnGround != 0
                    && (_gameState.TickPad.ButtonsHold & PadState.Up) != 0;
                player.EventProgramState.Result = canOpen ? 1 : 0;
                if (canOpen)
                {
                    logic.TargetAnimationId = 0;
                    SetPlayerControlLocked(true);
                    progress.Phase = ShipDoorPhase.BeginOpening;
                }

                break;

            case ShipDoorPhase.BeginOpening:
                PlayScriptSound2(HatchSound);
                CopyHatchTemplate(door, door.ClosedTemplateY + HatchTemplateStride);
                // The wait's first pass only arms the counter; counting starts at zero next pass.
                progress.PassesUntilNextPhase = 8 + 1;
                progress.Phase = ShipDoorPhase.ShowOpenTemplate;
                break;

            case ShipDoorPhase.ShowOpenTemplate:
                CopyHatchTemplate(door, door.ClosedTemplateY + 2 * HatchTemplateStride);
                SetScriptCellBits(door.X, door.Y, 0, HatchGroundPropertyMask, set: false);
                progress.PassesUntilNextPhase = 15 + 1;
                progress.Phase = ShipDoorPhase.ReleasePlayer;
                break;

            case ShipDoorPhase.ReleasePlayer:
                SetScriptCellBits(door.X, door.Y, 0, HatchGroundPropertyMask, set: true);
                SetPlayerControlLocked(false);
                progress.Phase = ShipDoorPhase.Complete;
                break;

            case ShipDoorPhase.Complete:
                break;

            default:
                throw new InvalidOperationException($"Unexpected ship door phase: {progress.Phase}.");
        }
    }

    private void CopyHatchTemplate(ShipDoor door, int sourceY)
        => CopyScriptTiles(0, sourceY, 1, 2, door.X, door.Y - 1);
}
