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

    [Header("Chase")]
    [SerializeField, Min(0.05f)] private float destinationUpdateInterval = 0.1f;
    [SerializeField, Min(0f)] private float stoppingDistance = 1.5f;

    private bool hasTriggered;
    private bool isChasing;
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
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered || player == null)
            return;

        bool playerEntered =
            other.transform == player ||
            other.transform.IsChildOf(player);

        if (!playerEntered)
            return;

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

        shrekAgent.stoppingDistance = stoppingDistance;
        shrekAgent.isStopped = false;

        isChasing = true;
        nextDestinationUpdateTime = 0f;
    }

    private void Update()
    {
        if (!isChasing ||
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

        shrekAgent.SetDestination(player.position);
    }
}
