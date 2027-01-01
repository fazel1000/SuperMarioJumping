/*           INFINITY CODE          */
/*     https://infinity-code.com    */

using System.Reflection;
using UnityEngine;

namespace InfinityCode.UltimateEditorEnhancer.UnityTypes
{
    public static class EventRef
    {
        // EditorApplication.update runs outside OnGUI, where Event.current can be null.
        // The IMGUI module owns the backing field in Unity 6.7.
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly FieldInfo CurrentField =
            typeof(GUIUtility).Assembly.GetType("UnityEngine.EventIMGUIBindings")?.GetField("s_Current", Flags)
            ?? typeof(Event).GetField("s_Current", Flags);

        public static Event s_Current => CurrentField?.GetValue(null) as Event ?? Event.current;
    }
}
