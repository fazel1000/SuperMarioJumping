using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Keyboard : MonoBehaviour
{
    public string lockde;
    public string toch;
    public TMPro.TextMeshProUGUI password; // <-- اینجا تغییر کرد
    public AudioClip error;
    public AudioClip sucsessful;
    public AudioClip doorMoveSound; // <-- صدا برای حرکت در
    public AudioSource audio;
    public GameObject Object;

    // مقصد نهایی در
    private Vector3 targetPosition = new Vector3(4.024f, 0f, -1.651f);
    private Quaternion targetRotation = Quaternion.Euler(0f, 180f, 0f);

    void Update()
    {
        password.text = toch;
        if (toch.Length > 5)
        {
            toch = toch.Substring(0, 5);
        }
    }

    public void Word(string word)
    {
        toch += word;
    }

    public void delet()
    {
        if (toch.Length > 0)
            toch = toch.Remove(toch.Length - 1, 1);
    }

    public void enter()
    {
        if (toch == lockde)
        {
            audio.PlayOneShot(sucsessful);
            StartCoroutine(MoveDoorSmoothly()); // اجرای کوروتین برای حرکت نرم
        }
        else
        {
            audio.PlayOneShot(error);
            toch = "";
        }
    }

    private IEnumerator MoveDoorSmoothly()
    {
        // پخش صدای حرکت در
        if (doorMoveSound != null)
            audio.PlayOneShot(doorMoveSound);

        float duration = 2f; // مدت زمان حرکت (قابل تغییر)
        float elapsed = 0f;

        Vector3 startPos = Object.transform.position;
        Quaternion startRot = Object.transform.rotation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // حرکت نرم (Lerp) برای پوزیشن و روتیشن
            Object.transform.position = Vector3.Lerp(startPos, targetPosition, t);
            Object.transform.rotation = Quaternion.Slerp(startRot, targetRotation, t);

            yield return null;
        }

        // اطمینان از اینکه دقیقاً در مقصد قرار بگیره
        Object.transform.position = targetPosition;
        Object.transform.rotation = targetRotation;
    }
}
