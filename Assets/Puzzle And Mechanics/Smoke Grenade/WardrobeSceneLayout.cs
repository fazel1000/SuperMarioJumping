using UnityEngine;

// Editable hierarchy + serialized bindings; repositioning a wardrobe moves its
// doors, collision, obstruction, sound and interaction together.
[DisallowMultipleComponent]
public sealed class WardrobeSceneLayout : MonoBehaviour
{
    public Transform left;
    public Transform right;
    public BoxCollider front;
    public AudioSource source;
}
