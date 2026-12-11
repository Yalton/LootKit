#nullable enable
namespace LootKit;

/// <summary>
/// What a pickup should do when the picker's inventory is already full.
/// </summary>
/// <remarks>
/// This exists because of a specific bug worth not repeating. The source system refused the
/// grant outright at the cap and left the item in the world, which made interacting with it a
/// permanent silent no-op — and the re-bump loop that produced showed up in playtest as an
/// "interact prompt fading in and out". Displacing the active item instead turns a dead
/// pickup into a swap.
/// </remarks>
public static class InventoryCapRule
{
    // The first use of any kit type prints the liveness marker.
    static InventoryCapRule() => KitLive.Announce();

    /// <summary>
    /// Which item id a pickup should displace, or null to add without displacing.
    /// </summary>
    /// <param name="inventoryCount">How many items the picker currently holds.</param>
    /// <param name="inventoryCap">The maximum they may hold.</param>
    /// <param name="activeItemId">
    /// The item they have equipped or selected — the one a swap should replace.
    /// </param>
    /// <returns>
    /// Null below the cap: there is room, so just add. At or over the cap: the active id, to
    /// be swapped out. Null again if there is no active id at the cap — there is nothing to
    /// pick, and swapping into an inconsistent inventory is worse than refusing.
    /// </returns>
    public static string? ItemToDisplaceOnPickup(int inventoryCount, int inventoryCap, string? activeItemId)
    {
        if (inventoryCount < inventoryCap) return null;
        if (string.IsNullOrEmpty(activeItemId)) return null;
        return activeItemId;
    }

    /// <summary>True when a pickup at this cap would be a silent no-op — nothing to add to,
    /// and nothing to displace. Surface it to the player rather than leaving the item
    /// re-triggering in the world.</summary>
    public static bool WouldBeNoOp(int inventoryCount, int inventoryCap, string? activeItemId) =>
        inventoryCount >= inventoryCap && string.IsNullOrEmpty(activeItemId);
}