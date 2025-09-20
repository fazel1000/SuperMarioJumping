using Assets._Scripts.FFF.Primitive.InteractSystem.MonoBehaviours;
using UnityEngine;

namespace Assets._Scripts.FFF.Primitive.InteractSystem.Managers
{
    public static class Initializer_Interact
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            var appManager = new GameObject("Manager Interact System");
            appManager.AddComponent<Mono_Interact_Raycaster>();
        }
    }
}
