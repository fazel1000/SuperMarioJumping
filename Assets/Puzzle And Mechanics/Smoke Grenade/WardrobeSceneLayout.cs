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

    void Awake()
    {
        // Absolute width keeps the gap at 1 cm even if the older editor tool was run.
        if(gameObject.scene.name!="Shrek Play Room")return;
        Fit(left);
        Fit(right);
    }
    static void Fit(Transform leaf)
    {
        if(!leaf)return;
        var scale=leaf.localScale;
        scale.x=.585f/.55f;
        leaf.localScale=scale;
    }
}
