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

    [Header("Cellar haunting")]
    [Range(0f, 1f)] public float hauntingVolume = .62f;
    [Min(1f)] public float minimumSilence = 8f;
    [Min(1f)] public float maximumSilence = 19f;

    AudioSource ghost;
    AudioClip[] clips;
    int last = -1;
    bool inside, playing, paused;
    float wait, gain;
    readonly System.Random rng = new System.Random();
    float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());

    internal void TickHaunting(bool present, Vector3 feet)
    {
        if (!present || !isActiveAndEnabled || hauntingVolume <= 0f)
        {
            StopHaunting();
            return;
        }
        if (Time.timeScale <= 0f || AudioListener.pause)
        {
            if (playing && ghost && !paused) { ghost.Pause(); paused = true; }
            return;
        }
        if (paused && ghost) { ghost.UnPause(); paused = false; }
        if (!inside)
        {
            inside = true;
            wait = Range(2.5f, 5.5f);
        }
        if (playing)
        {
            if (ghost && ghost.isPlaying)
            {
                ghost.volume = gain * hauntingVolume;
                return;
            }
            playing = false;
            float min = Mathf.Max(1f, minimumSilence);
            wait = Range(min, Mathf.Max(min, maximumSilence));
        }
        wait -= Time.deltaTime;
        if (wait > 0f) return;
        if (clips == null)
        {
            clips = Resources.LoadAll<AudioClip>("CisternHaunts");
            if (clips.Length == 0) Debug.LogWarning("Missing CisternHaunts audio clips", this);
        }
        if (clips.Length == 0) return;
        if (!ghost)
        {
            var host = new GameObject("Cellar - wandering sounds");
            host.transform.SetParent(transform, false);
            ghost = host.AddComponent<AudioSource>();
            ghost.playOnAwake = false;
            ghost.loop = false;
            ghost.spatialBlend = 1f;
            ghost.dopplerLevel = 0f;
            ghost.rolloffMode = AudioRolloffMode.Linear;
            ghost.minDistance = 2.5f;
            ghost.maxDistance = 14f;
        }
        // Keep the source fixed in the room for the entire cue.
        Vector3 local = transform.InverseTransformPoint(feet);
        Vector3 point = local;
        for (int i = 0; i < 12; ++i)
        {
            float angle = Range(0f, 2f*Mathf.PI);
            float radius = Range(2f, 6.5f);
            point.x = Mathf.Clamp(local.x + Mathf.Cos(angle)*radius, -4.25f, 4.25f);
            point.z = Mathf.Clamp(local.z + Mathf.Sin(angle)*radius, 4.25f, 14.4f);
            if ((point-local).sqrMagnitude > 3.24f) break;
        }
        point.y = Range(.45f, 2.85f);
        ghost.transform.localPosition = point;
        last = last < 0 || clips.Length == 1 ? rng.Next(clips.Length)
            : (last + 1 + rng.Next(clips.Length - 1)) % clips.Length;
        ghost.clip = clips[last];
        ghost.pitch = Range(.91f, 1.04f);
        gain = Range(.76f, 1f);
        ghost.volume = gain * hauntingVolume;
        ghost.Play();
        playing = true;
    }

    internal void StopHaunting()
    {
        if (playing && ghost) ghost.Stop();
        inside = playing = paused = false;
    }

    void OnDisable() => StopHaunting();
}
