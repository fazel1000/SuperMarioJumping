using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class SoftButton : MonoBehaviour
{
    public UnityEvent onClick; // کاری که می‌خواهید با کلیک انجام شود
    public AudioSource audioSource;
    public AudioClip pressSound;
    public float pressDepth = 0.1f;   // میزان حرکت دکمه به داخل
    public float pressSpeed = 8f;     // سرعت حرکت دکمه

    private Vector3 originalPos;
    private bool isPressing = false;

    void Start()
    {
        originalPos = transform.localPosition;
    }

    void Update()
    {
        if (isPressing) return;

        // بررسی کلیک چپ یا راست
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
            {
                onClick.Invoke(); // فراخوانی اکشن
                if (audioSource && pressSound)
                    audioSource.PlayOneShot(pressSound);

                StartCoroutine(PressAnimation());
            }
        }
    }

    private System.Collections.IEnumerator PressAnimation()
    {
        isPressing = true;
        Vector3 targetPos = originalPos - new Vector3(0, pressDepth, 0);

        // حرکت به داخل
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * pressSpeed;
            transform.localPosition = Vector3.Lerp(originalPos, targetPos, t);
            yield return null;
        }

        // حرکت به بیرون
        t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * pressSpeed;
            transform.localPosition = Vector3.Lerp(targetPos, originalPos, t);
            yield return null;
        }

        isPressing = false;
    }
}

