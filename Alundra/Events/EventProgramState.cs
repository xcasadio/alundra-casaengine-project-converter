#nullable enable
using System;

namespace Alundra.Events;

/// <summary>
/// Port of AlundraEngine.Gameplay.Scripts.EventProgramState (alundra-datas-analyser
/// AlundraTools/AlundraEngine/Gameplay/Scripts/EventProgramState.cs) - the interpreter's per-program
/// execution cursor: which bytecode blob it is walking (<see cref="Codes"/>), where in it
/// (<see cref="CodeIndex"/>), the last-fetched opcode byte (<see cref="Sp"/> - named after the original's
/// own misleading comment, "pointer on code =&gt; use Codes instead"), a scratch register most
/// conditional/waiting opcodes stash their own state in (<see cref="Parameters"/>), and the last
/// true/false outcome a condition opcode left behind for a following conditional-goto to consume
/// (<see cref="Result"/>).
///
/// Field <see cref="_30"/> is the loop counter of the program (the original's own name for it is just the struct
/// offset, <c>state + 0x30</c>): <c>0x73</c> sets it and <c>0x74</c> decrements it and jumps back while it stays positive
/// (E19.c1 T3). Nothing else touches it, and the interpreter never resets it.
///
/// <see cref="_34"/> IS read (E16.a T4, D-E16-21): the "stored choice param" family's own remembered
/// return point. <c>0x78</c>/<c>0x79</c>/<c>0x7B</c>/<c>0x7C</c> write it (to <c>CodeIndex</c> + their
/// own instruction size, right after themselves) when they take their jump; <c>0x7D</c>/<c>0x7E</c>/
/// <c>0x7F</c>/<c>0x80</c>/<c>0x81</c> read it back to jump there (<c>_34 - CodeIndex</c>), the dominant
/// pattern being a <c>0x78</c> ... <c>0x7D</c> pair around a dialogue-choice block.
/// </summary>
public sealed class EventProgramState
{
    /// <summary>Last-fetched opcode byte (Codes[CodeIndex] at the start of the current fetch) - not a
    /// pointer despite the name (see original's own comment).</summary>
    public int Sp;

    public readonly int[] Parameters = new int[10];

    /// <summary>Last true/false (1/0) outcome a condition opcode (e.g. IfTrueGoto's predicate) left
    /// behind.</summary>
    public int Result;

    public int _30;
    public int _34;

    /// <summary>The bytecode blob this program is walking - null means "no program loaded" (mirrors the
    /// original's own null check in FillDataFromCommand/RunScript).</summary>
    public byte[]? Codes;

    public int CodeIndex;

    internal EventProgramRunner.Sailor12Progress Sailor12;
    internal EventProgramRunner.ShipCabinProgress ShipCabin;
    internal EventProgramRunner.ShipCameraStage ShipCamera;
    internal EventProgramRunner.ShipBlockZonePhase ShipBlockZone;
    internal EventProgramRunner.ShipSailorPatrolProgress ShipSailorPatrol;
    internal EventProgramRunner.ShipGullProgress ShipGull;
    internal EventProgramRunner.ShipCrewProgress ShipCrew;
    internal EventProgramRunner.Map168InteractionStage Map168Interaction;
    internal EventProgramRunner.CloseGatedDialogueStage CloseGatedDialogue;
    internal EventProgramRunner.TemporaryInteractionDialogueStage TemporaryInteractionDialogue;

    public void CopyFrom(EventProgramState other)
    {
        Sp = other.Sp;
        Codes = other.Codes;
        CodeIndex = other.CodeIndex;
        Array.Copy(other.Parameters, Parameters, Parameters.Length);
        Result = other.Result;
        _30 = other._30;
        _34 = other._34;
        Sailor12 = other.Sailor12;
        ShipCabin = other.ShipCabin;
        ShipCamera = other.ShipCamera;
        ShipBlockZone = other.ShipBlockZone;
        ShipSailorPatrol = other.ShipSailorPatrol;
        ShipGull = other.ShipGull;
        ShipCrew = other.ShipCrew;
        Map168Interaction = other.Map168Interaction;
        CloseGatedDialogue = other.CloseGatedDialogue;
        TemporaryInteractionDialogue = other.TemporaryInteractionDialogue;
    }
}
