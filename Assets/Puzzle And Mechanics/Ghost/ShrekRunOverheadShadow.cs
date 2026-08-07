using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
public class ShrekRunOverheadShadowV3 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator shrekAnimator;

    [Header("Animator State")]
    [SerializeField] private string runStateName = "Shrek 1_Shrek_Run";
    [SerializeField] private int animatorLayer = 0;

    [Header("Timing")]
    [SerializeField] private Vector2 delayRange = new Vector2(2f, 6f);
    [SerializeField] private Vector2 visibleDurationRange = new Vector2(2f, 4f);
    [SerializeField] private Vector2 fadeInDurationRange = new Vector2(0.5f, 1f);
    [SerializeField] private Vector2 fadeOutDurationRange = new Vector2(0.5f, 1f);

    [Header("Alpha")]
    [Range(0f, 1f)]
    [SerializeField] private float maximumAlpha = 1f;

    [Header("Optional Random Images")]
    [Tooltip("Leave all empty to keep the material's current texture.")]
    [SerializeField] private Texture2D shadowImage1;
    [SerializeField] private Texture2D shadowImage2;
    [SerializeField] private Texture2D shadowImage3;

    private MeshRenderer shadowRenderer;
    private Material runtimeMaterial;

    private Coroutine loopRoutine;
    private Coroutine exitFadeRoutine;

    private bool wasRunActive;
    private int lastImageIndex = -1;

    private int runShortHash;
    private int runFullHash;
    private int colorPropertyId = -1;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    private void Awake()
    {
        if (shrekAnimator == null)
            shrekAnimator = GetComponentInParent<Animator>();

        CacheStateHashes();

        shadowRenderer = GetComponent<MeshRenderer>();
        runtimeMaterial = shadowRenderer.material;

        if (runtimeMaterial.HasProperty(BaseColorId))
            colorPropertyId = BaseColorId;
        else if (runtimeMaterial.HasProperty(ColorId))
            colorPropertyId = ColorId;
        else
            Debug.LogWarning(
                "ShrekRunOverheadShadowV3: Material has no _BaseColor or _Color property, so alpha fading cannot work.",
                this
            );

        SetAlpha(0f);
        shadowRenderer.enabled = false;
    }

    private void Update()
    {
        bool runActive = IsRunActive();

        if (runActive && !wasRunActive)
        {
            StartLoop();
        }
        else if (!runActive && wasRunActive)
        {
            StopLoopAndFade();
        }

        wasRunActive = runActive;
    }

    private void CacheStateHashes()
    {
        string shortName = runStateName;

        int dot = shortName.LastIndexOf('.');
        if (dot >= 0)
            shortName = shortName.Substring(dot + 1);

        runShortHash = Animator.StringToHash(shortName);
        runFullHash = Animator.StringToHash("Base Layer." + shortName);
    }

    private void StartLoop()
    {
        if (exitFadeRoutine != null)
        {
            StopCoroutine(exitFadeRoutine);
            exitFadeRoutine = null;
        }

        if (loopRoutine != null)
            StopCoroutine(loopRoutine);

        SetAlpha(0f);
        shadowRenderer.enabled = false;

        loopRoutine = StartCoroutine(ShadowLoop());
    }

    private void StopLoopAndFade()
    {
        if (loopRoutine != null)
        {
            StopCoroutine(loopRoutine);
            loopRoutine = null;
        }

        if (exitFadeRoutine != null)
            StopCoroutine(exitFadeRoutine);

        if (shadowRenderer.enabled)
        {
            exitFadeRoutine = StartCoroutine(
                FadeOutAndDisable(RandomRange(fadeOutDurationRange), false)
            );
        }
        else
        {
            SetAlpha(0f);
        }
    }

    private IEnumerator ShadowLoop()
    {
        while (IsRunActive())
        {
            yield return WaitWhileRunActive(RandomRange(delayRange));

            if (!IsRunActive())
                yield break;

            ApplyRandomImage();

            SetAlpha(0f);
            shadowRenderer.enabled = true;

            yield return FadeTo(
                maximumAlpha,
                RandomRange(fadeInDurationRange),
                true
            );

            if (!IsRunActive())
                yield break;

            yield return WaitWhileRunActive(
                RandomRange(visibleDurationRange)
            );

            if (!IsRunActive())
                yield break;

            yield return FadeOutAndDisable(
                RandomRange(fadeOutDurationRange),
                true
            );
        }

        loopRoutine = null;
    }

    private IEnumerator WaitWhileRunActive(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (!IsRunActive())
                yield break;

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator FadeTo(float targetAlpha, float duration, bool requireRun)
    {
        if (runtimeMaterial == null || colorPropertyId < 0)
            yield break;

        float startAlpha = GetAlpha();

        if (duration <= 0.001f)
        {
            SetAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (requireRun && !IsRunActive())
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    private IEnumerator FadeOutAndDisable(float duration, bool requireRun)
    {
        yield return FadeTo(0f, duration, requireRun);

        SetAlpha(0f);
        shadowRenderer.enabled = false;

        if (!requireRun)
            exitFadeRoutine = null;
    }

    private bool IsRunActive()
    {
        if (shrekAnimator == null || !shrekAnimator.isActiveAndEnabled)
            return false;

        AnimatorStateInfo current =
            shrekAnimator.GetCurrentAnimatorStateInfo(animatorLayer);

        bool currentRun = IsRunState(current);

        if (!shrekAnimator.IsInTransition(animatorLayer))
            return currentRun;

        AnimatorStateInfo next =
            shrekAnimator.GetNextAnimatorStateInfo(animatorLayer);

        bool nextRun = IsRunState(next);

        if (nextRun)
            return true;

        if (currentRun && !nextRun)
            return false;

        return currentRun;
    }

    private bool IsRunState(AnimatorStateInfo info)
    {
        return
            info.shortNameHash == runShortHash ||
            info.fullPathHash == runFullHash;
    }

    private void ApplyRandomImage()
    {
        if (runtimeMaterial == null)
            return;

        Texture2D[] images =
        {
            shadowImage1,
            shadowImage2,
            shadowImage3
        };

        int validCount = 0;

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return;

        int selectedIndex = -1;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            int candidate = Random.Range(0, images.Length);

            if (images[candidate] == null)
                continue;

            if (validCount == 1 || candidate != lastImageIndex)
            {
                selectedIndex = candidate;
                break;
            }
        }

        if (selectedIndex < 0)
        {
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null)
                {
                    selectedIndex = i;
                    break;
                }
            }
        }

        if (selectedIndex < 0)
            return;

        Texture2D selectedImage = images[selectedIndex];

        if (runtimeMaterial.HasProperty(BaseMapId))
            runtimeMaterial.SetTexture(BaseMapId, selectedImage);

        if (runtimeMaterial.HasProperty(MainTexId))
            runtimeMaterial.SetTexture(MainTexId, selectedImage);

        lastImageIndex = selectedIndex;
    }

    private float GetAlpha()
    {
        if (runtimeMaterial == null || colorPropertyId < 0)
            return 0f;

        return runtimeMaterial.GetColor(colorPropertyId).a;
    }

    private void SetAlpha(float value)
    {
        if (runtimeMaterial == null || colorPropertyId < 0)
            return;

        Color color = runtimeMaterial.GetColor(colorPropertyId);
        color.a = Mathf.Clamp01(value);

        runtimeMaterial.SetColor(colorPropertyId, color);
    }

    private static float RandomRange(Vector2 range)
    {
        return Random.Range(
            Mathf.Min(range.x, range.y),
            Mathf.Max(range.x, range.y)
        );
    }

    private void OnDisable()
    {
        if (loopRoutine != null)
            StopCoroutine(loopRoutine);

        if (exitFadeRoutine != null)
            StopCoroutine(exitFadeRoutine);

        if (shadowRenderer != null)
        {
            SetAlpha(0f);
            shadowRenderer.enabled = false;
        }

        loopRoutine = null;
        exitFadeRoutine = null;
        wasRunActive = false;
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }
}