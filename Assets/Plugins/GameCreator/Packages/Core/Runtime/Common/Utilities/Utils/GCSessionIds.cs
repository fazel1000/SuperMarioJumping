using System.Collections.Generic;
using UnityEngine;

namespace GameCreator.Runtime.Common
{
    public static class GCSessionIds
    {
#if UNITY_6000_7_OR_NEWER
        // Keep legacy int-facing APIs without truncating or hashing 64-bit identities.
        // Valid for this scripting domain only. Never persist these keys.
        private static readonly Dictionary<EntityId, int> Keys = new Dictionary<EntityId, int>();

        public static int Key(EntityId id)
        {
            if (id == EntityId.None) return 0;
            lock (Keys)
            {
                if (Keys.TryGetValue(id, out int existing)) return existing;
                int next = checked(Keys.Count + 1);
                Keys.Add(id, next);
                return next;
            }
        }
#endif

        public static int Key(UnityEngine.Object obj)
        {
#if UNITY_6000_7_OR_NEWER
            return Key(obj.GetEntityId());
#else
            return obj.GetInstanceID();
#endif
        }
    }
}
