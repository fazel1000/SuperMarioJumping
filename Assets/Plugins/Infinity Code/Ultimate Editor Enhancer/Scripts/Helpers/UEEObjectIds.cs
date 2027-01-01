using System.Collections.Generic;
using UnityEngine;

namespace InfinityCode.UltimateEditorEnhancer
{
    public static class UEEObjectIds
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

        // JsonValue accepts signed Int64. Preserve all bits including the high bit.
        public static long Encode(UnityEngine.Object obj)
        {
#if UNITY_6000_7_OR_NEWER
            return unchecked((long)EntityId.ToULong(obj.GetEntityId()));
#else
            return obj.GetInstanceID();
#endif
        }

#if UNITY_EDITOR
        public static UnityEngine.Object Decode(long value)
        {
            if (value == 0) return null;
#if UNITY_6000_7_OR_NEWER
            return UnityEditor.EditorUtility.EntityIdToObject(EntityId.FromULong(unchecked((ulong)value)));
#else
            return UnityEditor.EditorUtility.InstanceIDToObject((int)value);
#endif
        }
#endif
    }
}
