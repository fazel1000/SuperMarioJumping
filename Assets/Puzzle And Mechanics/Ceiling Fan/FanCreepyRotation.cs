using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FanCreepyRotation : MonoBehaviour
{
    [Header("Speed Settings")]
    public float minSpeed = 50f;
    public float maxSpeed = 400f;
    public float acceleration = 2f;

    [Header("Wobble Settings")]
    public float wobbleAmount = 1f;
    public float wobbleSpeed = 20f;

    [Header("Curve Settings")]
    public AnimationCurve speedCurve;
    public float curveTimeScale = 1f;

    [Header("Fan Sound")]
    public AudioSource fanAudioSource;
    public AudioClip fanSound;

    [Range(0f, 1f)]
    public float fanSoundVolume = 1f;

    [Header("Shadow Sound Boost")]
    [Tooltip("در سرعت 250 صدا 2.5 برابر، در 300 سه برابر و در 350 سه و نیم برابر می‌شود")]
    [SerializeField] private bool boostSoundWithShadowSpeed = true;

    [Tooltip("عدد 100 مبنای محاسبه ضریب صدا است")]
    [SerializeField, Min(1f)] private float soundReferenceSpeed = 100f;

    private float targetSpeed;
    private float currentSpeed;
    private float timeCounter;
    private float normalFinalSpeed;

    private bool shadowSpeedOverrideActive;
    private float shadowOverrideSpeed;
    private float currentSoundMultiplier = 1f;
    private Coroutine shadowSpeedRoutine;

    private readonly List<AudioSource> boostAudioSources =
        new List<AudioSource>();

    private const int MaximumBoostAudioSources = 3;

    private void Start()
    {
        if (speedCurve == null || speedCurve.length == 0)
        {
            speedCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        }

        targetSpeed = Random.Range(minSpeed, maxSpeed);

        if (fanAudioSource != null && fanSound != null)
        {
            fanAudioSource.clip = fanSound;
            fanAudioSource.loop = true;
            fanAudioSource.volume = fanSoundVolume;
            fanAudioSource.Play();
        }
    }

    private void Update()
    {
        timeCounter += Time.deltaTime * curveTimeScale;

        currentSpeed = Mathf.Lerp(
            currentSpeed,
            targetSpeed,
            Time.deltaTime * acceleration
        );

        float curveValue = speedCurve.Evaluate(
            Mathf.PingPong(timeCounter, 1f)
        );

        normalFinalSpeed = currentSpeed * curveValue;

        float finalSpeed = shadowSpeedOverrideActive
            ? shadowOverrideSpeed
            : normalFinalSpeed;

        transform.Rotate(
            Vector3.up * finalSpeed * Time.deltaTime
        );

        float wobble =
            Mathf.Sin(Time.time * wobbleSpeed) *
            wobbleAmount;

        transform.Rotate(
            Vector3.forward * wobble * Time.deltaTime
        );

        if (!shadowSpeedOverrideActive)
            SetFanSoundMultiplier(1f);

        if (Random.value < 0.005f)
        {
            targetSpeed = Random.Range(minSpeed, maxSpeed);
        }
    }

    public void BeginShadowSpeedBoost(
        float boostedSpeed,
        float rampDuration
    )
    {
        if (shadowSpeedRoutine != null)
            StopCoroutine(shadowSpeedRoutine);

        shadowSpeedRoutine = StartCoroutine(
            RampToShadowSpeed(
                Mathf.Max(0f, boostedSpeed),
                Mathf.Max(0.01f, rampDuration)
            )
        );
    }

    public void ReturnFromShadowBoost(float returnDuration)
    {
        if (shadowSpeedRoutine != null)
            StopCoroutine(shadowSpeedRoutine);

        shadowSpeedRoutine = StartCoroutine(
            ReturnToNormalSpeed(
                Mathf.Max(0.01f, returnDuration)
            )
        );
    }

    private IEnumerator RampToShadowSpeed(
        float boostedSpeed,
        float duration
    )
    {
        float startSpeed = shadowSpeedOverrideActive
            ? shadowOverrideSpeed
            : normalFinalSpeed;

        float startSoundMultiplier = currentSoundMultiplier;

        float targetSoundMultiplier =
            boostSoundWithShadowSpeed
                ? Mathf.Max(
                    1f,
                    boostedSpeed /
                    Mathf.Max(1f, soundReferenceSpeed)
                )
                : 1f;

        shadowSpeedOverrideActive = true;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            shadowOverrideSpeed = Mathf.Lerp(
                startSpeed,
                boostedSpeed,
                t
            );

            SetFanSoundMultiplier(
                Mathf.Lerp(
                    startSoundMultiplier,
                    targetSoundMultiplier,
                    t
                )
            );

            yield return null;
        }

        shadowOverrideSpeed = boostedSpeed;
        SetFanSoundMultiplier(targetSoundMultiplier);
        shadowSpeedRoutine = null;
    }

    private IEnumerator ReturnToNormalSpeed(float duration)
    {
        float startSpeed = shadowSpeedOverrideActive
            ? shadowOverrideSpeed
            : normalFinalSpeed;

        float startSoundMultiplier = currentSoundMultiplier;

        shadowSpeedOverrideActive = true;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            shadowOverrideSpeed = Mathf.Lerp(
                startSpeed,
                normalFinalSpeed,
                t
            );

            SetFanSoundMultiplier(
                Mathf.Lerp(
                    startSoundMultiplier,
                    1f,
                    t
                )
            );

            yield return null;
        }

        shadowOverrideSpeed = normalFinalSpeed;
        SetFanSoundMultiplier(1f);
        shadowSpeedOverrideActive = false;
        shadowSpeedRoutine = null;
    }

    private void SetFanSoundMultiplier(float multiplier)
    {
        currentSoundMultiplier = Mathf.Max(1f, multiplier);

        if (fanAudioSource == null)
            return;

        float baseVolume = Mathf.Clamp01(fanSoundVolume);

        fanAudioSource.volume = baseVolume;

        EnsureBoostAudioSources();

        float remainingVolume =
            Mathf.Max(
                0f,
                baseVolume *
                (currentSoundMultiplier - 1f)
            );

        for (int i = 0; i < boostAudioSources.Count; i++)
        {
            AudioSource source = boostAudioSources[i];

            if (source == null)
                continue;

            source.volume = Mathf.Clamp01(remainingVolume);
            remainingVolume = Mathf.Max(
                0f,
                remainingVolume - 1f
            );
        }
    }

    private void EnsureBoostAudioSources()
    {
        if (fanAudioSource == null)
            return;

        while (boostAudioSources.Count <
               MaximumBoostAudioSources)
        {
            AudioSource source =
                gameObject.AddComponent<AudioSource>();

            CopyAudioSourceSettings(
                fanAudioSource,
                source
            );

            source.volume = 0f;

            if (fanAudioSource.isPlaying &&
                fanAudioSource.clip != null)
            {
                source.clip = fanAudioSource.clip;
                source.timeSamples =
                    fanAudioSource.timeSamples;
                source.Play();
            }

            boostAudioSources.Add(source);
        }
    }

    private static void CopyAudioSourceSettings(
        AudioSource source,
        AudioSource target
    )
    {
        target.clip = source.clip;
        target.outputAudioMixerGroup =
            source.outputAudioMixerGroup;

        target.mute = source.mute;
        target.bypassEffects = source.bypassEffects;
        target.bypassListenerEffects =
            source.bypassListenerEffects;
        target.bypassReverbZones =
            source.bypassReverbZones;

        target.playOnAwake = false;
        target.loop = source.loop;
        target.priority = source.priority;
        target.pitch = source.pitch;
        target.panStereo = source.panStereo;
        target.spatialBlend = source.spatialBlend;
        target.reverbZoneMix = source.reverbZoneMix;
        target.dopplerLevel = source.dopplerLevel;
        target.spread = source.spread;
        target.rolloffMode = source.rolloffMode;
        target.minDistance = source.minDistance;
        target.maxDistance = source.maxDistance;
        target.spatialize = source.spatialize;
        target.spatializePostEffects =
            source.spatializePostEffects;
    }

    private void OnDisable()
    {
        if (shadowSpeedRoutine != null)
        {
            StopCoroutine(shadowSpeedRoutine);
            shadowSpeedRoutine = null;
        }

        shadowSpeedOverrideActive = false;
        currentSoundMultiplier = 1f;

        if (fanAudioSource != null)
            fanAudioSource.volume =
                Mathf.Clamp01(fanSoundVolume);

        foreach (AudioSource source in boostAudioSources)
        {
            if (source == null)
                continue;

            source.volume = 0f;
            source.Stop();
        }
    }
}
