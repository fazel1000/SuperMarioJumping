using System.Collections;
using UnityEngine;
using RootMotion.FinalIK;

public class ShrekRandomPlayerLook : MonoBehaviour
{
    [Header("References")]
    [Tooltip("کامپوننت Look At IK روی خود شرک")]
    [SerializeField] private LookAtIK lookAtIK;

    [Tooltip("معمولاً Main Camera پلیر")]
    [SerializeField] private Transform playerLookTarget;

    [Header("Timing")]
    [Tooltip("فاصله تصادفی بین هر بار نگاه‌کردن")]
    [SerializeField] private Vector2 waitBeforeLookRange =
        new Vector2(5f, 12f);

    [Tooltip("مدت نگاه‌کردن به پلیر")]
    [SerializeField] private Vector2 lookDurationRange =
        new Vector2(3f, 7f);

    [Min(0.05f)]
    [Tooltip("مدت چرخش آرام به سمت پلیر و برگشت")]
    [SerializeField] private float blendDuration = 1.2f;

    [Header("Head And Eyes Only")]
    [Range(0f, 1f)]
    [Tooltip("قدرت کلی نگاه هنگام فعال‌شدن")]
    [SerializeField] private float maximumLookWeight = 1f;

    [Range(0f, 1f)]
    [Tooltip("قدرت چرخش سر")]
    [SerializeField] private float headWeight = 1f;

    [Range(0f, 1f)]
    [Tooltip("قدرت چرخش چشم‌ها")]
    [SerializeField] private float eyesWeight = 1f;

    private Coroutine lookRoutine;

    private void Awake()
    {
        ResolveReferences();
        ApplyHeadAndEyesOnlySettings();

        if (lookAtIK != null)
        {
            lookAtIK.solver.IKPositionWeight = 0f;
        }
    }

    private void OnEnable()
    {
        if (lookRoutine == null)
        {
            lookRoutine =
                StartCoroutine(RandomLookRoutine());
        }
    }

    private void OnDisable()
    {
        if (lookRoutine != null)
        {
            StopCoroutine(lookRoutine);
            lookRoutine = null;
        }

        if (lookAtIK != null)
        {
            lookAtIK.solver.IKPositionWeight = 0f;
        }
    }

    private void LateUpdate()
    {
        ApplyHeadAndEyesOnlySettings();
    }

    private void ResolveReferences()
    {
        if (lookAtIK == null)
        {
            lookAtIK = GetComponent<LookAtIK>();
        }

        if (playerLookTarget == null &&
            Camera.main != null)
        {
            playerLookTarget = Camera.main.transform;
        }

        if (lookAtIK != null &&
            playerLookTarget != null)
        {
            lookAtIK.solver.target =
                playerLookTarget;
        }
    }

    private void ApplyHeadAndEyesOnlySettings()
    {
        if (lookAtIK == null)
        {
            return;
        }

        // برای تست، حرکت بدن و Spine کاملاً حذف می‌شود.
        lookAtIK.solver.bodyWeight = 0f;

        // فقط سر و چشم‌ها به هدف نگاه می‌کنند.
        lookAtIK.solver.headWeight = headWeight;
        lookAtIK.solver.eyesWeight = eyesWeight;

        // تمام محدودیت‌های چرخش حذف می‌شوند.
        lookAtIK.solver.clampWeight = 0f;
        lookAtIK.solver.clampWeightHead = 0f;
        lookAtIK.solver.clampWeightEyes = 0f;

        if (playerLookTarget != null)
        {
            lookAtIK.solver.target =
                playerLookTarget;
        }
    }

    private IEnumerator RandomLookRoutine()
    {
        while (true)
        {
            float waitTime = Random.Range(
                waitBeforeLookRange.x,
                waitBeforeLookRange.y
            );

            yield return new WaitForSeconds(waitTime);

            if (lookAtIK == null ||
                playerLookTarget == null)
            {
                ResolveReferences();
                yield return null;
                continue;
            }

            lookAtIK.solver.target =
                playerLookTarget;

            yield return BlendLookWeight(
                maximumLookWeight
            );

            float lookDuration = Random.Range(
                lookDurationRange.x,
                lookDurationRange.y
            );

            yield return new WaitForSeconds(
                lookDuration
            );

            yield return BlendLookWeight(0f);
        }
    }

    private IEnumerator BlendLookWeight(
        float targetWeight)
    {
        if (lookAtIK == null)
        {
            yield break;
        }

        float startWeight =
            lookAtIK.solver.IKPositionWeight;

        float elapsed = 0f;
        float duration =
            Mathf.Max(0.05f, blendDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / duration);

            float smoothProgress =
                progress *
                progress *
                (3f - 2f * progress);

            lookAtIK.solver.IKPositionWeight =
                Mathf.Lerp(
                    startWeight,
                    targetWeight,
                    smoothProgress
                );

            yield return null;
        }

        lookAtIK.solver.IKPositionWeight =
            targetWeight;
    }
}