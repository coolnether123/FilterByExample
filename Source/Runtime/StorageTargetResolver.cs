using System;
using System.Collections.Generic;
using FilterByExample.Domain;
using RimWorld;
using Verse;

namespace FilterByExample.Runtime
{
    /// <summary>
    /// Discovers mutable storage through RimWorld's interface contract so zones,
    /// buildings, linked groups, and compatible modded storage use one path.
    /// </summary>
    internal static class StorageTargetResolver
    {
        internal static void Resolve(
            IntVec3 cell,
            Map map,
            List<StorageFilterTarget> targets,
            HashSet<StorageSettings> seenSettings)
        {
            targets.Clear();
            seenSettings.Clear();
            if (map == null || !cell.InBounds(map))
            {
                return;
            }

            List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
            for (int index = 0; index < things.Count; index++)
            {
                Thing thing = things[index];
                if (!thing.Spawned ||
                    thing is Blueprint ||
                    thing is Frame ||
                    thing.Faction != null && thing.Faction != Faction.OfPlayer)
                {
                    continue;
                }

                AddParent(VisibleTabParent(thing), null, thing, targets, seenSettings);
            }

            Zone zone = map.zoneManager.ZoneAt(cell);
            AddParent(
                zone as IStoreSettingsParent,
                zone?.label,
                zone,
                targets,
                seenSettings);
        }

        private static void AddParent(
            IStoreSettingsParent parent,
            string label,
            ISelectable selectableOwner,
            ICollection<StorageFilterTarget> targets,
            ISet<StorageSettings> seenSettings)
        {
            if (parent == null)
            {
                return;
            }

            try
            {
                if (!parent.StorageTabVisible)
                {
                    return;
                }

                StorageSettings settings = parent.GetStoreSettings();
                // Linked group members return the same settings instance; the
                // shared filter must appear as one target even across adapters.
                if (settings?.filter == null || !seenSettings.Add(settings))
                {
                    return;
                }

                targets.Add(new StorageFilterTarget(
                    settings,
                    parent.GetParentStoreSettings(),
                    label,
                    selectableOwner));
            }
            catch (Exception exception)
            {
                // Resolution also runs during hover previews. Log once per
                // incompatible implementation to avoid frame-by-frame spam.
                Log.WarningOnce(
                    "[Filter by Example] Ignored incompatible storage target " +
                    (label ?? selectableOwner.ToString()) + ": " + exception.Message,
                    parent.GetType().GetHashCode());
            }
        }

        private static IStoreSettingsParent VisibleTabParent(Thing thing)
        {
            // Match ITab_Storage: the building wins, otherwise the first
            // storage comp owns the tab, even when it marks the tab hidden.
            if (thing is IStoreSettingsParent parent)
            {
                return parent;
            }

            if (thing is ThingWithComps thingWithComps)
            {
                foreach (ThingComp comp in thingWithComps.AllComps)
                {
                    if (comp is IStoreSettingsParent storage)
                    {
                        return storage;
                    }
                }
            }

            return null;
        }
    }
}
