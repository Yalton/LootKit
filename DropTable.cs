#nullable enable
using System;
using System.Collections.Generic;

namespace LootKit;

/// <summary>
/// A weighted table of anything. Build it once from your registries, roll it per drop.
/// </summary>
/// <typeparam name="T">Whatever your loot is — a resource, an id, a factory delegate.</typeparam>
/// <remarks>
/// Generic on purpose: the source system's resolver enumerated three concrete registries and
/// read a <c>Cost</c> property off three concrete resource types, which is exactly the coupling
/// that kept it in one game. Here the caller does that mapping once and hands over pairs.
/// </remarks>
public sealed class DropTable<T>
{
    /// <summary>Creates an empty table. The first kit object in a process prints the liveness marker.</summary>
    public DropTable() => KitLive.Announce();

    private readonly List<T> _entries = new();
    private readonly List<int> _weights = new();

    public int Count => _entries.Count;
    public IReadOnlyList<T> Entries => _entries;

    /// <summary>Adds an entry. A weight of zero or less is kept but can never be rolled,
    /// which lets a caller disable an entry without rebuilding the table.</summary>
    public DropTable<T> Add(T entry, int weight)
    {
        _entries.Add(entry);
        _weights.Add(weight);
        return this;
    }

    /// <summary>
    /// Adds every item, weighting each so cheaper items are commoner —
    /// <c>(maxCost - cost) + 1</c>, computed across the items in this call.
    /// </summary>
    public DropTable<T> AddByInverseCost(IReadOnlyList<T> items, Func<T, int> costOf)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));
        if (costOf is null) throw new ArgumentNullException(nameof(costOf));
        if (items.Count == 0) return this;

        var maxCost = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var cost = costOf(items[i]);
            if (cost > maxCost) maxCost = cost;
        }

        for (var i = 0; i < items.Count; i++)
            Add(items[i], maxCost - costOf(items[i]) + 1);

        return this;
    }

    /// <summary>Rolls one entry, or <c>default</c> when the table is empty or every weight is
    /// non-positive. Check <see cref="TryRoll"/> if <c>default</c> is a legitimate entry.</summary>
    public T? Roll(Func<int, int, int> randRange) => TryRoll(randRange, out var entry) ? entry : default;

    public bool TryRoll(Func<int, int, int> randRange, out T? entry)
    {
        var index = WeightedPick.Index(_weights, randRange);
        if (index < 0)
        {
            entry = default;
            return false;
        }
        entry = _entries[index];
        return true;
    }

    public void Clear()
    {
        _entries.Clear();
        _weights.Clear();
    }
}