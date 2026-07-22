using Assets._Scripts.FFF.Core.MonoBehaviours;
using Assets._Scripts.FFF.Primitive.InteractSystem.DataObjects;
using Assets._Scripts.FFF.Primitive.InteractSystem.Managers;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.MonoBehaviours
{
    [AddComponentMenu("")]
    [ExecuteInEditMode]
    [DisallowMultipleComponent]
    public class Mono_Interact_Raycaster : MonoBehaviour
    {
        #region Statics
        private static Mono_Interact_Raycaster _instance;
        public static Mono_Interact_Raycaster Instance => _instance;
        #endregion

        #region Mono
        private void Awake()
        {
            try
            {
                if (_instance == null)
                {
                    _instance = this;
                    DontDestroyOnLoad(gameObject);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
            catch
            {
                //ignore
            }
        }
        private void OnEnable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += RemoveSelf;
#endif
        }
        private void Update()
        {
#if UNITY_EDITOR
            if (!UnityEditor.EditorApplication.isPlaying) return;
#endif
            if (!Manager_Interact.Enabled) return;
            if (Manager_Interact.Camera == null) return;
            if (Manager_Interact.RayDistance <= 0) return;



            var ray = Manager_Interact.Camera.ViewportPointToRay(Manager_Interact.CameraCenter);
            var isHit = Physics.Raycast(ray, out var hit, Manager_Interact.RayDistance, Manager_Interact.TargetLayer);
            var hitCollider = isHit ? hit.collider : null;
            var monoGameItem = isHit ? hitCollider.gameObject.GetComponent<Mono_Core_GameItem>() : null;
            var lastArgs = Manager_Interact.LastEnter;


            if (Manager_Interact.ShowRay || Manager_Interact.ShowHitPoint)
                ShowDebugLines(ray, hit);


            if (lastArgs == null)
            {
                if (monoGameItem == null) return;
                var newArgs = new InteractEventArgs
                {
                    Args = monoGameItem.Args,
                    RaycastHit = hit,
                    GameItem = monoGameItem.GetGameItem(),
                    Mono = monoGameItem
                };
                Manager_Interact.SetLastEnter(newArgs);
                Manager_Interact.RaiseOnEnter(newArgs);
                lastArgs = newArgs;
            }
            else
            {
                if (monoGameItem == null)
                {
                    Manager_Interact.SetLastEnter(null);
                    Manager_Interact.SetLastExit(lastArgs);
                    Manager_Interact.RaiseOnExit(lastArgs);
                }
                else
                {
                    if (lastArgs.GameItem != monoGameItem.GetGameItem() ||
                        lastArgs.Mono != monoGameItem)
                    {
                        Manager_Interact.SetLastEnter(null);
                        Manager_Interact.SetLastExit(lastArgs);
                        Manager_Interact.RaiseOnExit(lastArgs);
                        var newArgs = new InteractEventArgs
                        {
                            Args = monoGameItem.Args,
                            RaycastHit = hit,
                            GameItem = monoGameItem.GetGameItem(),
                            Mono = monoGameItem
                        };
                        Manager_Interact.SetLastEnter(newArgs);
                        Manager_Interact.RaiseOnEnter(newArgs);
                        lastArgs = newArgs;
                    }
                }
            }
        }
        #endregion

        #region Methods
        private void RemoveSelf()
        {
#if UNITY_EDITOR 
            UnityEditor.EditorApplication.delayCall -= RemoveSelf;
            if (!UnityEditor.EditorApplication.isPlaying)
            {
                DestroyImmediate(this);
            }
#endif
        }
        private void ShowDebugLines(Ray ray, RaycastHit hit)
        {
            if (Manager_Interact.ShowRay)
            {
                Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.green);
            }

            if (Manager_Interact.ShowHitPoint)
            {
                Debug.DrawRay(hit.point, Vector3.up * 0.5f, Color.blue);
                DrawCircleFacingCamera(hit.point, 0.5f, Color.blue, 32, 0, Manager_Interact.Camera);
            }
        }
        private void DrawCircleFacingCamera(Vector3 center, float radius, Color color, int segments, float duration, Camera cam)
        {
            var cameraRight = cam.transform.right;
            var cameraUp = cam.transform.up;

            var angleStep = 360.0f / segments;
            for (var i = 0; i < segments; i++)
            {
                var startAngle = angleStep * i;
                var endAngle = angleStep * (i + 1);

                var startPoint = center + (cameraRight * Mathf.Cos(Mathf.Deg2Rad * startAngle) + cameraUp * Mathf.Sin(Mathf.Deg2Rad * startAngle)) * radius;
                var endPoint = center + (cameraRight * Mathf.Cos(Mathf.Deg2Rad * endAngle) + cameraUp * Mathf.Sin(Mathf.Deg2Rad * endAngle)) * radius;

                Debug.DrawLine(startPoint, endPoint, color, duration);
            }
        }
        #endregion
    }
}
