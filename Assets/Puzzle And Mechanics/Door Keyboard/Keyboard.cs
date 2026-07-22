using System.Collections;
using UnityEngine;

public class Keyboard : MonoBehaviour
{
    [Header("Door System")]
    public string lockde;
    public string toch;
    public TMPro.TextMeshProUGUI password;

    public AudioClip error;
    public AudioClip sucsessful;

    [Tooltip("صدایی که هنگام شروع بازشدن در پخش می‌شود")]
    public AudioClip doorMoveSound;

    public AudioSource audio;
    public GameObject Object;

    private Vector3 targetPosition =
        new Vector3(4.024f, 0f, -1.651f);

    // در از Y = 270 به Y = 180 می‌چرخد؛
    // یعنی 90 درجه در جهت منفی محور Y.
    private Quaternion targetRotation =
        Quaternion.Euler(0f, 180f, 0f);

    [Header("Door Opening")]
    [Min(0.1f)]
    [Tooltip("مدت بازشدن نرم در")]
    public float doorOpenDuration = 4f;

    [Header("Cube Code Display")]
    public GameObject cube;

    public TMPro.TextMeshPro textOnCube;

    private bool doorIsOpening;

    private void Start()
    {
        lockde = GenerateRandomCode(4);

        if (textOnCube != null)
        {
            textOnCube.text = lockde;
        }

        Debug.Log(
            "کد تصادفی این بار: " + lockde
        );
    }

    private void Update()
    {
        if (password != null)
        {
            password.text = toch;
        }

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
        {
            toch = toch.Remove(
                toch.Length - 1,
                1
            );
        }
    }

    public void enter()
    {
        if (doorIsOpening)
        {
            return;
        }

        if (toch == lockde)
        {
            if (audio != null &&
                sucsessful != null)
            {
                audio.PlayOneShot(
                    sucsessful
                );
            }

            StartCoroutine(
                MoveDoorSmoothly()
            );
        }
        else
        {
            if (audio != null &&
                error != null)
            {
                audio.PlayOneShot(error);
            }

            toch = "";
        }
    }

    private IEnumerator MoveDoorSmoothly()
    {
        if (Object == null)
        {
            yield break;
        }

        doorIsOpening = true;

        if (audio != null &&
            doorMoveSound != null)
        {
            audio.PlayOneShot(
                doorMoveSound
            );
        }

        float duration =
            Mathf.Max(
                0.1f,
                doorOpenDuration
            );

        float elapsed = 0f;

        Vector3 startPosition =
            Object.transform.position;

        Quaternion startRotation =
            Object.transform.rotation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float smoothProgress =
                progress *
                progress *
                (3f - 2f * progress);

            Object.transform.position =
                Vector3.Lerp(
                    startPosition,
                    targetPosition,
                    smoothProgress
                );

            Object.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    smoothProgress
                );

            yield return null;
        }

        Object.transform.position =
            targetPosition;

        Object.transform.rotation =
            targetRotation;

        doorIsOpening = false;
    }

    private string GenerateRandomCode(
        int length)
    {
        const string letters =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        string result = "";

        for (int index = 0;
             index < length;
             index++)
        {
            int letterIndex =
                Random.Range(
                    0,
                    letters.Length
                );

            result +=
                letters[letterIndex];
        }

        return result;
    }
}