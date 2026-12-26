using UnityEngine;

public class ShrekAnimationAudio : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource horrorAudioSource;

    [Header("Sound")]
    [SerializeField] private AudioClip horrorSound;

    [Header("Target Animation")]
    [SerializeField] private string targetStateName = "Shrek 1_Shrek_Run";
    [SerializeField] private int layerIndex = 0;

    [Header("Behaviour")]
    [SerializeField] private bool loopWhilePlaying = true;
    [SerializeField] private bool stopOnExit = true;

    [Header("Distance Cue (world metres)")]
    [Tooltip("The run loop reaches full volume at or below this distance.")]
    [SerializeField, Min(.1f)] private float fullVolumeDistance = 1f;
    [Tooltip("Distance at which the run loop becomes silent. The quiet tail reaches the far corridors.")]
    [SerializeField, Min(2f)] private float silentDistance = 40f;

    private int targetShortNameHash;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInParent<Animator>();

        if (horrorAudioSource == null)
            horrorAudioSource = GetComponent<AudioSource>();

        targetShortNameHash = Animator.StringToHash(targetStateName);

        if (horrorAudioSource != null)
        {
            horrorAudioSource.playOnAwake = false;
            horrorAudioSource.loop = loopWhilePlaying;
            horrorAudioSource.clip = horrorSound;
            ConfigureDistanceCue();
        }
    }

    private void ConfigureDistanceCue()
    {
        float near = Mathf.Max(.1f, fullVolumeDistance);
        float far = Mathf.Max(near + 1f, silentDistance);
        // The source is already a child of Shrek's root, so the native listener
        // uses the actual three-dimensional distance (including the cellar depth).
        // Never scale AudioSource.volume here: combat and coughing own that gain.
        horrorAudioSource.spatialBlend = 1f;
        horrorAudioSource.dopplerLevel = 0f;
        horrorAudioSource.spread = 0f;
        horrorAudioSource.panStereo = 0f;
        horrorAudioSource.priority = 80;
        horrorAudioSource.minDistance = near;
        horrorAudioSource.maxDistance = far;

        // Near-field contrast plus a quiet but continuous far-corridor tail.
        // Each segment is exactly linear with no overshoot. No occlusion gain
        // is applied to this gameplay cue: a hatch/wall must not fake distance.
        float[] times = {
            0f, near / far,
            Mathf.Lerp(near, far, .18f) / far,
            Mathf.Lerp(near, far, .38f) / far,
            Mathf.Lerp(near, far, .62f) / far,
            Mathf.Lerp(near, far, .82f) / far,
            1f
        };
        float[] gains = { 1f, 1f, .58f, .26f, .10f, .035f, 0f };
        var keys = new Keyframe[times.Length];
        for (int i = 0; i < times.Length; ++i)
        {
            float inSlope = i == 0 ? 0f :
                (gains[i] - gains[i - 1]) / (times[i] - times[i - 1]);
            float outSlope = i == times.Length - 1 ? 0f :
                (gains[i + 1] - gains[i]) / (times[i + 1] - times[i]);
            keys[i] = new Keyframe(times[i], gains[i], inSlope, outSlope);
        }
        var distanceCurve = new AnimationCurve(keys)
        {
            preWrapMode = WrapMode.ClampForever,
            postWrapMode = WrapMode.ClampForever
        };
        horrorAudioSource.rolloffMode = AudioRolloffMode.Custom;
        horrorAudioSource.SetCustomCurve(AudioSourceCurveType.CustomRolloff, distanceCurve);
    }

    private void Update()
    {
        if (animator == null || horrorAudioSource == null || horrorSound == null)
            return;

        bool isTargetAnimationPlaying = IsTargetStateActive();

        if (isTargetAnimationPlaying)
        {
            if (horrorAudioSource.clip != horrorSound)
                horrorAudioSource.clip = horrorSound;

            if (!horrorAudioSource.isPlaying && !AudioListener.pause)
                horrorAudioSource.Play();
        }
        else if (stopOnExit && horrorAudioSource.isPlaying)
        {
            horrorAudioSource.Stop();
        }
    }

    private bool IsTargetStateActive()
    {
        AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(layerIndex);

        if (currentState.shortNameHash == targetShortNameHash)
            return true;

        if (animator.IsInTransition(layerIndex))
        {
            AnimatorStateInfo nextState = animator.GetNextAnimatorStateInfo(layerIndex);

            if (nextState.shortNameHash == targetShortNameHash)
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        if (horrorAudioSource != null && horrorAudioSource.isPlaying)
            horrorAudioSource.Stop();
    }
}