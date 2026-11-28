# Compatibility

## Compatibility model

Filter by Example depends on behavior, not package IDs. A target is supported
on RimWorld 1.6 or 1.7 when its zone, thing, or thing comp implements RimWorld's
`IStoreSettingsParent`, returns a non-null `StorageSettings.filter`, and exposes
the storage tab. No storage mod is patched directly and no reflection is used.

| Target type | Expected behavior | Basis |
| --- | --- | --- |
| Vanilla stockpile zone | Supported | Zone implements `IStoreSettingsParent` |
| Vanilla shelf/storage building | Supported | Building implements `IStoreSettingsParent` |
| Linked shelves/storage groups | Supported | Members return shared group settings; identity deduplication prevents repeat writes |
| Multi-cell storage building | Supported | Every occupied cell resolves the same settings identity |
| Storage implemented by a `ThingComp` | Supported | Resolver inspects all comps implementing `IStoreSettingsParent` |
| Locked/fixed parent filter | Safe partial support | Parent-ineligible definitions are skipped on allow; disallow remains valid |
| Overlapping shelf and stockpile | Supported | Explicit target chooser; no implicit precedence |
| LWM's Deep Storage family | Contract-compatible when the build preserves `IStoreSettingsParent` | Uses vanilla storage settings rather than a package-specific API |
| Adaptive Storage Framework | Contract-compatible for storage exposing the vanilla parent/settings contract | No dependency or reflective coupling |
| RimFridge storage | Contract-compatible when exposed through vanilla storage settings | No definition whitelist |
| Multiplayer | Unsupported | Storage edits use a local designator with no synchronization |

The three named storage frameworks are investigated compatibility targets, not
hard dependencies. Future releases that stop exposing vanilla storage settings
would require a small adapter at `StorageTargetResolver`, leaving the mutation
service unchanged.

## Dependencies

The mod requires Harmony and SpineLib 1.2. SpineLib negotiates only
`HarmonyPatching`; no optional Spine settings or save-data facilities are used.
Harmony appends commands through `Thing.GetGizmos` and draws the temporary
row highlight through `Listing_TreeThingFilter.DoThingDef`.

The two targeting commands use ordinary RimWorld `KeyBindingDef` entries and
`Command.hotKey`. Their declared defaults are `Q` (allow) and `E`
(disallow), so those defaults can appear in RimWorld's normal key-binding
conflict list with other commands. Player assignments use RimWorld's normal
conflict handling and are active only while the corresponding item-selection
gizmo is present; the mod does not use global key polling.
