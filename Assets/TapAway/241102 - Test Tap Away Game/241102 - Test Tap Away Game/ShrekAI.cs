using UnityEngine;
using UnityEngine.AI;

public class ShrekAI : MonoBehaviour
{
    [Header("AI Settings")]
    public float walkRadius = 10f;
    public float detectionRange = 10f;
    public float chaseSpeed = 0.8f;
    public float walkSpeed = 0.3f;

    [Header("Animation Settings")]
    public Animator animator;                  // Animator کاراکتر
    public string speedParameter = "Speed";    // نام پارامتر Blend Tree
    public float animationDampTime = 0.15f;    // برای نرمی Blend بین Walk/Run

    [Header("Audio Settings")]
    public AudioSource audioSource;            // منبع صدا
    public AudioClip walkClip;                 // صدای پیاده‌روی
    public AudioClip runClip;                  // صدای دویدن

    [Header("Player Reference")]
    public Transform player;

    private NavMeshAgent agent;
    private bool isChasing = false;
    private Vector3 randomDestination;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }

        PickNewDestination();
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= detectionRange)
            ChasePlayer();
        else
            Patrol();

        UpdateAnimator();
        UpdateAudio();
    }

    void Patrol()
    {
        if (isChasing)
        {
            isChasing = false;
            agent.speed = walkSpeed;
        }

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
            PickNewDestination();
    }

    void ChasePlayer()
    {
        if (!isChasing)
        {
            isChasing = true;
            agent.speed = chaseSpeed;
        }

        agent.SetDestination(player.position);
    }

    void PickNewDestination()
    {
        Vector3 randomDir = Random.insideUnitSphere * walkRadius + transform.position;

        if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, walkRadius, NavMesh.AllAreas))
        {
            randomDestination = hit.position;
            agent.SetDestination(randomDestination);
        }
    }

    void UpdateAnimator()
    {
        if (animator == null || agent == null) return;

        float targetSpeed = isChasing ? chaseSpeed : walkSpeed;
        float currentSpeed = agent.velocity.magnitude;

        float speedRatio = Mathf.Clamp01(currentSpeed / targetSpeed);

        animator.SetFloat(speedParameter, speedRatio, animationDampTime, Time.deltaTime);
    }

    void UpdateAudio()
    {
        if (audioSource == null) return;

        if (isChasing)
        {
            if (audioSource.clip != runClip)
            {
                audioSource.clip = runClip;
                audioSource.Play();
            }
        }
        else
        {
            if (audioSource.clip != walkClip)
            {
                audioSource.clip = walkClip;
                audioSource.Play();
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, walkRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
