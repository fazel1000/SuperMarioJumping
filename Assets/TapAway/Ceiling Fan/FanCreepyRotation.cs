using UnityEngine;

public class FanCreepyRotation : MonoBehaviour
{
    [Header("Speed Settings")]
    public float minSpeed = 50f;       // حداقل سرعت چرخش
    public float maxSpeed = 400f;      // حداکثر سرعت چرخش
    public float acceleration = 2f;    // سرعت تغییر (شتاب)

    [Header("Wobble Settings")]
    public float wobbleAmount = 1f;    // شدت لرزش
    public float wobbleSpeed = 20f;    // سرعت لرزش

    [Header("Curve Settings")]
    public AnimationCurve speedCurve;  // برای تغییرات طبیعی‌تر سرعت
    public float curveTimeScale = 1f;  // سرعت اجرای Curve

    [Header("Fan Sound")]
    public AudioSource fanAudioSource;
    public AudioClip fanSound;

    [Range(0f, 1f)]
    public float fanSoundVolume = 1f;

    private float targetSpeed;
    private float currentSpeed;
    private float timeCounter;

    void Start()
    {
        // اگر Curve خالی بود، یک Curve پیش‌فرض بسازیم
        if (speedCurve == null || speedCurve.length == 0)
        {
            speedCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        }

        // شروع با یک سرعت تصادفی
        targetSpeed = Random.Range(minSpeed, maxSpeed);

        // پخش صدای مداوم پنکه
        if (fanAudioSource != null && fanSound != null)
        {
            fanAudioSource.clip = fanSound;
            fanAudioSource.loop = true;
            fanAudioSource.volume = fanSoundVolume;
            fanAudioSource.Play();
        }
    }

    void Update()
    {
        // زمان Curve
        timeCounter += Time.deltaTime * curveTimeScale;

        // حرکت نرم به سمت سرعت هدف (مثل موتور واقعی)
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * acceleration);

        // استفاده از Curve برای جذاب‌تر شدن سرعت
        float curveValue = speedCurve.Evaluate(Mathf.PingPong(timeCounter, 1f));
        float finalSpeed = currentSpeed * curveValue;

        // چرخش پره‌ها
        transform.Rotate(Vector3.up * finalSpeed * Time.deltaTime);

        // لرزش (Wobble)
        float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount;
        transform.Rotate(Vector3.forward * wobble * Time.deltaTime);

        // گاهی اوقات سرعت هدف رو تغییر بده (برای حس غیرعادی)
        if (Random.value < 0.005f)
        {
            targetSpeed = Random.Range(minSpeed, maxSpeed);
        }
    }
}