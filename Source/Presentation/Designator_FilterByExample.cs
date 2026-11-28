using System;
using System.Collections.Generic;
using System.Linq;
using FilterByExample.Definitions;
using FilterByExample.Domain;
using FilterByExample.Runtime;
using RimWorld;
using UnityEngine;
using Verse;

namespace FilterByExample.Presentation
{
    /// <summary>
    /// Adapts the filtering workflow to RimWorld's rectangle designator, sharing
    /// one target-resolution path between drag previews and released mutations.
    /// </summary>
    internal sealed class Designator_FilterByExample : Designator
    {
        private static readonly FilterByExampleService<ThingDef> Service =
            new FilterByExampleService<ThingDef>();

        private readonly IReadOnlyList<ThingDef> definitions;
        private readonly ExampleFilterOperation operation;
        private readonly List<IntVec3> previewCells = new List<IntVec3>();
        private readonly HashSet<object> seenTargetIdentities =
            new HashSet<object>(ReferenceIdentityComparer.Instance);

        private readonly List<StorageFilterTarget> cellTargets = new List<StorageFilterTarget>();
        private readonly HashSet<StorageSettings> cellSettings =
            new HashSet<StorageSettings>(ReferenceIdentityComparer.Instance);

        private IntVec3 cachedMinimum = IntVec3.Invalid;
        private IntVec3 cachedMaximum = IntVec3.Invalid;
        private int cachedCellCount = -1;
        private float nextPreviewRefresh;

        protected override bool DoTooltip => true;

        public override DrawStyleCategoryDef DrawStyleCategory =>
            FilterByExampleDefOf.FilterByExample_AffectedStorageArea;

        public Designator_FilterByExample(
            IReadOnlyList<ThingDef> definitions,
            ExampleFilterOperation operation,
            string label,
            string description,
            Texture iconTexture,
            KeyBindingDef keyBinding)
        {
            this.definitions = definitions ?? Array.Empty<ThingDef>();
            this.operation = operation;
            defaultLabel = label;
            defaultDesc = description;
            icon = iconTexture;
            hotKey = keyBinding;
            Order = float.MaxValue;
            useMouseIcon = true;
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            soundSucceeded = SoundDefOf.Designate_ZoneAdd_Stockpile;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 cell)
        {
            return cell.InBounds(Map);
        }

        public override void DesignateSingleCell(IntVec3 cell)
        {
            ApplyCells(new[] { cell });
        }

        public override void DesignateMultiCell(IEnumerable<IntVec3> cells)
        {
            List<IntVec3> selectedCells = cells?.ToList() ??
                new List<IntVec3>();
            ApplyCells(selectedCells);
        }

        public override void RenderHighlight(List<IntVec3> dragCells)
        {
            RefreshPreview(dragCells);
            for (int index = 0; index < previewCells.Count; index++)
            {
                Graphics.DrawMesh(
                    MeshPool.plane10,
                    previewCells[index].ToVector3ShiftedWithAltitude(
                        AltitudeLayer.MetaOverlays.AltitudeFor()),
                    Quaternion.identity,
                    DesignatorUtility.DragHighlightCellMat,
                    0);
            }
        }

        public override void SelectedUpdate()
        {
            GenUI.RenderMouseoverBracket();
        }

        private void ApplyCells(IReadOnlyList<IntVec3> cells)
        {
            cachedCellCount = -1;
            previewCells.Clear();
            List<StorageFilterTarget> targets = ResolveTargets(
                cells,
                highlightCells: null);
            if (targets.Count == 0)
            {
                Messages.Message(
                    "FBE_NoValidTarget".Translate(),
                    MessageTypeDefOf.RejectInput,
                    historical: false);
                if (!IsSmallMiss(cells))
                {
                    Find.DesignatorManager.Deselect();
                }

                return;
            }

            bool canChange = targets.Any(CanChange);
            if (cells.Count == 1 && targets.Count > 1 && canChange)
            {
                OpenTargetChooser(targets.OrderBy(
                    target => target.Label, StringComparer.Ordinal).ToList());
                return;
            }

            ApplyTargets(
                targets,
                selectSingleTarget: cells.Count == 1);
            if (!canChange && !IsSmallMiss(cells))
            {
                Find.DesignatorManager.Deselect();
            }
        }

        private void OpenTargetChooser(
            IReadOnlyList<StorageFilterTarget> targets)
        {
            var options = new List<FloatMenuOption>(targets.Count);
            for (int index = 0; index < targets.Count; index++)
            {
                StorageFilterTarget target = targets[index];
                options.Add(new FloatMenuOption(
                    target.Label,
                    () => ApplyTargets(
                        new[] { target },
                        selectSingleTarget: true)));
            }

            Find.DesignatorManager.Deselect();
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ApplyTargets(
            IReadOnlyList<StorageFilterTarget> targets,
            bool selectSingleTarget)
        {
            FilterMutationResult result = Service.Apply(
                definitions,
                targets,
                operation);
            string message;
            if (!result.Changed)
            {
                message = "FBE_NoChange".Translate();
            }
            else
            {
                bool allow = operation == ExampleFilterOperation.Allow;
                string itemTypes = (result.ChangedItemTypeCount == 1
                    ? "FBE_OneItemType" : "FBE_ItemTypes")
                    .Translate(result.ChangedItemTypeCount);
                message = result.ChangedTargetCount == 1
                    ? (allow ? "FBE_AllowedResult" : "FBE_DisallowedResult")
                        .Translate(itemTypes.Named("ITEMS"), result.ChangedTargetLabel.Named("TARGET"))
                    : (allow ? "FBE_AllowedBatchResult" : "FBE_DisallowedBatchResult")
                        .Translate(itemTypes.Named("ITEMS"),
                            "FBE_StorageFilters".Translate(result.ChangedTargetCount).Named("TARGET"));
            }

            if (result.BlockedDefinitionCount > 0)
            {
                message += " " + (result.BlockedDefinitionCount == 1
                    ? "FBE_OneBlockedType" : "FBE_BlockedTypes")
                    .Translate(result.BlockedDefinitionCount);
            }

            if (result.LinkedDefinitionCount > 0)
            {
                message += " " + (result.LinkedDefinitionCount == 1
                    ? "FBE_OneLinkedType" : "FBE_LinkedTypes")
                    .Translate(result.LinkedDefinitionCount);
            }

            Messages.Message(message, result.Changed
                ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.RejectInput,
                historical: false);
            if (!result.Changed)
            {
                return;
            }

            Finalize(somethingSucceeded: true);
            if (selectSingleTarget && targets.Count == 1)
            {
                StorageFilterTarget target = targets[0];
                if (target.SelectableOwner != null)
                {
                    // The example item(s) remain selected while the gizmo is
                    // active. Replace that selection so a successful single
                    // click leaves exactly the storage target selected.
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(
                        target.SelectableOwner,
                        playSound: false);
                    HighlightState.Set(target.Filter, target.SelectableOwner, definitions);
                    Find.MainTabsRoot.SetCurrentTab(
                        MainButtonDefOf.Inspect,
                        playSound: false);
                }
            }

            Find.DesignatorManager.Deselect();
        }

        private void RefreshPreview(IReadOnlyList<IntVec3> cells)
        {
            GetBounds(cells, out IntVec3 minimum, out IntVec3 maximum);
            if (cells.Count == cachedCellCount &&
                minimum == cachedMinimum &&
                maximum == cachedMaximum &&
                Time.realtimeSinceStartup < nextPreviewRefresh)
            {
                // RimWorld redraws the same drag repeatedly; bounds plus count
                // identify its filled rectangle without rescanning every cell.
                return;
            }

            // A shelf can finish building or change its filter while the mouse is still.
            nextPreviewRefresh = Time.realtimeSinceStartup + 0.25f;
            cachedCellCount = cells.Count;
            cachedMinimum = minimum;
            cachedMaximum = maximum;
            previewCells.Clear();
            ResolveTargets(cells, previewCells);
        }

        private List<StorageFilterTarget> ResolveTargets(
            IReadOnlyList<IntVec3> cells,
            ICollection<IntVec3> highlightCells)
        {
            var targets = highlightCells == null ? new List<StorageFilterTarget>() : null;
            seenTargetIdentities.Clear();
            for (int cellIndex = 0; cellIndex < cells.Count; cellIndex++)
            {
                StorageTargetResolver.Resolve(cells[cellIndex], Map, cellTargets, cellSettings);
                foreach (StorageFilterTarget target in cellTargets)
                {
                    if (targets != null)
                    {
                        if (seenTargetIdentities.Add(target.Identity))
                        {
                            targets.Add(target);
                        }
                    }
                    else if (CanChange(target))
                    {
                        highlightCells.Add(cells[cellIndex]);
                        break;
                    }
                }
            }

            cellTargets.Clear();
            cellSettings.Clear();
            seenTargetIdentities.Clear();

            return targets;
        }

        private bool CanChange(StorageFilterTarget target)
        {
            for (int index = 0; index < definitions.Count; index++)
            {
                if (Service.CanApply(definitions[index], target, operation))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSmallMiss(IReadOnlyList<IntVec3> cells)
        {
            GetBounds(cells, out IntVec3 minimum, out IntVec3 maximum);
            int width = maximum.IsValid ? maximum.x - minimum.x + 1 : 0;
            int height = maximum.IsValid ? maximum.z - minimum.z + 1 : 0;
            return EmptyDragRetryPolicy.KeepActive(width, height);
        }

        private static void GetBounds(
            IReadOnlyList<IntVec3> cells,
            out IntVec3 minimum,
            out IntVec3 maximum)
        {
            minimum = IntVec3.Invalid;
            maximum = IntVec3.Invalid;
            for (int index = 0; index < cells.Count; index++)
            {
                IntVec3 cell = cells[index];
                if (!minimum.IsValid)
                {
                    minimum = cell;
                    maximum = cell;
                    continue;
                }

                minimum.x = Math.Min(minimum.x, cell.x);
                minimum.z = Math.Min(minimum.z, cell.z);
                maximum.x = Math.Max(maximum.x, cell.x);
                maximum.z = Math.Max(maximum.z, cell.z);
            }
        }
    }
}
