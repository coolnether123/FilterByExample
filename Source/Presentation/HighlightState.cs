using System;
using System.Collections.Generic;
using FilterByExample.Domain;
using RimWorld;
using Verse;

namespace FilterByExample.Presentation
{
    internal static class HighlightState
    {
        private static readonly StorageHighlight<ThingDef> State = new StorageHighlight<ThingDef>();

        // The runtime fixture reads these properties to inspect the live highlight.
        public static ThingFilter TargetFilter
        {
            get
            {
                Update();
                return State.Filter as ThingFilter;
            }
        }

        public static IReadOnlyCollection<ThingDef> SelectedThingDefs => State.Definitions;

        internal static void Set(ThingFilter filter, object owner, IEnumerable<ThingDef> definitions)
        {
            State.Set(Current.Game, owner, filter, definitions);
        }

        internal static bool Matches(ThingFilter filter, ThingDef definition)
        {
            return filter != null && ReferenceEquals(TargetFilter, filter) &&
                State.Definitions.Contains(definition);
        }

        internal static void Update()
        {
            object owner = State.Owner;
            bool selected = owner != null &&
                Find.Selector?.SelectedObjectsListForReading.Contains(owner) == true;
            bool storageOpen = selected && Find.MainTabsRoot?.OpenTab == MainButtonDefOf.Inspect &&
                ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType == typeof(ITab_Storage);
            State.Observe(Current.Game, selected, storageOpen);
        }
    }
}
