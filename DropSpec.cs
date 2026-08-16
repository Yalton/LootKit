namespace LootKit;

/// <summary>
/// One resolved drop, before a world position or owner is assigned. Pure data with no
/// scene-tree dependency, so a loot roll is testable headless.
/// </summary>
/// <param name="Kind">
/// Caller-defined drop category. Keep the values stable if they cross the wire — this module
/// never interprets them.
/// </param>
/// <param name="Id">Registry id for a specific item, or empty for a quantity-only drop.</param>
/// <param name="Amount">
/// Quantity for currency, ammo, or healing. Zero for a drop identified purely by
/// <paramref name="Id"/>.
/// </param>
public readonly record struct DropSpec(int Kind, string Id, int Amount)
{
    /// <summary>A quantity-only drop: currency, ammo, health.</summary>
    public static DropSpec Quantity(int kind, int amount) => new(kind, string.Empty, amount);

    /// <summary>A specific item drawn from a registry.</summary>
    public static DropSpec Item(int kind, string id) => new(kind, id, 0);

    /// <summary>A drop that is only its kind — an instant effect with nothing to carry.</summary>
    public static DropSpec Flag(int kind) => new(kind, string.Empty, 0);

    public bool IsItem => !string.IsNullOrEmpty(Id);
}
