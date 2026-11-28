# Filter by Example

Filter by Example lets you update storage filters in RimWorld 1.6 and 1.7 from items
already on the map.

## Use

1. Select one item, or multi-select several item stacks.
2. Choose **Allow by example** or **Disallow by example** on the selected
   item's command bar.
3. Click one storage target, or drag across several storage targets.

While dragging, RimWorld draws the selection boundary and the mod highlights
only storage filters that will actually change. Release to update every
highlighted target once. It deliberately omits RimWorld's area-cell number; the
affected highlights are the confirmation. A small empty click or drag up to
five cells wide and tall keeps the tool active so a near miss can be retried
without choosing the command again.

After a successful single-target click, the storage remains selected and its
Inspect tab opens. The Storage tab highlights the example item types. The
highlight clears when you change selection, close the Storage tab after viewing
it, or load a save.

Both actions have their own entries in RimWorld's normal Controls menu.
**Allow by example** defaults to **Q** and **Disallow by example** defaults to
**E**, keeping both actions under the left hand. Their letters appear in the
top-left of the command gizmos, and either binding can be changed through
RimWorld's ordinary controls.

If a shelf and a stockpile overlap, the mod presents a short chooser naming the
valid targets. It never guesses which filter you meant.

Only the selected items' exact `ThingDef` entries are changed. The operation
does not alter categories, hit-point or quality ranges, special filters, stuff,
ingredients, storage priority, or other unrelated allowances. Duplicate
selected item types and linked shelves sharing one settings object are applied
once. The mod skips a change if RimWorld would also change a linked hidden
filter entry, such as an unnatural corpse.

Commands only appear for actual, storable item examples. A clicked target must
expose a visible, mutable RimWorld storage filter and must belong to the player
or be factionless (as stockpile zones are).

## Requirements

- RimWorld 1.6 or 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- [SpineLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3778463813),
  version 1.2

The mod uses SpineLib only to install its Harmony patches. The mod has no
settings page because there is no persistent behavior to configure.

## Installation

Install Harmony and SpineLib, copy `FilterByExample` into RimWorld's `Mods`
folder, then enable Harmony, SpineLib, and Filter by Example in that order.

The mod stores no custom save data.

## Compatibility

Works with stockpiles, shelves, linked storage groups, and modded storage
that uses RimWorld's storage filters. If a filter can't accept an item type,
the mod skips that type and tells you.

Multiplayer is unsupported.

## License

Released under the [MIT License](LICENSE). Harmony and SpineLib are used under
their own licenses. Release packages include `LICENSE` alongside the runtime
files so the notice travels with every distributed copy.
