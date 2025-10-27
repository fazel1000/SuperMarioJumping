using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Keyboard : MonoBehaviour
{
    [Header("Door System")]
    public string lockde;
    public string toch;
    public TMPro.TextMeshProUGUI password;
    public AudioClip error;
    public AudioClip sucsessful;
    public AudioClip doorMoveSound;
    public AudioSource audio;
    public GameObject Object;

    private Vector3 targetPosition = new Vector3(4.024f, 0f, -1.651f);
    private Quaternion targetRotation = Quaternion.Euler(0f, 180f, 0f);

    [Header("Cube Code Display")]
    public GameObject cube;               // آبجکت Cube (RewardCube)
    public TMPro.TextMeshPro textOnCube;  // متن روی یکی از وجوه Cube

    void Start()
    {
        // ✅ تولید کد تصادفی چهار حرفی
        lockde = GenerateRandomCode(4);

        // ✅ فقط مقداردهی متن — هیچ تغییری در ترنسفورم داده نمی‌شود
        if (textOnCube != null)
            textOnCube.text = lockde;

        Debug.Log("کد تصادفی این بار: " + lockde);
    }

    void Update()
    {
        if (password != null)
            password.text = toch;

        if (toch.Length > 5)
            toch = toch.Substring(0, 5);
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
            StartCoroutine(MoveDoorSmoothly());
        }
        else
        {
            audio.PlayOneShot(error);
            toch = "";
        }
    }

    private IEnumerator MoveDoorSmoothly()
    {
        if (doorMoveSound != null)
            audio.PlayOneShot(doorMoveSound);

        float duration = 2f;
        float elapsed = 0f;

        Vector3 startPos = Object.transform.position;
        Quaternion startRot = Object.transform.rotation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            Object.transform.position = Vector3.Lerp(startPos, targetPosition, t);
            Object.transform.rotation = Quaternion.Slerp(startRot, targetRotation, t);

            yield return null;
        }

        Object.transform.position = targetPosition;
        Object.transform.rotation = targetRotation;
    }

    private string GenerateRandomCode(int length)
    {
        string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        string result = "";
        for (int i = 0; i < length; i++)
        {
            int index = Random.Range(0, letters.Length);
            result += letters[index];
        }
        return result;
    }
}
