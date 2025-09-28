using UnityEngine;
using GameCreator.Runtime.Characters;

public class FallingPlatform : MonoBehaviour
{
    public float delayBeforeShake = 2f;   // قبل از شروع لرزش
    public float shakeDuration = 2f;      // زمان لرزش
    public float shakeAmount = 0.1f;      // شدت لرزش
    public float respawnTime = 5f;        // چند ثانیه بعد دوباره ظاهر بشه

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Rigidbody rb;
    private bool isTriggered = false;

    private void Start()
    {
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        rb.useGravity = false;
        rb.isKinematic = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Character character = other.GetComponent<Character>();
        if (character != null && character.IsPlayer && !isTriggered)
        {
            isTriggered = true;
            StartCoroutine(ShakeAndFall());
        }
    }

    private System.Collections.IEnumerator ShakeAndFall()
    {
        // صبر قبل از لرزش
        yield return new WaitForSeconds(delayBeforeShake);

        // لرزش
        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            Vector3 randomPoint = originalPosition + (Vector3)Random.insideUnitCircle * shakeAmount;
            transform.position = new Vector3(randomPoint.x, originalPosition.y, randomPoint.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // سقوط
        rb.isKinematic = false;
        rb.useGravity = true;

        // صبر برای Respawn
        yield return new WaitForSeconds(respawnTime);

        // ریست کردن به حالت اولیه
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.position = originalPosition;
        transform.rotation = originalRotation;

        isTriggered = false;
    }
}
