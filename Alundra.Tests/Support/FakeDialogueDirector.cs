#nullable enable
using System;
using System.Collections.Generic;
using CasaEngine.Framework.Dialogue.Assets;
using Alundra.Dialogues;
using Alundra.Entities;

namespace Alundra.Tests.Support;

/// <summary>A dialogue box with controllable open/choice state and optional observations for script tests.</summary>
internal sealed class FakeDialogueDirector : IDialogueDirector
{
    public bool HasPresenter => true;

    public bool IsOpen { get; set; }

    public bool IsAwaitingChoice { get; set; }

    public Action<EntityScriptProxy?>? OnOpenSpeaker { get; init; }

    public Action<DialogueAsset?, string?, int>? OnOpen { get; init; }

    public void OpenSpeaker(EntityScriptProxy? speaker, int? nameId = null) => OnOpenSpeaker?.Invoke(speaker);

    public void Open(DialogueAsset? asset, string? node, int controlMode) => OnOpen?.Invoke(asset, node, controlMode);

    public void SetTextFlags(int flags)
    {
    }

    public void LatchTextStep()
    {
    }

    public void SetScrollMode(int mode)
    {
    }

    public void LatchScrollStart()
    {
    }

    /// <summary>E20.e0c T4: the close masks asked, in order.</summary>
    public List<int> CloseMasks { get; } = new();

    public void SetCloseMask(int mask) => CloseMasks.Add(mask);

    /// <summary>E20.e0c T4: the composed lines opened (text and control mode), in order; the box is then open.</summary>
    public List<(string Text, int Mode)> Opens { get; } = new();

    public void OpenComposed(string font3Text, int controlMode)
    {
        Opens.Add((font3Text, controlMode));
        IsOpen = true;
    }

    public bool RequestScriptClose() => false;

    public void Tick()
    {
    }

    public void OpenChoice(IReadOnlyList<string> labels)
    {
    }

    public int? TakeChoiceResult() => null;
}
