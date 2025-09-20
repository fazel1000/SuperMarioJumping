using System;
using Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Managers
{
    internal static class Manager_Interact
    {
        #region Statics
        public static Camera Camera { get; private set; }
        public static Vector2 CameraCenter { get; private set; } = new(0.5f, 0.5f);
        public static LayerMask TargetLayer { get; private set; }
        public static float RayDistance { get; private set; } = 10.0f;
        public static bool ShowRay { get; private set; }
        public static bool ShowHitPoint { get; private set; }
        public static bool Enabled { get; private set; }


        public static InteractEventArgs LastEnter { get; private set; }
        public static InteractEventArgs LastExit { get; private set; }
        #endregion

        #region Methods
        public static void Init(
            Camera camera,
            Vector2 cameraCenter,
            LayerMask targetLayer,
            float rayDistance,
            bool showRay,
            bool showHitPoint)
        {
            Camera = camera;
            CameraCenter = cameraCenter;
            TargetLayer = targetLayer;
            RayDistance = rayDistance;
            ShowRay = showRay;
            ShowHitPoint = showHitPoint;
        }

        public static void SetEnable(bool enable)
        {
            Enabled = enable;
        }
        public static void SetLastEnter(InteractEventArgs arg)
        {
            if (LastEnter != null && LastEnter.Mono != null)
                LastEnter.Mono.OnKill -= Mono_OnKill;
            LastEnter = arg;
            if (LastEnter != null && LastEnter.Mono != null)
                LastEnter.Mono.OnKill += Mono_OnKill;
        }

        private static void Mono_OnKill(GameObject go)
        {
            if (LastEnter.Mono.gameObject == go)
            {
                LastEnter.Mono.OnKill -= Mono_OnKill;
                RaiseOnExit(LastEnter);
            }
        }

        public static void SetLastExit(InteractEventArgs arg)
        {
            LastExit = arg;
        }
        public static GameObject GetGameObjectEnter()
        {
            return LastEnter?.RaycastHit.collider?.gameObject;
        }
        public static GameObject GetGameObjectExit()
        {
            return LastExit?.RaycastHit.collider?.gameObject;
        }
        public static string GetTextEnter(GameObject goSource)
        {
            if (LastEnter == null) return string.Empty;
            if (LastEnter.Mono == null) return string.Empty;
            return LastEnter.Mono.GetInteractText(goSource);
        }
        #endregion

        #region Events
        #region OnEnter
        public static event Action<InteractEventArgs> OnEnter;
        public static void RaiseOnEnter(InteractEventArgs arg)
        {
            if (ApplicationManager.IsExiting) return;
            if (!Enabled) return;
            OnEnter?.Invoke(arg);
        }
        #endregion
        #region OnExit
        public static event Action<InteractEventArgs> OnExit;
        public static void RaiseOnExit(InteractEventArgs arg)
        {
            if (ApplicationManager.IsExiting) return;
            if (!Enabled) return;
            OnExit?.Invoke(arg);
        }
        #endregion 
        #region OnInteract
        public static event Action<InteractEventArgs> OnInteract;
        public static void RaiseOnInteract(InteractEventArgs arg)
        {
            if (ApplicationManager.IsExiting) return;
            if (!Enabled) return;
            OnInteract?.Invoke(arg);
        }
        #endregion 
        #endregion
    }
}
