using System;
using System.Collections.Generic;

namespace FilterByExample.Domain
{
    /// <summary>
    /// Applies exact-definition filter changes through a game-neutral boundary,
    /// keeping mutation rules deterministic and independently testable.
    /// </summary>
    public sealed class FilterByExampleService<TDefinition>
    {
        private readonly IEqualityComparer<TDefinition> definitionComparer;

        public FilterByExampleService(
            IEqualityComparer<TDefinition> definitionComparer = null)
        {
            this.definitionComparer = definitionComparer ??
                EqualityComparer<TDefinition>.Default;
        }

        public bool CanApply(
            IEnumerable<TDefinition> examples,
            IEnumerable<IExampleFilterTarget<TDefinition>> targets,
            ExampleFilterOperation operation)
        {
            List<TDefinition> definitions = UniqueDefinitions(examples);
            foreach (IExampleFilterTarget<TDefinition> target in
                UniqueTargets(targets))
            {
                for (int index = 0; index < definitions.Count; index++)
                {
                    if (CanApply(definitions[index], target, operation))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool CanApply(
            TDefinition definition,
            IExampleFilterTarget<TDefinition> target,
            ExampleFilterOperation operation)
        {
            if (ReferenceEquals(definition, null) || target == null)
            {
                return false;
            }

            bool allow = operation == ExampleFilterOperation.Allow;
            return target.Allows(definition) != allow &&
                (!allow || target.CanAllow(definition)) &&
                target.CanChangeExactly(definition, allow);
        }

        public FilterMutationResult Apply(
            IEnumerable<TDefinition> examples,
            IEnumerable<IExampleFilterTarget<TDefinition>> targets,
            ExampleFilterOperation operation)
        {
            List<TDefinition> definitions = UniqueDefinitions(examples);
            List<IExampleFilterTarget<TDefinition>> uniqueTargets =
                UniqueTargets(targets);
            bool allow = operation == ExampleFilterOperation.Allow;
            int changedTargets = 0;
            string changedTargetLabel = null;
            var linkedTypes = new HashSet<TDefinition>(definitionComparer);
            int changedDefinitions = 0;
            var changedTypes = new HashSet<TDefinition>(definitionComparer);
            var blockedTypes = new HashSet<TDefinition>(definitionComparer);

            for (int targetIndex = 0;
                targetIndex < uniqueTargets.Count;
                targetIndex++)
            {
                IExampleFilterTarget<TDefinition> target =
                    uniqueTargets[targetIndex];
                bool targetChanged = false;
                for (int definitionIndex = 0;
                    definitionIndex < definitions.Count;
                    definitionIndex++)
                {
                    TDefinition definition = definitions[definitionIndex];
                    if (target.Allows(definition) == allow)
                    {
                        continue;
                    }

                    if (allow && !target.CanAllow(definition))
                    {
                        // Disallow remains valid even when a parent filter would
                        // reject adding the same definition.
                        blockedTypes.Add(definition);
                        continue;
                    }

                    if (!target.CanChangeExactly(definition, allow))
                    {
                        linkedTypes.Add(definition);
                        continue;
                    }

                    target.SetAllow(definition, allow);
                    changedDefinitions++;
                    changedTypes.Add(definition);
                    targetChanged = true;
                }

                if (targetChanged)
                {
                    changedTargets++;
                    changedTargetLabel = changedTargets == 1 ? target.Label : null;
                }
            }

            return new FilterMutationResult(
                definitions.Count,
                uniqueTargets.Count,
                changedTargets,
                changedDefinitions,
                blockedTypes.Count,
                changedTypes.Count,
                changedTargetLabel,
                linkedTypes.Count);
        }

        private List<TDefinition> UniqueDefinitions(
            IEnumerable<TDefinition> examples)
        {
            var result = new List<TDefinition>();
            var seen = new HashSet<TDefinition>(definitionComparer);
            if (examples == null)
            {
                return result;
            }

            foreach (TDefinition definition in examples)
            {
                if (!ReferenceEquals(definition, null) && seen.Add(definition))
                {
                    result.Add(definition);
                }
            }

            return result;
        }

        private static List<IExampleFilterTarget<TDefinition>> UniqueTargets(
            IEnumerable<IExampleFilterTarget<TDefinition>> targets)
        {
            var result = new List<IExampleFilterTarget<TDefinition>>();
            var seen = new HashSet<object>(ReferenceIdentityComparer.Instance);
            if (targets == null)
            {
                return result;
            }

            foreach (IExampleFilterTarget<TDefinition> target in targets)
            {
                object identity = target?.Identity;
                // Linked storage may expose several adapters for one settings
                // object; mutating that shared object more than once is noisy.
                if (identity != null && seen.Add(identity))
                {
                    result.Add(target);
                }
            }

            return result;
        }

    }
}
