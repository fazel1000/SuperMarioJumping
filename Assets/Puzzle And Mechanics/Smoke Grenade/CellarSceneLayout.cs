using UnityEngine;

// Scene-owned references. The editor migration creates/saves these once; gameplay
// never re-creates or destroys the authored meshes, lights or colliders.
[DisallowMultipleComponent]
public sealed class CellarSceneLayout : MonoBehaviour
{
    public BoxCollider walkableFloor;
    public BoxCollider[] navigationBoxes;
    public Light[] bulbs;
    public AudioSource ambience;
    [HideInInspector] public int optimizationVersion;
}
