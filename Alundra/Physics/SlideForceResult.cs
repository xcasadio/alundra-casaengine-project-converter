#nullable enable

namespace Alundra.Physics;

/// <summary>The outcome of <see cref="SlideForce.Compute"/>: the adjusted force of the tick (<c>+0xDC</c>/<c>+0xE0</c>, 16.16 raw units) and the push left in <c>+0xCC</c>/<c>+0xD0</c> (always 0: the push is consumed by the tick).</summary>
public readonly record struct SlideForceResult(int AdjustedX, int AdjustedY, int RemainingPushX, int RemainingPushY);
