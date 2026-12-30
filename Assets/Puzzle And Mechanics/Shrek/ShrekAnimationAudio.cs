using UnityEngine;

public class ShrekAnimationAudio : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource horrorAudioSource;

    [Tooltip("Used only when the Audio Source has no assigned clip.")]
    [SerializeField] private AudioClip horrorSound;

    [Header("Target Animation")]
    [SerializeField] private string targetStateName = "Shrek 1_Shrek_Run";
    [SerializeField] private int layerIndex = 0;
    [SerializeField] private bool stopOnExit = true;

    private int targetShortNameHash;
    private bool wasRunning, startedHere;
    private HammerEncounter encounter;

    private void Awake()
    {
        if (!animator) animator = GetComponentInParent<Animator>();
        if (!horrorAudioSource) horrorAudioSource = GetComponent<AudioSource>();
        targetShortNameHash = Animator.StringToHash(targetStateName);
    }

    private void Start()
    {
        encounter = GetComponentInParent<HammerEncounter>();
    }

    private void Update()
    {
        if (!animator || !horrorAudioSource || !horrorAudioSource.isActiveAndEnabled ||
            AudioListener.pause) return;

        bool ended = (encounter && encounter.PlayerDown) || CardboardEscapeController.EndingInProgress;
        if (ended || !IsTargetStateActive())
        {
            if (ended || (wasRunning && stopOnExit)) StopRun();
            wasRunning = false;
            return;
        }

        // The Inspector owns the clip, loop, attenuation and the full spatial mix.
        bool entering = !wasRunning;
        wasRunning = true;
        if (horrorAudioSource.isPlaying || (!entering && !horrorAudioSource.loop)) return;
        if (horrorAudioSource.clip) horrorAudioSource.Play();
        else if (horrorSound) horrorAudioSource.PlayOneShot(horrorSound);
        else return;
        startedHere = true;
    }

    private void StopRun()
    {
        if (startedHere && horrorAudioSource && horrorAudioSource.isPlaying)
            horrorAudioSource.Stop();
        startedHere = false;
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
        StopRun();
        wasRunning = false;
    }
}
