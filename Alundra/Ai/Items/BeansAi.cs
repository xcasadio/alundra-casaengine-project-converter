#nullable enable
using System;
using System.Collections.Generic;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;

namespace Alundra.Ai.Items;

/// <summary>
/// E20.h3c T1 phase A, tests first (docs/plan-e20-heros.md section 1.30.4a): the COMPILING SKELETON of the beans in the hands. The five functions exist with the signatures the tests call and do nothing (the start and the driver answer 1), so that every test of the slice is red for the right reason. The body is the next commit.
/// </summary>
internal static class BeansAi
{
    internal static readonly int[] SpriteTypes = { 1 };

    internal const int TickCode = 73;

    internal const int DeactivateCode = 21;

    internal const int PotSpriteType = 0x199;

    internal static readonly IReadOnlyList<(int Slot, int Code)> Keys = Array.Empty<(int Slot, int Code)>();

    internal static IDisposable Register(NativeSpriteRegistry registry) => new Registrations(new Nothing(), new Nothing());

    internal static int Start(EntityScriptProxy hero) => 1;

    internal static int Drive(EntityScriptProxy hero) => 1;

    internal static void Cancel(EntityScriptProxy hero)
    {
    }

    internal static void Tick(EntityScriptProxy bean)
    {
    }

    internal static void Deactivate(EntityScriptProxy bean)
    {
    }

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
        }
    }

    private sealed class Registrations : IDisposable
    {
        private readonly IDisposable _tick;
        private readonly IDisposable _deactivate;

        public Registrations(IDisposable tick, IDisposable deactivate)
        {
            _tick = tick;
            _deactivate = deactivate;
        }

        public void Dispose()
        {
            _tick.Dispose();
            _deactivate.Dispose();
        }
    }
}
