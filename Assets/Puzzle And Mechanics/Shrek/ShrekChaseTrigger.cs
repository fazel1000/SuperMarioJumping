using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class ShrekChaseTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform shrekRoot;
    [SerializeField] private Animator shrekAnimator;
    [SerializeField] private NavMeshAgent shrekAgent;
    [SerializeField] private Transform player;

    [Header("Disable During Chase")]
    [Tooltip("اسکریپت RandomCharacterAnimation شرک را اینجا درگ کن")]
    [SerializeField] private MonoBehaviour randomCharacterAnimation;

    [Tooltip("اسکریپت ShrekSmokingController شرک را اینجا درگ کن")]
    [SerializeField] private MonoBehaviour smokingController;

    [Tooltip("اسکریپت‌های تصادفی دیگر که هنگام تعقیب باید خاموش شوند")]
    [SerializeField] private MonoBehaviour[] additionalScriptsToDisable;

    [Header("Animator State Names")]
    [SerializeField] private string standStateName = "Shrek 1_Shrek_Stand";
    [SerializeField] private string runStateName = "Shrek 1_Shrek_Run";

    [Header("Animator Trigger Names")]
    [SerializeField] private string randomAnimationTrigger = "PlayRandomAnimation";
    [SerializeField] private string smokingTrigger = "PlaySmokeAnimation";

    [Header("Stand Timing")]
    [SerializeField, Min(1f)] private float standFrames = 70f;
    [SerializeField, Min(1f)] private float animationFrameRate = 30f;
    [SerializeField, Min(0f)] private float transitionDuration = 0.1f;

    [Header("Chase Weapon")]
    [Tooltip("پتک/نیزه‌ای که ابتدا داخل اتاق قرار دارد")]
    [SerializeField] private Transform chaseWeapon;

    [Tooltip("ترنسفورم دست راست شرک، مثلا DEF-hand.R یا یک Holder زیر آن")]
    [SerializeField] private Transform rightHand;

    [Tooltip("موقعیت Local پتک بعد از قرار گرفتن در دست")]
    [SerializeField] private Vector3 weaponLocalPosition = Vector3.zero;

    [Tooltip("روتیشن Local پتک بعد از قرار گرفتن در دست")]
    [SerializeField] private Vector3 weaponLocalEulerAngles = Vector3.zero;

    [Tooltip("Rigidbody های پتک هنگام گرفتن Kinematic می‌شوند تا Physics با دست شرک درگیر نشود")]
    [SerializeField] private bool makeWeaponKinematicOnAttach = true;

    [Header("Play Room Movement")]
    [Tooltip("Applied to the NavMeshAgent's original speed when the scene starts.")]
    [SerializeField, Min(.1f)] private float movementSpeedMultiplier = 1.5f;
    [Tooltip("Preferred distance between patrol stops relative to the randomly chosen leg.")]
    [SerializeField, Range(.5f, 3f)] private float patrolDistanceMultiplier = 1.5f;
    [Tooltip("Maximum extra speed while closing on a fleeing player during a swing (m/s).")]
    [SerializeField, Range(0f, 4f)] private float attackExtraSpeed = 1.8f;
    [SerializeField] private bool enableCorridorFog = false;
    internal float PatrolDistanceMultiplier => patrolDistanceMultiplier;
    internal float AttackExtraSpeed => attackExtraSpeed;
    internal bool EnableCorridorFog => enableCorridorFog;

    [Header("Chase")]
    [SerializeField, Min(0.05f)] private float destinationUpdateInterval = 0.1f;
    [SerializeField, Min(0f)] private float stoppingDistance = 1.5f;

    private bool hasTriggered;
    private bool isChasing;
    internal bool Searching { get; set; }
    public bool IsChasing => isChasing;
    public Transform PursuitTarget => player;
    public Transform Hammer => chaseWeapon;
    public void EndPursuit() => isChasing = false;
    private bool weaponAttached;
    private float nextDestinationUpdateTime;

    private void Reset()
    {
        Collider triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;

        Rigidbody triggerBody = GetComponent<Rigidbody>();
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;
    }

    private void Awake()
    {
        Collider triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;

        Rigidbody triggerBody = GetComponent<Rigidbody>();
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;

        if (shrekAgent != null)
        {
            shrekAgent.stoppingDistance = stoppingDistance;
            shrekAgent.updateRotation = true;
            if (gameObject.scene.name == "Shrek Play Room")
            {
                shrekAgent.speed *= movementSpeedMultiplier;
                shrekAgent.acceleration *= movementSpeedMultiplier;
            }
        }
    }

    internal CellarEntrance Cellar { get; private set; }

    private void Start()
    {
        if (gameObject.scene.name != "Shrek Play Room") return;
        var panel=GameObject.Find("Trapdoor1/Trapdoor");
        var hero=player ? player.GetComponent<GameCreator.Runtime.Characters.Character>() : null;
        if (!hero || !panel || !panel.GetComponent<BoxCollider>() || !shrekAgent ||
            !panel.transform.parent.GetComponentInChildren<CellarSceneLayout>(true))
        {
            Debug.LogError("The cellar needs its saved scene layout, Trapdoor1/Trapdoor, Player and the pursuit agent. Open Shrek Play Room in the Unity Editor to prepare the layout.",this);
            return;
        }
        GetComponent<Collider>().enabled=false;
        Cellar=panel.transform.parent.gameObject.AddComponent<CellarEntrance>();
        Cellar.Bind(this,hero,shrekAgent,panel.transform);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (gameObject.scene.name == "Shrek Play Room" || !player) return;
        if (other.transform==player || other.transform.IsChildOf(player)) AwakenFromCellar();
    }

    internal void AwakenFromCellar()
    {
        if (hasTriggered || !player) return;
        hasTriggered = true;

        DisableRandomBehaviours();
        ResetInterruptionTriggers();

        StartCoroutine(StartChaseSequence());
    }

    private void DisableRandomBehaviours()
    {
        DisableBehaviour(randomCharacterAnimation);
        DisableBehaviour(smokingController);

        if (additionalScriptsToDisable == null)
            return;

        foreach (MonoBehaviour behaviour in additionalScriptsToDisable)
            DisableBehaviour(behaviour);
    }

    private static void DisableBehaviour(MonoBehaviour behaviour)
    {
        if (behaviour == null)
            return;

        behaviour.CancelInvoke();
        behaviour.StopAllCoroutines();
        behaviour.enabled = false;
    }

    private void ResetInterruptionTriggers()
    {
        if (shrekAnimator == null)
            return;

        ResetTriggerIfPresent(randomAnimationTrigger);
        ResetTriggerIfPresent(smokingTrigger);
    }

    private void ResetTriggerIfPresent(string triggerName)
    {
        if (string.IsNullOrWhiteSpace(triggerName))
            return;

        foreach (AnimatorControllerParameter parameter in shrekAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger &&
                parameter.name == triggerName)
            {
                shrekAnimator.ResetTrigger(triggerName);
                return;
            }
        }
    }

    private IEnumerator StartChaseSequence()
    {
        if (shrekAnimator == null ||
            shrekAgent == null ||
            player == null)
        {
            Debug.LogError(
                "ShrekChaseTrigger: Animator، NavMeshAgent یا Player تنظیم نشده است.",
                this
            );
            yield break;
        }

        if (!shrekAgent.isOnNavMesh && NavMesh.SamplePosition(shrekAgent.transform.position,
            out var landing,1.6f,shrekAgent.areaMask)) shrekAgent.Warp(landing.position);
        if (!shrekAgent.isOnNavMesh)
        {
            Debug.LogError(
                "ShrekChaseTrigger: شرک روی NavMesh قرار ندارد.",
                shrekAgent
            );
            yield break;
        }

        isChasing = false;
        shrekAgent.isStopped = true;
        shrekAgent.ResetPath();

        shrekAnimator.CrossFade(
            standStateName,
            transitionDuration,
            0
        );

        float standDuration = standFrames / animationFrameRate;
        yield return new WaitForSeconds(standDuration);

        ResetInterruptionTriggers();

        shrekAnimator.CrossFade(
            runStateName,
            transitionDuration,
            0
        );

        // همان لحظه‌ای که Run شروع می‌شود، پتک یک‌بار به دست راست منتقل می‌شود
        // و دیگر به محل قبلی برنمی‌گردد.
        AttachWeaponToRightHand();

        shrekAgent.stoppingDistance = stoppingDistance;
        shrekAgent.isStopped = false;

        isChasing = true;
        nextDestinationUpdateTime = 0f;
    }

    private void AttachWeaponToRightHand()
    {
        if (weaponAttached)
            return;

        if (chaseWeapon == null)
        {
            Debug.LogWarning(
                "ShrekChaseTrigger: Chase Weapon تنظیم نشده است.",
                this
            );
            return;
        }

        if (rightHand == null)
        {
            Debug.LogWarning(
                "ShrekChaseTrigger: Right Hand تنظیم نشده است.",
                this
            );
            return;
        }

        if (makeWeaponKinematicOnAttach)
        {
            Rigidbody[] weaponRigidbodies =
                chaseWeapon.GetComponentsInChildren<Rigidbody>(true);

            foreach (Rigidbody weaponBody in weaponRigidbodies)
            {
                weaponBody.linearVelocity = Vector3.zero;
                weaponBody.angularVelocity = Vector3.zero;
                weaponBody.useGravity = false;
                weaponBody.isKinematic = true;
            }
        }

        // World scale هنگام تغییر Parent حفظ می‌شود.
        chaseWeapon.SetParent(rightHand, true);

        chaseWeapon.localPosition = weaponLocalPosition;
        chaseWeapon.localRotation =
            Quaternion.Euler(weaponLocalEulerAngles);

        weaponAttached = true;
    }

    private void Update()
    {
        if (Searching || !isChasing ||
            shrekAgent == null ||
            player == null ||
            !shrekAgent.isOnNavMesh)
        {
            return;
        }

        if (Time.time < nextDestinationUpdateTime)
            return;

        nextDestinationUpdateTime =
            Time.time + destinationUpdateInterval;

        if (!shrekAgent.isOnOffMeshLink)
            shrekAgent.SetDestination(Cellar ? Cellar.Goal : player.position);
    }
}