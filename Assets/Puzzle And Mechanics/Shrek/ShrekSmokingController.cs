using System.Collections;
using RootMotion.FinalIK;
using UnityEngine;

public class ShrekSmokingController : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string smokingTrigger = "PlaySmokeAnimation";
    [SerializeField] private string roarTrigger = "PlayRandomAnimation";
    [SerializeField] private string smokingStateName = "Shrek 1_Shrek_Pick Smoke";
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private AnimationClip smokingClip;

    [Min(0.1f)]
    [SerializeField] private float fallbackSmokingDuration = 22f;

    // Frame preset for the 600-frame, 30 FPS smoking animation.
    private const int TotalAnimationFrames = 600;
    private const int CigarTakeFrame = 165;
    private const int MouthSmokeStartFrame = 360;
    private const int MouthSmokeEndFrame = 450;
    private const int CigarReturnFrame = 500;
    private const int MouthSmokeSecondStartFrame = 560;
    private const int MouthSmokeSecondEndFrame = 600;

    // Soft mouth-smoke fade settings.
    private const float MouthSmokeMaximumRate = 30f;
    private const float MouthSmokeFadeDuration = 0.5f;

    [Header("Random Delay")]
    [Min(0f)]
    [SerializeField] private float minimumDelay = 30f;

    [Min(0f)]
    [SerializeField] private float maximumDelay = 60f;

    [Header("Animation Conflict")]
    [Tooltip("اسکریپت انیمیشن Roar روی شرک")]
    [SerializeField] private RandomCharacterAnimation roarAnimation;

    [Header("Final IK")]
    [SerializeField] private LookAtIK lookAtIK;
    [SerializeField] private ShrekRandomPlayerLook randomPlayerLook;

    [Header("Cigars")]
    [Tooltip("سیگار اصلی روی میز")]
    [SerializeField] private GameObject cigarTable;

    [Tooltip("کپی سیگار که فرزند DEF-hand.R است")]
    [SerializeField] private GameObject cigarHand;

    [Tooltip("دود جداگانه سیگار روی میز")]
    [SerializeField] private GameObject cigarTableSmoke;

    [Header("Mouth Smoke")]
    [Tooltip("GameObject دود جلوی دهان شرک؛ باید همیشه در Hierarchy فعال باشد")]
    [SerializeField] private GameObject mouthSmokeObject;

    [SerializeField] private ParticleSystem mouthSmokeParticles;

    public bool IsSmoking { get; private set; }

    private Coroutine smokingLoop;
    private Coroutine mouthSmokeFadeRoutine;

    private bool lookAtWasEnabled;
    private bool randomLookWasEnabled;
    private bool mouthSmokeRequested;
    private float mouthSmokeCurrentRate;

    private int smokingStateShortHash;
    private int smokingStateFullHash;

    private void Awake()
    {
        ResolveReferences();
        CacheStateHashes();
        ValidateSettings();

        InitializeMouthSmoke();
        SetCigarInHand(false);
        SetCigarTableSmokeActive(true);
    }

    private void OnValidate()
    {
        ValidateSettings();
        CacheStateHashes();
    }

    private void OnEnable()
    {
        if (smokingLoop == null)
        {
            smokingLoop = StartCoroutine(RandomSmokingLoop());
        }
    }

    private void OnDisable()
    {
        if (smokingLoop != null)
        {
            StopCoroutine(smokingLoop);
            smokingLoop = null;
        }

        StopMouthSmokeImmediately(true);
        CleanupSmokingSequence();
    }

    private void ResolveReferences()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (lookAtIK == null)
        {
            lookAtIK = GetComponent<LookAtIK>();
        }

        if (randomPlayerLook == null)
        {
            randomPlayerLook = GetComponent<ShrekRandomPlayerLook>();
        }

        if (roarAnimation == null)
        {
            roarAnimation = GetComponent<RandomCharacterAnimation>();
        }

        if (mouthSmokeParticles == null && mouthSmokeObject != null)
        {
            mouthSmokeParticles = mouthSmokeObject.GetComponent<ParticleSystem>();
        }

        // Cigar_Hand Smoke is a child of Cigar_Hand.
        // Keep the child locally active; the parent controls its visibility.
        if (cigarHand != null)
        {
            Transform handSmoke = cigarHand.transform.Find("Cigar_Hand Smoke");

            if (handSmoke != null && !handSmoke.gameObject.activeSelf)
            {
                handSmoke.gameObject.SetActive(true);
            }
        }
    }

    private void ValidateSettings()
    {
        maximumDelay = Mathf.Max(maximumDelay, minimumDelay);
    }

    private void CacheStateHashes()
    {
        string stateName = string.IsNullOrWhiteSpace(smokingStateName)
            ? "Shrek 1_Shrek_Pick Smoke"
            : smokingStateName.Trim();

        int lastDot = stateName.LastIndexOf('.');
        string shortName = lastDot >= 0
            ? stateName.Substring(lastDot + 1)
            : stateName;

        string fullName = lastDot >= 0
            ? stateName
            : $"Base Layer.{stateName}";

        smokingStateShortHash = Animator.StringToHash(shortName);
        smokingStateFullHash = Animator.StringToHash(fullName);
    }

    private IEnumerator RandomSmokingLoop()
    {
        while (true)
        {
            float delay = Random.Range(minimumDelay, maximumDelay);
            float elapsed = 0f;

            while (elapsed < delay)
            {
                if (CanStartSmoking())
                {
                    elapsed += Time.deltaTime;
                }

                yield return null;
            }

            while (!CanStartSmoking())
            {
                yield return null;
            }

            yield return PlaySmokingSequence();
        }
    }

    private bool CanStartSmoking()
    {
        if (IsSmoking || animator == null || !animator.isActiveAndEnabled)
        {
            return false;
        }

        return roarAnimation == null || !roarAnimation.IsAnimationPlaying;
    }

    private IEnumerator PlaySmokingSequence()
    {
        IsSmoking = true;
        DisableLookSystem();

        SetCigarInHand(false);
        SetCigarTableSmokeActive(true);
        SetMouthSmokeActive(false);

        animator.speed = 1f;
        animator.ResetTrigger(roarTrigger);
        animator.ResetTrigger(smokingTrigger);
        animator.SetTrigger(smokingTrigger);

        float timeout = GetFallbackDuration();
        float elapsed = 0f;
        bool enteredSmokingState = false;

        while (elapsed < timeout)
        {
            elapsed += Time.deltaTime;

            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(0);

            bool inSmokingState = IsSmokingState(stateInfo);

            if (inSmokingState)
            {
                enteredSmokingState = true;

                float normalizedTime =
                    Mathf.Clamp01(stateInfo.normalizedTime);

                float currentFrame =
                    normalizedTime * TotalAnimationFrames;

                bool cigarShouldBeInHand =
                    currentFrame >= CigarTakeFrame &&
                    currentFrame < CigarReturnFrame;

                bool mouthSmokeShouldPlay =
                    (
                        currentFrame >= MouthSmokeStartFrame &&
                        currentFrame < MouthSmokeEndFrame
                    ) ||
                    (
                        currentFrame >= MouthSmokeSecondStartFrame &&
                        currentFrame < MouthSmokeSecondEndFrame
                    );

                SetCigarInHand(cigarShouldBeInHand);
                SetCigarTableSmokeActive(!cigarShouldBeInHand);
                SetMouthSmokeActive(mouthSmokeShouldPlay);

                if (stateInfo.normalizedTime >= 1f &&
                    !animator.IsInTransition(0))
                {
                    break;
                }
            }
            else
            {
                SetCigarInHand(false);
                SetCigarTableSmokeActive(true);
                SetMouthSmokeActive(false);

                if (enteredSmokingState &&
                    !animator.IsInTransition(0))
                {
                    break;
                }
            }

            yield return null;
        }

        FinishSmoking();
    }

    private float GetFallbackDuration()
    {
        if (smokingClip != null)
        {
            return Mathf.Max(0.1f, smokingClip.length + 2f);
        }

        return Mathf.Max(0.1f, fallbackSmokingDuration);
    }

    private bool IsSmokingState(AnimatorStateInfo stateInfo)
    {
        return stateInfo.shortNameHash == smokingStateShortHash ||
               stateInfo.fullPathHash == smokingStateFullHash;
    }

    private void DisableLookSystem()
    {
        randomLookWasEnabled =
            randomPlayerLook != null && randomPlayerLook.enabled;

        lookAtWasEnabled =
            lookAtIK != null && lookAtIK.enabled;

        if (randomPlayerLook != null)
        {
            randomPlayerLook.enabled = false;
        }

        if (lookAtIK != null)
        {
            lookAtIK.solver.IKPositionWeight = 0f;
            lookAtIK.enabled = false;
        }
    }

    private void RestoreLookSystem()
    {
        if (lookAtIK != null)
        {
            lookAtIK.enabled = lookAtWasEnabled;
            lookAtIK.solver.IKPositionWeight = 0f;
        }

        if (randomPlayerLook != null)
        {
            randomPlayerLook.enabled = randomLookWasEnabled;
        }
    }

    private void FinishSmoking()
    {
        SetMouthSmokeActive(false);
        SetCigarInHand(false);
        SetCigarTableSmokeActive(true);

        if (animator != null)
        {
            animator.ResetTrigger(smokingTrigger);

            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(0);

            if (IsSmokingState(stateInfo) &&
                !string.IsNullOrWhiteSpace(idleStateName))
            {
                animator.CrossFade(idleStateName, 0.1f);
            }
        }

        RestoreLookSystem();
        IsSmoking = false;
    }

    private void CleanupSmokingSequence()
    {
        SetCigarInHand(false);
        SetCigarTableSmokeActive(true);

        if (IsSmoking)
        {
            RestoreLookSystem();
        }

        IsSmoking = false;
    }

    private void InitializeMouthSmoke()
    {
        if (mouthSmokeObject != null && !mouthSmokeObject.activeSelf)
        {
            mouthSmokeObject.SetActive(true);
        }

        mouthSmokeRequested = false;
        mouthSmokeCurrentRate = 0f;

        if (mouthSmokeParticles == null)
        {
            return;
        }

        SetMouthSmokeEmissionRate(0f);
        mouthSmokeParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );
    }

    private void SetMouthSmokeActive(bool active)
    {
        if (mouthSmokeParticles == null)
        {
            return;
        }

        if (mouthSmokeObject != null && !mouthSmokeObject.activeSelf)
        {
            mouthSmokeObject.SetActive(true);
        }

        if (mouthSmokeRequested == active)
        {
            return;
        }

        mouthSmokeRequested = active;

        if (mouthSmokeFadeRoutine != null)
        {
            StopCoroutine(mouthSmokeFadeRoutine);
        }

        float targetRate = active ? MouthSmokeMaximumRate : 0f;
        mouthSmokeFadeRoutine = StartCoroutine(
            FadeMouthSmokeEmission(targetRate)
        );
    }

    private IEnumerator FadeMouthSmokeEmission(float targetRate)
    {
        if (targetRate > 0f && !mouthSmokeParticles.isPlaying)
        {
            mouthSmokeParticles.Play(true);
        }

        float startRate = mouthSmokeCurrentRate;
        float elapsed = 0f;

        while (elapsed < MouthSmokeFadeDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / MouthSmokeFadeDuration
            );

            float rate = Mathf.Lerp(
                startRate,
                targetRate,
                progress
            );

            SetMouthSmokeEmissionRate(rate);
            yield return null;
        }

        SetMouthSmokeEmissionRate(targetRate);

        if (targetRate <= 0f)
        {
            // Existing particles remain alive and fade naturally.
            mouthSmokeParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }

        mouthSmokeFadeRoutine = null;
    }

    private void SetMouthSmokeEmissionRate(float rate)
    {
        mouthSmokeCurrentRate = Mathf.Max(0f, rate);

        if (mouthSmokeParticles == null)
        {
            return;
        }

        ParticleSystem.EmissionModule emission =
            mouthSmokeParticles.emission;

        emission.rateOverTime = mouthSmokeCurrentRate;
    }

    private void StopMouthSmokeImmediately(bool clearParticles)
    {
        if (mouthSmokeFadeRoutine != null)
        {
            StopCoroutine(mouthSmokeFadeRoutine);
            mouthSmokeFadeRoutine = null;
        }

        mouthSmokeRequested = false;
        SetMouthSmokeEmissionRate(0f);

        if (mouthSmokeParticles == null)
        {
            return;
        }

        ParticleSystemStopBehavior stopBehavior = clearParticles
            ? ParticleSystemStopBehavior.StopEmittingAndClear
            : ParticleSystemStopBehavior.StopEmitting;

        mouthSmokeParticles.Stop(true, stopBehavior);
    }

    private void SetCigarInHand(bool inHand)
    {
        if (cigarTable != null && cigarTable.activeSelf == inHand)
        {
            cigarTable.SetActive(!inHand);
        }

        if (cigarHand != null && cigarHand.activeSelf != inHand)
        {
            cigarHand.SetActive(inHand);
        }
    }

    private void SetCigarTableSmokeActive(bool active)
    {
        if (cigarTableSmoke != null && cigarTableSmoke.activeSelf != active)
        {
            cigarTableSmoke.SetActive(active);
        }
    }

    // Optional Animation Event methods.
    public void TakeCigar()
    {
        if (IsSmoking)
        {
            SetCigarInHand(true);
            SetCigarTableSmokeActive(false);
        }
    }

    public void ReturnCigar()
    {
        SetCigarInHand(false);
        SetCigarTableSmokeActive(true);
    }

    public void StartMouthSmoke()
    {
        if (IsSmoking)
        {
            SetMouthSmokeActive(true);
        }
    }

    public void StopMouthSmoke()
    {
        SetMouthSmokeActive(false);
    }
}
