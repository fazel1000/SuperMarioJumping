/*           INFINITY CODE          */
/*     https://infinity-code.com    */

using System.Linq;
using UnityEditor;
using UnityEngine;

namespace InfinityCode.UltimateEditorEnhancer
{
    public class HierarchyItem
    {
        public int id;
        public Rect rect;
        public GameObject gameObject;
        public Object target;
        public bool hovered;
        public bool selected;

#if UNITY_6000_7_OR_NEWER
        public void Set(EntityId id, Rect rect)
        {
            this.id = UEEObjectIds.Key(id);
            this.rect = rect;
            target = EditorUtility.EntityIdToObject(id);
#else
        public void Set(int id, Rect rect)
        {
            this.id = id;
            this.rect = rect;

            target = EditorUtility.InstanceIDToObject(id);
#endif
            gameObject = target as GameObject;

            Vector2 p = Event.current.mousePosition;
            hovered = p.x >= 0 && p.x <= rect.xMax + 16 && p.y >= rect.y && p.y < rect.yMax;

#if UNITY_6000_7_OR_NEWER
            selected = target != null && Selection.Contains(target);
#else
            selected = Selection.instanceIDs.Contains(id);
#endif
        }
    }
}