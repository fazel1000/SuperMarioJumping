/*           INFINITY CODE          */
/*     https://infinity-code.com    */

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

#if UNITY_6000_7_OR_NEWER
using SelectionObjectId = UnityEngine.EntityId;
#else
using SelectionObjectId = System.Int32;
#endif

namespace InfinityCode.UltimateEditorEnhancer.Behaviors
{
    [InitializeOnLoad]
    public static class SelectionHistory
    {
        private const int MaxRecords = 30;

        private static List<SelectionRecord> _records;
        private static int index = -1;
        private static bool ignoreNextAdd = false;

        public static List<SelectionRecord> records
        {
            get { return _records; }
        }

        public static int activeIndex
        {
            get { return index; }
        }

        private static SelectionObjectId[] SelectedIds
        {
#if UNITY_6000_7_OR_NEWER
            get => Selection.entityIds;
            set => Selection.entityIds = value;
#else
            get => Selection.instanceIDs;
            set => Selection.instanceIDs = value;
#endif
        }

        static SelectionHistory()
        {
            Selection.selectionChanged += SelectionChanged;

            KeyManager.KeyBinding prevBinding = KeyManager.AddBinding();
            prevBinding.OnValidate += ValidatePrev;
            prevBinding.OnPress += Prev;

            KeyManager.KeyBinding nextBinding = KeyManager.AddBinding();
            nextBinding.OnValidate += ValidateNext;
            nextBinding.OnPress += Next;

            _records = new List<SelectionRecord>();
            var initialSelection = SelectedIds;
            if (initialSelection.Length > 0) Add(initialSelection);
        }

        public static void Add(params SelectionObjectId[] ids)
        {
            if (ignoreNextAdd)
            {
                ignoreNextAdd = false;
                return;
            }

            while (_records.Count > index + 1)
            {
                _records.RemoveAt(_records.Count - 1);
            }

            while (_records.Count > MaxRecords - 1)
            {
                _records.RemoveAt(_records.Count - 1);
            }

            SelectionRecord r = new SelectionRecord();
            r.ids = ids;
            r.names = ids.Select(id =>
            {
#if UNITY_6000_7_OR_NEWER
                Object obj = EditorUtility.EntityIdToObject(id);
#else
                Object obj = EditorUtility.InstanceIDToObject(id);
#endif
                return obj != null ? obj.name : null;
            }).ToArray();
            _records.Add(r);

            index = _records.Count - 1;
        }

        public static void Clear()
        {
            _records.Clear();
        }

        public static void Next()
        {
            if (_records.Count == 0 || index >= _records.Count - 1) return;

            index++;
            ignoreNextAdd = true;

            SelectedIds = _records[index].ids;

            Event.current.Use();
        }

        public static void Prev()
        {
            if (_records.Count == 0 || index <= 0) return;

            index--;
            ignoreNextAdd = true;

            SelectedIds = _records[index].ids;

            Event.current.Use();
        }

        private static void SelectionChanged()
        {
            if (Prefs.selectionHistory) Add(SelectedIds);
        }

        public static void SetIndex(int newIndex)
        {
            if (newIndex < 0 || newIndex >= records.Count) return;

            ignoreNextAdd = true;

            index = newIndex;
            SelectedIds = _records[index].ids;
        }

        private static bool ValidateNext()
        {
            if (!Prefs.selectionHistory) return false;
            if (Event.current.modifiers != Prefs.selectionHistoryModifiers) return false;
            return Event.current.keyCode == Prefs.selectionHistoryNextKeyCode;
        }

        private static bool ValidatePrev()
        {
            if (!Prefs.selectionHistory) return false;
            if (Event.current.modifiers != Prefs.selectionHistoryModifiers) return false;
            return Event.current.keyCode == Prefs.selectionHistoryPrevKeyCode;
        }

        public class SelectionRecord
        {
            public SelectionObjectId[] ids;
            public string[] names;

            public string GetShortNames()
            {
                if (names == null || names.Length == 0) return string.Empty;
                if (names.Length == 1) return names[0];
                if (names.Length == 2) return names[0] + " + " + names[1];
                return names[0] + " + (" + (names.Length - 1) + " GameObjects)";
            }
        }
    }
}