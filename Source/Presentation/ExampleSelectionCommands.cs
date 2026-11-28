using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using FilterByExample.Definitions;
using FilterByExample.Domain;
using RimWorld;
using Verse;

namespace FilterByExample.Presentation
{
    /// <summary>
    /// Converts the current item selection into one pair of designators, keeping
    /// selection ownership and validation out of the Harmony patch.
    /// </summary>
    internal static class ExampleSelectionCommands
    {
        private sealed class SelectionCommands
        {
            internal readonly List<object> Selection = new List<object>();
            internal Thing Source;
            internal Gizmo[] Gizmos = Array.Empty<Gizmo>();
        }

        private static readonly ConditionalWeakTable<Selector, SelectionCommands> Cache =
            new ConditionalWeakTable<Selector, SelectionCommands>();

        internal static IReadOnlyList<Gizmo> For(Thing source)
        {
            Selector selector = Find.Selector;
            if (source?.def.category != ThingCategory.Item || selector == null)
            {
                return Array.Empty<Gizmo>();
            }

            SelectionCommands commands = Cache.GetValue(selector, _ => new SelectionCommands());
            List<object> selection = selector.SelectedObjectsListForReading;
            if (!SameSelection(selection, commands.Selection))
            {
                List<ThingDef> definitions = SelectedDefinitions(selector, out Thing first);
                commands.Selection.Clear();
                commands.Selection.AddRange(selection);
                commands.Source = first;
                commands.Gizmos = definitions.Count == 0 ? Array.Empty<Gizmo>() : new Gizmo[]
                {
                    CreateDesignator(definitions, ExampleFilterOperation.Allow),
                    CreateDesignator(definitions, ExampleFilterOperation.Disallow)
                };
            }

            return ReferenceEquals(source, commands.Source)
                ? commands.Gizmos : Array.Empty<Gizmo>();
        }

        private static bool SameSelection(List<object> current, List<object> cached)
        {
            if (current.Count != cached.Count)
            {
                return false;
            }

            for (int index = 0; index < current.Count; index++)
            {
                if (!ReferenceEquals(current[index], cached[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static Designator_FilterByExample CreateDesignator(
            IReadOnlyList<ThingDef> definitions,
            ExampleFilterOperation operation)
        {
            bool allow = operation == ExampleFilterOperation.Allow;
            return new Designator_FilterByExample(
                definitions,
                operation,
                (allow ? "FBE_AllowCommand" : "FBE_DisallowCommand")
                    .Translate(),
                (allow ? "FBE_AllowDescription" : "FBE_DisallowDescription")
                    .Translate(definitions.Count),
                allow ? TexCommand.ForbidOff : TexCommand.ForbidOn,
                allow
                    ? FilterByExampleDefOf.FilterByExample_Allow
                    : FilterByExampleDefOf.FilterByExample_Disallow);
        }

        private static List<ThingDef> SelectedDefinitions(Selector selector, out Thing first)
        {
            first = null;
            var definitions = new List<ThingDef>();
            var seen = new HashSet<ThingDef>();
            foreach (object selected in selector.SelectedObjectsListForReading)
            {
                if (!(selected is Thing thing) ||
                    thing.def.category != ThingCategory.Item)
                {
                    continue;
                }

                Thing actualThing = thing.GetInnerIfMinified();
                ThingDef definition = actualThing?.def;
                if (definition == null ||
                    !definition.EverStorable(willMinifyIfPossible: true))
                {
                    continue;
                }

                if (first == null)
                {
                    first = thing;
                }

                if (seen.Add(definition))
                {
                    definitions.Add(definition);
                }
            }

            return definitions;
        }
    }
}
