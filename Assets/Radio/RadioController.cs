using UnityEngine;
using System.Collections;
using TMPro;

public class RadioController : MonoBehaviour
{
    [Header("Power Button")]
    public Transform powerButton;        
    public Light radioLight;             
    public AudioSource audioSource;      
    public AudioClip staticNoise;        
    public AudioClip[] songs;            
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
    public float powerButtonSpeed = 0.3f; 
    public float knobSpeed = 0.2f;        

    [Header("First Power On Message")]
    public TextMeshProUGUI textUI;      
    [TextArea] public string fullText;  
    public float typingSpeed = 0.05f;   
    public AudioClip typingSound;       
    public AudioSource uiAudioSource;   
    public float messageDuration = 3f;  // مدت زمان نگه داشتن متن قبل از Fade Out
    public float fadeTime = 1.5f;       // مدت زمان Fade Out

    private bool hasShownMessage = false;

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

        if (textUI != null) textUI.text = ""; 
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

            if (!hasShownMessage && textUI != null)
            {
                hasShownMessage = true;
                StartCoroutine(TypeTextAndFade());
            }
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
        Quaternion targetRot = volumeKnob.localRotation * Quaternion.Euler(0, 0, 50f); 
        StartCoroutine(AnimateRotation(volumeKnob, targetRot, knobSpeed));

        switch (volumeState)
        {
            case 0: audioSource.volume = 0.02f; break;
            case 1: audioSource.volume = 0.1f; break;
            case 2: audioSource.volume = 0.2f; break;
        }
    }

    void ChangeSong()
    {
        if (!isOn) return;

        songKnobRotation += 50f;
        Quaternion targetRot = Quaternion.Euler(0, 0, songKnobRotation) * songKnobStartRot;
        StartCoroutine(AnimateRotation(songKnob, targetRot, knobSpeed));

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

    // ✨ افکت تایپی + صدای تایپ + Fade Out
    IEnumerator TypeTextAndFade()
    {
        textUI.text = "";
        Color originalColor = textUI.color;
        originalColor.a = 1f;
        textUI.color = originalColor;

        // شروع صدای تایپ
        if (typingSound != null && uiAudioSource != null)
        {
            uiAudioSource.clip = typingSound;
            uiAudioSource.loop = true;
            uiAudioSource.Play();
        }

        // تایپ متن
        foreach (char c in fullText)
        {
            textUI.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }

        // قطع صدای تایپ
        if (uiAudioSource != null)
        {
            uiAudioSource.Stop();
            uiAudioSource.loop = false;
        }

        // صبر قبل از Fade Out
        yield return new WaitForSeconds(messageDuration);

        // Fade Out
        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeTime);
            textUI.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            yield return null;
        }

        textUI.text = "";
        textUI.color = originalColor; // برای بار بعد رنگ اولیه بازگردد
    }
}
