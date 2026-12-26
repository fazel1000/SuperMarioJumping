using UnityEngine;

// Runtime facade over a saved, editable scene wardrobe. Only door animation and
// sound are transient; no mesh, obstacle, material or GameObject is created.
internal sealed class WardrobeModel
{
    internal readonly Transform root, left, right;
    internal readonly BoxCollider front;
    internal readonly AudioSource source;
    internal Vector3 At(float x,float y,float z) => root.TransformPoint(x,y,z);
    internal sealed class Kit
    {
        internal readonly AudioClip hinge = Resources.Load<AudioClip>("WardrobeHinge");
        internal readonly AudioClip latch = Resources.Load<AudioClip>("WardrobeLatch");
        internal readonly AudioClip breach = Resources.Load<AudioClip>("WardrobeBreach");
    }

    internal WardrobeModel(WardrobeSceneLayout saved)
    {
        root=saved.transform;
        left=saved.left;
        right=saved.right;
        front=saved.front;
        source=saved.source;
    }
    internal void Open(float fraction)
    {
        if(left)left.localRotation=Quaternion.Euler(0,-98*fraction,0);
        if(right)right.localRotation=Quaternion.Euler(0,94*fraction,0);
        if(front)front.enabled=fraction<.025f;
    }
    internal void Play(AudioClip clip,float gain,float pitch=1)
    {
        if(!source)return;
        source.pitch=pitch;
        if(clip) source.PlayOneShot(clip,gain);
    }
}
