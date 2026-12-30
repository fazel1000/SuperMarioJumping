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

    [Header("Door Opening")]
    [Min(0.1f)]
    [Tooltip("مدت بازشدن نرم در")]
    public float doorOpenDuration = 4f;

    [Header("Cube Code Display")]
    public GameObject cube;

    public TMPro.TextMeshPro textOnCube;

    [Header("First Room Checkpoint")]
    [Tooltip("Place this transform on the floor by the door, with its blue axis facing forward.")]
    [SerializeField] private Transform firstRoomCheckpoint;

    private bool doorIsOpening;
    private bool unlocked;

    // Only a lethal hit requests a restore. Ordinary menu loads start fresh.
    internal sealed class Checkpoint
    {
        internal Vector3 feet;
        internal Quaternion facing, doorRotation;
        internal string code, playerName, country;
        internal Vector3[] cardPositions;
    }

    private static Checkpoint saved;
    private static bool retry;
    internal static Checkpoint Restoring { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearSession()
    {
        saved = Restoring = null;
        retry = false;
    }

    internal static void BeginRoom()
    {
        if (!retry) saved = null;
        Restoring = saved;
        retry = false;
    }

    internal static bool RequestRetry()
    {
        if (saved == null || retry) return false;
        retry = true;
        return true;
    }

    private void SaveCheckpoint()
    {
        if (gameObject.scene.name != "Shrek Play Room" || saved != null) return;
        var cards = FindObjectOfType<CardGameManager>();
        if (!cards || !cards.Solved || !PickupAndPlaceWithEffect.OnionPlaced) return;

        var hero = GameObject.FindGameObjectWithTag("Player");
        var character = hero ? hero.GetComponent<GameCreator.Runtime.Characters.Character>() : null;
        if (!firstRoomCheckpoint && !character) return;
        if (!firstRoomCheckpoint)
            Debug.LogWarning("First Room Checkpoint is empty. Using the player's current feet.", this);

        saved = new Checkpoint
        {
            feet = firstRoomCheckpoint ? firstRoomCheckpoint.position : character.Feet,
            facing = Quaternion.Euler(0f, (firstRoomCheckpoint ? firstRoomCheckpoint : character.transform).eulerAngles.y, 0f),
            doorRotation = Object.transform.rotation,
            code = lockde,
            playerName = MainMenuController.playerName,
            country = MainMenuController.playerCountry,
            cardPositions = cards.CaptureLayout()
        };
    }

    private void Start()
    {
        if (Restoring != null && Object && gameObject.scene.name == "Shrek Play Room")
        {
            lockde = toch = Restoring.code;
            Object.transform.rotation = Restoring.doorRotation;
            unlocked = true;
        }
        else lockde = GenerateRandomCode(4);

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
        if (doorIsOpening || unlocked)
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

        Quaternion startRotation =
            Object.transform.rotation;

        // فقط 90 درجه حول محور Y می‌چرخد و هیچ تغییری در Position ایجاد نمی‌شود.
        Quaternion targetRotation =
            startRotation * Quaternion.Euler(0f, -90f, 0f);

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

            Object.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    smoothProgress
                );

            yield return null;
        }

        Object.transform.rotation =
            targetRotation;

        doorIsOpening = false;
        unlocked = true;
        SaveCheckpoint();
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