using UnityEngine;

public class ShrekAnimationAudioV2 : MonoBehaviour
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
        }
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

            if (!horrorAudioSource.isPlaying)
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