using UnityEngine;
using System.Collections;

public class RadioController : MonoBehaviour
{
    [Header("Power Button")]
    public Transform powerButton;        
    public Light radioLight;             
    public AudioSource audioSource;      
    public AudioClip staticNoise;        // صدای خش خش
    public AudioClip[] songs;            // لیست آهنگ‌ها
    private bool isOn = false;
    private Vector3 powerButtonStartPos; 
    private Vector3 powerButtonPressedPos;

    [Header("Volume Knob")]
    public Transform volumeKnob;         
    private int volumeState = 0;
    private Quaternion volumeKnobStartRot;

    [Header("Song Knob")]
    public Transform songKnob;           
    private float songKnobRotation = 0f;
    private Quaternion songKnobStartRot;

    [Header("Animation Speeds")]
    public float powerButtonSpeed = 0.3f; // دکمه پاور کندتر
    public float knobSpeed = 0.2f;        // سرعت برای ولوم و آهنگ

    void Start()
    {
        if (radioLight != null) radioLight.enabled = false;

        if (powerButton != null)
        {
            powerButtonStartPos = powerButton.localPosition;
            powerButtonPressedPos = powerButtonStartPos + new Vector3(0, -0.01f, 0);
        }

        if (volumeKnob != null) volumeKnobStartRot = volumeKnob.localRotation;
        if (songKnob != null) songKnobStartRot = songKnob.localRotation;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f))
            {
                if (hit.collider.gameObject == powerButton.gameObject)
                {
                    TogglePower();
                }
                else if (hit.collider.gameObject == volumeKnob.gameObject)
                {
                    ChangeVolume();
                }
                else if (hit.collider.gameObject == songKnob.gameObject)
                {
                    ChangeSong();
                }
            }
        }
    }

    void TogglePower()
    {
        isOn = !isOn;

        if (isOn)
        {
            StartCoroutine(AnimateButtonPosition(powerButton, powerButtonPressedPos, powerButtonSpeed));

            if (radioLight != null) radioLight.enabled = true;

            audioSource.clip = staticNoise;
            audioSource.loop = true;
            audioSource.Play();
        }
        else
        {
            StartCoroutine(AnimateButtonPosition(powerButton, powerButtonStartPos, powerButtonSpeed));

            if (radioLight != null) radioLight.enabled = false;

            audioSource.Stop();
        }
    }

    void ChangeVolume()
    {
        if (!isOn) return;

        volumeState = (volumeState + 1) % 3;
        Quaternion targetRot = volumeKnob.localRotation * Quaternion.Euler(0, 0, 50f); // زاویه 50 درجه
        StartCoroutine(AnimateRotation(volumeKnob, targetRot, knobSpeed));

        switch (volumeState)
        {
            case 0: audioSource.volume = 0.3f; break;
            case 1: audioSource.volume = 0.6f; break;
            case 2: audioSource.volume = 1f; break;
        }
    }

    void ChangeSong()
    {
        if (!isOn) return;

        songKnobRotation += 50f;
        Quaternion targetRot = Quaternion.Euler(0, 0, songKnobRotation) * songKnobStartRot;
        StartCoroutine(AnimateRotation(songKnob, targetRot, knobSpeed));

        // وقتی آهنگ شروع میشه صدای خش خش قطع بشه
        int randIndex = Random.Range(0, songs.Length);
        audioSource.loop = false;
        audioSource.clip = songs[randIndex];
        audioSource.Play();
    }

    IEnumerator AnimateButtonPosition(Transform button, Vector3 targetPos, float duration)
    {
        float time = 0f;
        Vector3 startPos = button.localPosition;

        while (time < duration)
        {
            button.localPosition = Vector3.Lerp(startPos, targetPos, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        button.localPosition = targetPos;
    }

    IEnumerator AnimateRotation(Transform knob, Quaternion targetRot, float duration)
    {
        float time = 0f;
        Quaternion startRot = knob.localRotation;

        while (time < duration)
        {
            knob.localRotation = Quaternion.Slerp(startRot, targetRot, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        knob.localRotation = targetRot;
    }
}
