using System;
using System.Collections.Generic;

namespace LootKit;

/// <summary>
/// Weighted selection primitives. Every roll goes through an injected
/// <c>randRange(minInclusive, maxInclusive)</c> so a loot roll is deterministic for a seeded
/// generator and testable without one.
/// </summary>
/// <remarks>
/// Pass <c>rng.RandiRange</c> from a Godot <c>RandomNumberGenerator</c>, or any equivalent.
/// The module takes the delegate rather than the generator so it never has to care which you
/// use — and so a test can hand it a fixed roll.
/// </remarks>
public static class WeightedPick
{
    // The first use of any kit type prints the liveness marker.
    static WeightedPick() => KitLive.Announce();

    /// <summary>
    /// An index into <paramref name="weights"/>, chosen proportionally. Zero and negative
    /// weights are excluded entirely rather than treated as very unlikely — a zero weight
    /// means "cannot happen", which is how a designer reads it.
    /// </summary>
    /// <returns>The chosen index, or -1 when every weight is non-positive.</returns>
    public static int Index(IReadOnlyList<int> weights, Func<int, int, int> randRange)
    {
        if (weights is null) throw new ArgumentNullException(nameof(weights));
        if (randRange is null) throw new ArgumentNullException(nameof(randRange));

        var total = 0;
        for (var i = 0; i < weights.Count; i++)
            if (weights[i] > 0) total += weights[i];
        if (total <= 0) return -1;

        var roll = randRange(1, total);
        var accumulated = 0;
        for (var i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0) continue;
            accumulated += weights[i];
            if (roll <= accumulated) return i;
        }

        // Unreachable while randRange honours its bounds; clamping beats throwing in a
        // drop path, so fall back to the last eligible entry.
        for (var i = weights.Count - 1; i >= 0; i--)
            if (weights[i] > 0) return i;
        return -1;
    }

    /// <summary>
    /// An index chosen so that <em>cheaper is commoner</em>: each entry's weight is
    /// <c>(maxCost - cost) + 1</c>. The +1 keeps the most expensive entry reachable rather
    /// than impossible, which a plain inverse would make it.
    /// </summary>
    /// <returns>The chosen index, or -1 for an empty list.</returns>
    public static int IndexByInverseCost(IReadOnlyList<int> costs, Func<int, int, int> randRange)
    {
        if (costs is null) throw new ArgumentNullException(nameof(costs));
        if (costs.Count == 0) return -1;

        var maxCost = 0;
        for (var i = 0; i < costs.Count; i++)
            if (costs[i] > maxCost) maxCost = costs[i];

        var weights = new int[costs.Count];
        for (var i = 0; i < costs.Count; i++)
            weights[i] = maxCost - costs[i] + 1;

        return Index(weights, randRange);
    }

    /// <summary>True on a <c>percent</c>-in-100 roll. Zero never fires; 100 always does.</summary>
    public static bool Chance(int percent, Func<int, int, int> randRange)
    {
        if (percent <= 0) return false;
        if (percent >= 100) return true;
        return randRange(1, 100) <= percent;
    }
}
