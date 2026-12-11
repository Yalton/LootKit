# LootKit (Godot C# addon)

Weighted drop tables for Godot 4 / C#: proportional selection, cheaper-is-commoner
cost weighting, a generic drop table, and the inventory-cap rule that decides
whether a pickup adds or swaps.

Dependency-free, and Godot-free in fact — nothing here has `using Godot`. Every
roll goes through an injected delegate, so a loot roll is deterministic for a
seeded generator and testable without one.

**Read this before you install it:** this module is smaller than "loot system"
suggests. It is the *primitives*, not a resolver. See **Scope** below.

## Files

| File | Role |
|------|------|
| `WeightedPick.cs` | `Index`, `IndexByInverseCost`, `Chance` — the selection maths. |
| `DropTable.cs` | `DropTable<T>` — a weighted table of anything, with inverse-cost bulk add. |
| `DropSpec.cs` | `DropSpec` — one resolved drop, before a position or owner is assigned. |
| `InventoryCapRule.cs` | Add-or-displace decision when the picker is full. |
| `KitLive.cs` | Prints the `[LootKit] live` marker once per process. |

No `Log.cs`: the only output is the one-time liveness marker.

## Scope

The source system's `LootResolver` had a `Resolve(source, killerRank, rng, cfg)`
that returned the drops for an enemy death, a scatter, or a kill confirm. **That
method is not here, and could not be.** It reads three of the game's registries,
a `BalanceConfig` resource with fourteen tuning fields, and three concrete
resource types to find a `Cost`. It is that game's loot *balance*, not a system.

What generalises is underneath it: the weighted picks, the inverse-cost curve,
the table, and the cap rule. Your resolver is thirty lines on top of these and is
the part that should be yours.

## Install

```bash
git submodule add git@repo.billbert.co:artifactory/LootKit.git addons/LootKit
```

Submodule only: do not copy or edit the kit's files. If you already committed the
folder inline, `git rm -r --cached addons/LootKit` first; `git submodule add`
refuses a path that is already in the index.

## Wiring

No autoload and no setup step. Build drop tables once and roll them with your
own random source:

```csharp
using Godot;
using LootKit;

public partial class LootDropper : Node
{
    private readonly RandomNumberGenerator _rng = new();
    private readonly DropTable<string> _items = new DropTable<string>()   // prints "[LootKit] live" once
        .Add("health_potion", weight: 10)
        .Add("rare_sword", weight: 1);

    public void OnEnemyKilled()
    {
        if (WeightedPick.Chance(percent: 30, _rng.RandiRange))
            GD.Print($"gold x{_rng.RandiRange(10, 25)}");
        else if (_items.TryRoll(_rng.RandiRange, out var item))
            GD.Print($"dropped {item}");
    }
}
```

Running the game prints `[LootKit] live` once, when the first `DropTable` is
created or `WeightedPick` or `InventoryCapRule` is first used. The kit has no
Godot dependency, so it writes the marker with `System.Console.WriteLine`, which
lands on the same stdout as `GD.Print`.

## API

```csharp
using LootKit;

// Rolls come from an injected randRange(minInclusive, maxInclusive).
var rng = new RandomNumberGenerator();
rng.Seed = seed;                                  // deterministic per round
Func<int, int, int> roll = rng.RandiRange;

// Build tables once from your own registries.
var modules = new DropTable<ModuleResource>()
    .AddByInverseCost(droppableModules, m => m.Cost);

// Roll a drop.
if (WeightedPick.Chance(percent: 30, roll))
    drops.Add(DropSpec.Quantity(DropKinds.Gold, roll(10, 25)));
else if (modules.TryRoll(roll, out var module))
    drops.Add(DropSpec.Item(DropKinds.Module, module!.Id));
```

`DropKind` is a caller-defined `int` — this module never interprets it. Keep the
values stable if they cross the wire.

Inventory cap, at the pickup site:

```csharp
var displaced = InventoryCapRule.ItemToDisplaceOnPickup(count, cap, activeId);
if (displaced is not null) Swap(displaced, pickedUp);
else if (InventoryCapRule.WouldBeNoOp(count, cap, activeId)) TellThePlayerWhy();
else Add(pickedUp);
```

## Design notes

**Zero weight means impossible, not unlikely.** `WeightedPick.Index` excludes
non-positive weights from the total entirely, which is how a designer reads a
zero in a balance table. `DropTable` keeps zero-weighted entries in the list so
you can disable one without rebuilding.

**The inverse-cost curve is `(maxCost - cost) + 1`.** The `+ 1` matters: a plain
inverse makes the most expensive entry *impossible* rather than rare, and the
most expensive item is usually the one you most want players to occasionally see.

**Rolls are requested once, over `1..total`.** So a seeded generator advances
predictably and a replay reproduces the same loot.

**`Chance(100, …)` never consumes a roll**, and neither does `Chance(0, …)`. The
demo asserts this by passing a delegate that throws — a certainty that still
burned a roll would desync a seeded sequence.

**The cap rule swaps rather than refuses.** The source refused the grant at the
cap and left the item in the world, so interacting with it was a permanent silent
no-op — and the re-bump loop that produced was reported in playtest as an
"interact prompt fading in and out". `WouldBeNoOp` exists so the remaining
refusal case can be surfaced instead of repeating that.

## Porting caveats

Coupling-cut of `sundering/Scripts/Gameplay/Loot/`. Substantially reduced.

- **`LootResolver.Resolve`, `DroppableModules`, `DroppableFrames`, `PickGear`,
  `PerkIds` and `ComputeKillerRank` were left behind.** Between them they name
  `ModuleRegistry`, `FrameRegistry`, `PerkRegistry`, `GameManager`,
  `BalanceConfig`, `GunModuleResource`, `ChannelerFrame`, `PerkResource` and
  `PerkRarity`. Only the private helpers `PickWeighted` and
  `WeightedByInverseCost` were portable, and those are now `WeightedPick`.
- **`DropKind` enum → caller-defined `int`.** The source's seven kinds (Gold,
  Frame, Module, Perk, GrenadeAmmo, Health, Reload) are that game's vocabulary.
- **`DropSpec.GoldAmount` → `Amount`.** The original name was already wrong in
  its own codebase: the field doubled as the quantity for grenade ammo and
  healing, which its comment had to explain twice.
- **`FramePickupCore.FrameToDisplaceOnPickup` → `InventoryCapRule`.** Same logic,
  generalised off "frame", plus `WouldBeNoOp`.
- **The `rng` parameter became a `Func<int, int, int>`.** The source took Godot's
  `RandomNumberGenerator` directly. The delegate keeps the module Godot-free and
  lets a test script exact rolls — which is how all 34 assertions here are exact
  rather than statistical.

**Watch for:** the source carried a hard-won invariant that "unbuyable ⇒
undropable" — its shop and drop pools had drifted, and modules the shop refused
were still falling out of the world. That invariant lives in the pool-building
code, which is yours now. Build your drop table from the same predicate your shop
uses, and keep them in one place.

## Provenance

Extracted from `sundering/Scripts/Gameplay/Loot/` — `LootResolver.cs` (private
helpers only), `DropTypes.cs` and `FramePickupCore.cs`. The catalog rated this
row as nearly clean on the strength of a single `GameManager` reference; the real
coupling was nine host types, found by building it standalone. That is the third
time in this wave a name grep undercounted, and it is why the build is the
detector of record.
