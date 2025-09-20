using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class KeyboardButtons : MonoBehaviour
{
    public UnityEvent unityEvent = new UnityEvent();
    public Camera cam;
    public AudioClip PressButton;
    public AudioSource audio;

    private static bool isLocked = false;   // قفل کلی برای جلوگیری از کلیک همزمان
    private Vector3 originalPosition;       // ذخیره موقعیت اولیه
    public float pressDepth = 0.05f;        // عمق فشار (قابل تنظیم در Inspector)
    public float pressTime = 0.2f;          // زمان نگه‌داشتن قبل از برگشت

    void Start()
    {
        originalPosition = transform.localPosition; // ذخیره جای اصلی دکمه
    }

    void Update()
    {
        if (isLocked) return;

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit) && hit.collider.gameObject == gameObject)
            {
                StartCoroutine(PressAnimation());
            }
        }
    }

    private IEnumerator PressAnimation()
    {
        isLocked = true;

        unityEvent.Invoke();
        audio.PlayOneShot(PressButton);

        // دکمه بره داخل
        transform.localPosition = originalPosition + Vector3.down * pressDepth;

        // کمی صبر کن
        yield return new WaitForSeconds(pressTime);

        // دکمه برگرده بیرون دقیقاً به موقعیت اولیه
        transform.localPosition = originalPosition;

        isLocked = false;
    }

    public void select(InputAction.CallbackContext context)
    {
        if (isLocked) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit) && hit.collider.gameObject == gameObject)
        {
            unityEvent.Invoke();
        }
    }
}
