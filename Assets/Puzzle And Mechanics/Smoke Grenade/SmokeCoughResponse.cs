using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent))]
[DefaultExecutionOrder(500)]
public sealed class SmokeCoughResponse : MonoBehaviour
{
    [Header("Recovery after the last cloud")]
    [SerializeField, Min(0f)] private float minimumTail = 2f;
    [SerializeField, Min(0f)] private float maximumTail = 4f;
    [SerializeField, Min(.1f)] private float accelerationTime = 2.5f;
    private HammerEncounter combat;
    private float lastContact, tail, originalSpeed, resumeAt;
    private bool ramping;
    private float Remaining => lastContact + tail - Time.time;
    // Peaks of the two coughing bouts in GuardCough.wav.
    private static readonly float[] Beats = { .23f, .69f, 1.14f, 1.8f, 2.43f, 4.08f, 4.56f, 5.22f, 5.68f };
    private static readonly HashSet<SmokeCoughResponse> Active = new HashSet<SmokeCoughResponse>();

    [SerializeField] private Animator body;
    [SerializeField] private Transform spine, upperRig;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private ShrekChaseTrigger chase;
    [SerializeField] private Behaviour look, ik;
    [SerializeField] private AudioSource runAudio;
    [SerializeField, Range(0, 55)] private float bendDegrees = 31f;
    [SerializeField] private AudioClip cough;
    [SerializeField] private LayerMask walls = Physics.DefaultRaycastLayers;

    private AudioSource voice;
    private float started, savedSpeed, runVolume;
    private bool bent, wasLooking, wasSolving, wasRotating;
    private Quaternion basePose, upperPose;
    private Vector3 upperPosition;
    public bool IsCoughing { get; private set; }

    private void Awake()
    {
        if (!agent) agent = GetComponent<NavMeshAgent>();
        if (!body) body = GetComponent<Animator>();
        if (!cough) cough = Resources.Load<AudioClip>("GuardCough");
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.dopplerLevel = 0f;
        voice.minDistance = 4f;
        voice.maxDistance = 24f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.clip = cough;
        if (chase && body && agent)
        {
            combat = gameObject.AddComponent<HammerEncounter>();
            combat.Bind(chase, agent, body, spine, upperRig, look, ik, runAudio);
        }
    }

    private void OnEnable()
    {
        Active.Add(this);
        if (combat) combat.enabled = true;
    }
    private void OnDisable()
    {
        Active.Remove(this);
        if (combat) combat.enabled = false;
        StopCough();
        FinishRamp();
    }

    internal static void CheckCloud(Vector3 origin, float radius)
    {
        foreach (var npc in Active)
        {
            if (!npc || !npc.agent || !npc.agent.isActiveAndEnabled ||
                !npc.agent.isOnNavMesh || !npc.chase || !npc.chase.IsChasing) continue;
            Vector3 delta = npc.transform.position - origin;
            if (Mathf.Abs(delta.y) > 2f) continue;
            delta.y = 0;
            if (delta.sqrMagnitude > radius * radius) continue;
            if (Physics.Raycast(origin + Vector3.up, delta.normalized, out var hit,
                delta.magnitude, npc.walls, QueryTriggerInteraction.Ignore) &&
                !hit.collider.transform.IsChildOf(npc.transform)) continue;
            npc.Expose();
        }
    }

    private void Expose()
    {
        float now = Time.time;
        if (!IsCoughing && combat) combat.Interrupt();
        if (!IsCoughing && agent.isStopped) return;
        // Every overlapping cloud refreshes the same contact. Roll once per exposure.
        if (!IsCoughing || now - lastContact > .25f)
            tail = Random.Range(minimumTail, Mathf.Max(minimumTail, maximumTail));
        lastContact = now;
        if (IsCoughing) return;

        FinishRamp();
        originalSpeed = agent.speed;
        started = Time.time;
        IsCoughing = true;
        wasRotating = agent.updateRotation;
        agent.updateRotation = false;
        agent.isStopped = true;
        wasLooking = look && look.enabled;
        wasSolving = ik && ik.enabled;
        if (wasLooking) look.enabled = false;
        if (wasSolving) ik.enabled = false;
        if (body) { savedSpeed = body.speed; body.speed = 0f; }
        if (runAudio) { runVolume = runAudio.volume; runAudio.volume *= .1f; }
        voice.volume = 1f;
        PlayBout();
    }

    private void PlayBout()
    {
        if (!voice.clip) return;
        voice.pitch = Random.Range(.84f, .96f);
        voice.Play();
    }

    private void Update()
    {
        if (!IsCoughing) RestorePose();
        if (combat) combat.CheckWardrobes(IsCoughing);
        if (!IsCoughing && combat)
        {
            if (combat.Busy)
            {
                combat.Tick();
                if (!combat.Busy && ramping) resumeAt = Time.time;
                return;
            }
            if (!ramping)
            {
                combat.Tick();
                return;
            }
        }
        if (ramping)
        {
            float u = Mathf.SmoothStep(0f, 1f, (Time.time - resumeAt) / Mathf.Max(.1f, accelerationTime));
            if (agent) agent.speed = originalSpeed * u;
            if (body) body.speed = savedSpeed * Mathf.Lerp(.16f, 1f, u);
            if (runAudio) runAudio.volume = runVolume * Mathf.Lerp(.1f, 1f, u);
            if (u >= 1f)
            {
                FinishRamp();
                if (combat) combat.Boost();
            }
            return;
        }

        if (!IsCoughing) return;
        RestorePose();
        if (Remaining <= 0f)
        {
            StopCough();
            if (combat) combat.Rage();
            agent.speed = 0f;
            ramping = true;
            resumeAt = Time.time + (combat ? HammerEncounter.RageLength : 0f);
            if (!combat && body) body.speed = savedSpeed * .16f;
            if (!combat && runAudio) runAudio.volume = runVolume * .1f;
            return;
        }
        if (Time.timeScale <= 0f) return;
        voice.volume = Mathf.SmoothStep(0f, 1f, Remaining / .55f);
        if (!voice.isPlaying && !AudioListener.pause && Remaining > .38f) PlayBout();
    }

    private void FinishRamp()
    {
        if (!ramping) return;
        if (agent) agent.speed = originalSpeed;
        if (body) body.speed = savedSpeed;
        if (runAudio) runAudio.volume = runVolume;
        ramping = false;
    }

    private void LateUpdate()
    {
        float arch=chase && chase.Cellar ? chase.Cellar.Arch : 0f;
        if ((!IsCoughing && arch<=0f) || !spine) return;
        float t = voice.isPlaying ? voice.time : -1f;
        float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min((Time.time - started) / .32f, Remaining / .85f));
        float pulse = 0f;
        foreach (float at in Beats)
        {
            float x = (t - at) / .116f;
            pulse += Mathf.Exp(-x * x);
        }
        float pitch=IsCoughing ? weight*(bendDegrees+10f*pulse+
            1.8f*Mathf.Sin((Time.time-started)*5f)) : 0f;
        var rotation=Quaternion.AngleAxis(Mathf.Max(pitch,arch*54f), transform.right);
        basePose = spine.localRotation;
        // Face, shoulders and weapon are on a separate rig branch.
        // Rotate both branches about the same lumbar pivot.
        if (upperRig)
        {
            upperPosition = upperRig.localPosition;
            upperPose = upperRig.localRotation;
            upperRig.SetPositionAndRotation(spine.position + rotation * (upperRig.position - spine.position),
                rotation * upperRig.rotation);
        }
        spine.rotation = rotation * spine.rotation;
        bent = true;
    }

    private void RestorePose()
    {
        if (!bent) return;
        if (spine) spine.localRotation = basePose;
        if (upperRig) upperRig.SetLocalPositionAndRotation(upperPosition, upperPose);
        bent = false;
    }

    private void StopCough()
    {
        if (!IsCoughing) return;
        RestorePose();
        if (voice) voice.Stop();
        if (runAudio) runAudio.volume = runVolume;
        if (body) body.speed = savedSpeed;
        if (ik) ik.enabled = wasSolving;
        if (look) look.enabled = wasLooking;
        if (agent)
        {
            agent.updateRotation = wasRotating;
            if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = false;
        }
        IsCoughing = false;
    }
}
