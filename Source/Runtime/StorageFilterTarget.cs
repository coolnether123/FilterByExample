using FilterByExample.Domain;
using RimWorld;
using Verse;

namespace FilterByExample.Runtime
{
    /// <summary>
    /// Adapts one real StorageSettings instance to the domain mutation boundary
    /// while retaining RimWorld's parent-filter restrictions for additions.
    /// </summary>
    internal sealed class StorageFilterTarget :
        IExampleFilterTarget<ThingDef>
    {
        private readonly StorageSettings settings;
        private readonly StorageSettings parentSettings;

        internal StorageFilterTarget(
            StorageSettings settings,
            StorageSettings parentSettings,
            string label)
            : this(settings, parentSettings, label, null)
        {
        }

        internal StorageFilterTarget(
            StorageSettings settings,
            StorageSettings parentSettings,
            string label,
            ISelectable selectableOwner)
        {
            this.settings = settings;
            this.parentSettings = parentSettings;
            this.selectableOwner = selectableOwner;
            labelOverride = label;
        }

        private readonly ISelectable selectableOwner;

        public object Identity => settings;

        private readonly string labelOverride;

        public string Label
        {
            get
            {
                if (labelOverride != null)
                {
                    return labelOverride;
                }

                if (selectableOwner is Thing thing)
                {
                    return thing is IStorageGroupMember member && member.Group != null
                        ? member.Group.RenamableLabel.CapitalizeFirst() + " (" + thing.LabelShortCap + ")"
                        : thing.LabelShortCap.ToString();
                }

                return string.Empty;
            }
        }

        public ThingFilter Filter => settings.filter;

        public ISelectable SelectableOwner => selectableOwner;

        public bool Allows(ThingDef definition)
        {
            return definition != null && settings.filter.Allows(definition);
        }

        public bool CanAllow(ThingDef definition)
        {
            return definition != null &&
                (parentSettings == null ||
                    parentSettings.AllowedToAccept(definition));
        }

        public bool CanChangeExactly(ThingDef definition, bool allow)
        {
            // Vanilla recursively changes virtual definitions, including Anomaly's
            // hidden unnatural corpse. Skip any write that would change one.
            foreach (ThingDef virtualDefinition in definition.virtualDefs)
            {
                if (Allows(virtualDefinition) != allow)
                {
                    return false;
                }
            }

            return true;
        }

        public void SetAllow(ThingDef definition, bool allow)
        {
            settings.filter.SetAllow(definition, allow);
        }
    }
}
