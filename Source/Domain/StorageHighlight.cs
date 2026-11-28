using System;
using System.Collections.Generic;

namespace FilterByExample.Domain
{
    internal sealed class StorageHighlight<TDefinition>
    {
        private WeakReference<object> game;
        private WeakReference<object> owner;
        private WeakReference<object> filter;
        private bool storageOpened;

        internal HashSet<TDefinition> Definitions { get; } = new HashSet<TDefinition>();
        internal object Owner => Read(owner);
        internal object Filter => Read(filter);

        internal void Set(object currentGame, object targetOwner, object targetFilter,
            IEnumerable<TDefinition> definitions)
        {
            game = new WeakReference<object>(currentGame);
            owner = new WeakReference<object>(targetOwner);
            filter = new WeakReference<object>(targetFilter);
            Definitions.Clear();
            Definitions.UnionWith(definitions);
            storageOpened = false;
        }

        internal void Observe(object currentGame, bool ownerSelected, bool storageOpen)
        {
            if (owner == null)
            {
                return;
            }

            if (!ReferenceEquals(Read(game), currentGame) || currentGame == null ||
                !ownerSelected || Filter == null || (storageOpened && !storageOpen))
            {
                game = null;
                owner = null;
                filter = null;
                Definitions.Clear();
                storageOpened = false;
                return;
            }

            storageOpened = storageOpen;
        }

        private static object Read(WeakReference<object> reference)
        {
            return reference != null && reference.TryGetTarget(out object target) ? target : null;
        }
    }
}
