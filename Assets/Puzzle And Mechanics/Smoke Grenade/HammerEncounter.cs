using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using GameCreator.Runtime.Characters;

// Driven by SmokeCoughResponse so entering smoke has priority over a pending strike.
[DefaultExecutionOrder(3000)]
[DisallowMultipleComponent]
public sealed class HammerEncounter : MonoBehaviour
{
    private WardrobeDirector hiding;
    internal WardrobeDirector Corridor => hiding;
    private bool execution, finalRoomExecution;
    private enum Phase { Hunt, Rage, Attack, Down }
    public const float RageLength = 2.34f;
    private const float SlamAt = 1.52f, HitAt = .83f, SwingLength = 1.59f;
    private const float Reach = 1.88f, BoostSeconds = 5f;
    private Phase phase;
    public bool Busy => phase != Phase.Hunt;
    private ShrekChaseTrigger chase;
    private Transform target, spine, upper, arm, elbow, hand, weapon;
    private Character player;
    private Animator body;
    private Behaviour look, ik, heldInventory;
    private NavMeshAgent agent;
    private AudioSource run, world, close, breath, pulse;
    private AudioClip roar, wind, slam, hit, fall;
    private float nextAttack, start, boostUntil, normalSpeed, animSpeed, runLevel, lastHit;
    private float swingSpeed, swingAcceleration;
    private bool trackingSwing;
    private float shakeAt = -20f, shakePower, shakeDuration, tiltSign;
    private bool rotated, looking, solving, swung, struck, posed, boosted, controlled, fallen;
    private int wounds;
    private float recovery, healthySpeed, healthyHeight, savedStop, nextHaunt, ceiling;
    private bool slowed, hunting;
    private int previousHaunt = -1;
    private AudioSource haunt;
    private AudioClip[] calls;
    private MeshFilter hammerMesh;
    private readonly RaycastHit[] roofHits = new RaycastHit[48];
    private Vector3 previousTarget, velocity, fallStart;
    private Quaternion fallRotation;
    private float Injury => wounds == 1 ? 1f - Ease((Time.time-lastHit)/Mathf.Max(.01f,recovery)) : 0f;
    private float SeatedEyeY => target.position.y + .025f +
        (slowed && player && player.Motion != null ? (healthyHeight - player.Motion.Height)*.5f : 0f);
    private float Dip => Injury * Ease((Time.time-lastHit)/.39f);
    private Vector3 attackForward, upperPos, weaponAxis, floorPose;
    private Quaternion spineRot, upperRot, armRot, elbowRot, handRot, floorRot;
    private Camera view;
    private Texture2D stains;
    private bool cameraChanged;
    private Vector3 cameraPosition;
    private Quaternion cameraRotation;

    public void Bind(ShrekChaseTrigger owner, NavMeshAgent mover, Animator animator,
        Transform lumbar, Transform torso, Behaviour gaze, Behaviour solver, AudioSource running)
    {
        chase = owner; target = owner.PursuitTarget; weapon = owner.Hammer;
        body = animator; agent = mover; spine = lumbar; upper = torso;
        look = gaze; ik = solver; run = running;
        if (target) player = target.GetComponent<Character>();
        foreach (Transform bone in GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "DEF-upper_arm.R") arm = bone;
            if (bone.name == "DEF-forearm.R") elbow = bone;
            if (bone.name == "DEF-hand.R") hand = bone;
        }
        hammerMesh = weapon ? weapon.GetComponentInChildren<MeshFilter>(true) : null;
        haunt = Source(true);
        calls = new[] { Clip("Haunt0"), Clip("Haunt1"), Clip("Haunt2") };
        world = Source(true); close = Source(false);
        breath = Source(false); pulse = Source(false);
        roar = Clip("Roar"); wind = Clip("Swing"); slam = Clip("Slam");
        hit = Clip("Hit"); fall = Clip("Fall");
        breath.clip = Clip("Breath"); pulse.clip = Clip("Pulse");
        breath.loop = pulse.loop = true;
        view = Camera.main;
        stains = BuildStains();
        if (player && gameObject.scene.name == "Shrek Play Room")
            hiding = new WardrobeDirector(player,chase,agent);
    }

    private AudioSource Source(bool spatial)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = spatial ? 1f : 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 4f; src.maxDistance = 27f; src.dopplerLevel = 0f;
        return src;
    }

    private static AudioClip Clip(string key) => Resources.Load<AudioClip>("ImpactFX_" + key);
    private static void Play(AudioSource src, AudioClip sound, float volume)
    {
        if (src && sound) src.PlayOneShot(sound, volume);
    }

    public void Boost()
    {
        if (boosted || !agent || !chase.IsChasing) return;
        normalSpeed = agent.speed;
        agent.speed = normalSpeed * 1.3f;
        boostUntil = Time.time + BoostSeconds;
        boosted = true;
    }

    private void ClearBoost()
    {
        if (boosted && agent)
        {
            if (trackingSwing) swingSpeed = normalSpeed;
            agent.speed = normalSpeed;
        }
        boosted = false;
    }

    public void Interrupt()
    {
        if (phase == Phase.Down) return;
        ClearBoost();
        if (!Busy) return;
        world.Stop();
        Release();
    }

    public void Rage()
    {
        Begin(Phase.Rage);
        Play(world, roar, 1f);
    }

    private void Begin(Phase action)
    {
        if (haunt) haunt.Stop();
        savedStop = agent.stoppingDistance;
        if (action == Phase.Attack)
        {
            agent.stoppingDistance = .94f;
            if (!execution && !finalRoomExecution)
            {
                swingSpeed = agent.speed;
                swingAcceleration = agent.acceleration;
                trackingSwing = true;
                agent.acceleration = Mathf.Max(swingAcceleration, 14f);
            }
        }
        phase = action; start = Time.time; struck = swung = false;
        rotated = agent.updateRotation;
        agent.updateRotation = false;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = action == Phase.Rage;
        animSpeed = body.speed; body.speed = 0;
        if (run) { runLevel = run.volume; run.volume *= .07f; }
        looking = look && look.enabled; solving = ik && ik.enabled;
        if (looking) look.enabled = false;
        if (solving) ik.enabled = false;
        attackForward = transform.forward;
        if (action == Phase.Attack)
        {
            Vector3 dir = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
            if (dir.sqrMagnitude > .001f) attackForward = dir.normalized;
        }
        // Use the largest axis of the actual mesh, oriented toward the weighted end.
        weaponAxis = Vector3.forward;
        if (weapon)
        {
            var mf = weapon.GetComponentInChildren<MeshFilter>();
            if (mf && mf.sharedMesh)
            {
                var center = weapon.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));
                if (center.sqrMagnitude > .00001f) weaponAxis = center.normalized;
            }
        }
    }

    private void EndTracking()
    {
        if (!trackingSwing) return;
        trackingSwing = false;
        if (!agent) return;
        agent.speed = swingSpeed;
        agent.acceleration = swingAcceleration;
    }

    private void Release()
    {
        EndTracking();
        RestoreBones();
        if (agent)
        {
            agent.stoppingDistance = savedStop;
            agent.updateRotation = rotated;
            if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = false;
        }
        if (body) body.speed = animSpeed;
        if (run) run.volume = runLevel;
        if (look) look.enabled = looking;
        if (ik) ik.enabled = solving;
        execution=finalRoomExecution=false;
        phase = Phase.Hunt;
    }

    private bool InReach(float range, float facing)
    {
        if(CardboardEscapeController.EndingInProgress ||
           (hiding!=null && hiding.FinalRoomBlocksCombat) ||
           (chase.Cellar && chase.Cellar.Sealed))return false;
        Vector3 origin = transform.position + Vector3.up * 1.12f;
        Vector3 delta = target.position - origin;
        if (Mathf.Abs(delta.y) > 1.18f) return false;
        Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
        if (flat.sqrMagnitude > range * range ||
            (flat.sqrMagnitude > .01f && Vector3.Dot(transform.forward, flat.normalized) < facing))
            return false;
        foreach (var h in Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Transform root = h.collider.transform;
            if (!root.IsChildOf(transform) && !root.IsChildOf(target)) return false;
        }
        return true;
    }

    public void Tick()
    {
        RestoreBones();
        if (Time.timeScale <= 0 || phase == Phase.Down || CardboardEscapeController.EndingInProgress) return;
        if (boosted && Time.time >= boostUntil) ClearBoost();
        if (wounds != 2 && (!chase || !chase.IsChasing || !target || !agent.isActiveAndEnabled || !agent.isOnNavMesh))
        {
            Interrupt();
            return;
        }
        if (phase==Phase.Attack && !execution && hiding!=null && hiding.FinalRoomBlocksCombat)
        {
            Interrupt();
            return;
        }
        if (!Busy)
        {
            if (hiding != null && hiding.BlocksCombat)
            {
                if (hiding.Executing)
                {
                    execution = true;
                    Begin(Phase.Attack);
                    agent.isStopped = true;
                    transform.rotation = Quaternion.LookRotation(attackForward);
                }
                return;
            }
            if (!agent.isOnOffMeshLink && Time.time >= nextAttack && InReach(Reach, .42f))
            {
                finalRoomExecution=hiding!=null && hiding.FinalRoomExecution;
                Begin(Phase.Attack);
            }
            return;
        }
        float t = Time.time - start;
        bool rage = phase == Phase.Rage;
        float at = rage ? SlamAt : HitAt;
        if (!rage && !struck && !execution)
        {
            // Close the gap along the NavMesh through contact. Lead only the aim,
            // never the destination, so a turn around a wall can still dodge a hit.
            if (trackingSwing && !agent.isOnOffMeshLink)
            {
                Vector3 offset = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
                float away = Vector3.Dot(velocity, offset.normalized);
                agent.speed = swingSpeed + Mathf.Clamp(away, 0f, chase.AttackExtraSpeed);
                agent.SetDestination(target.position);
            }
            if (t < HitAt - .045f)
            {
                Vector3 lead = Vector3.ClampMagnitude(velocity * Mathf.Min(.23f, HitAt-t), .46f);
                Vector3 aim = Vector3.ProjectOnPlane(target.position + lead - transform.position, Vector3.up);
                if (aim.sqrMagnitude > .001f) attackForward = aim.normalized;
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(attackForward), 480f * Time.deltaTime);
            }
            else
            {
                if (!trackingSwing) agent.isStopped = true;
                attackForward = Vector3.RotateTowards(transform.forward,attackForward,.52f,0f);
            }
        }
        if (!swung && t >= at - .32f)
        {
            swung = true;
            Play(world, wind, .76f);
        }
        if (!struck && t >= at)
        {
            struck = true;
            EndTracking();
            if (!rage && !agent.isOnOffMeshLink) agent.isStopped = true;
            if (rage)
            {
                Play(world, slam, .95f);
                float distance = Vector3.Distance(transform.position, target.position);
                Shake(.88f * Mathf.Clamp01(1f - distance / 19f), .49f);
            }
            else if (execution)
            {
                hiding.Fatal(out var eye,out var angle);
                // A breach is lethal even at full health. Reuse the existing fall and audio.
                wounds=1;
                Wound();
                fallStart=eye; fallRotation=angle;
                floorPose=new Vector3(eye.x,GroundY()+.27f,eye.z);
                floorRot=angle;
                if (player) player.IsDead=true;
            }
            else if (InReach(Reach + .23f, .55f))
            {
                if(finalRoomExecution && hiding!=null && hiding.FinalRoomExecution)
                {
                    // One lethal strike after physically breaching the
                    // witnessed room. Keep the existing camera, fall, audio,
                    // blood overlay and GameCreator death handling.
                    wounds=1;Wound();
                    if(player)player.IsDead=true;
                }
                else Wound();
            }
            else Play(world, slam, .44f);
        }
        if (t < (rage ? RageLength : SwingLength)) return;
        if (wounds == 2)
        {
            phase = Phase.Down; chase.EndPursuit();
            agent.ResetPath(); ClearBoost();
            return;
        }
        nextAttack = Mathf.Max(nextAttack, Time.time + .42f);
        Release();
    }

    private void Wound()
    {
        if (wounds == 1)
        {
            if (!view) view = Camera.main;
            if (view)
            {
                fallStart = view.transform.position;
                fallStart.y = Mathf.Lerp(fallStart.y, Mathf.Min(fallStart.y,SeatedEyeY),Dip);
                fallRotation = view.transform.rotation * Quaternion.Euler(4f*Dip,0,tiltSign*3f*Dip);
            }
            RestoreMovement();
        }
        wounds++;
        lastHit = Time.time;
        tiltSign = Vector3.Dot(target.right, transform.position - target.position) < 0 ? 1f : -1f;
        Play(close, hit, .94f);
        Shake(wounds == 1 ? 1.05f : 1.45f, .42f);
        if (wounds == 1)
        {
            nextAttack = lastHit + 3.25f;
            recovery = Random.Range(3f,7f);
            if (player && player.Motion != null)
            {
                healthySpeed = player.Motion.LinearSpeed;
                healthyHeight = chase.Cellar && chase.Cellar.Duck ? chase.Cellar.NormalHeight : player.Motion.Height;
                slowed = true;
                player.Motion.LinearSpeed = healthySpeed * .5f;
            }
            pulse.pitch = 1f;
            breath.volume = .32f; pulse.volume = .28f;
            if (breath.clip) breath.Play();
            if (pulse.clip) pulse.Play();
            return;
        }
        chase.EndPursuit();
        ClearBoost();
        if (run) run.volume = 0f;
        var inventory = target.GetComponent("SmokeGrenadeInventory") as Behaviour;
        if (inventory && inventory.enabled)
        {
            heldInventory = inventory;
            heldInventory.enabled = false;
        }
        if (player && player.Player != null)
        {
            controlled = player.Player.IsControllable;
            player.Player.IsControllable = false;
        }
        if (!view) view = Camera.main;
        if (view)
        {
            floorPose = view.transform.position;
            floorRot = Quaternion.Euler(0f, view.transform.eulerAngles.y, 0f);
            floorPose.y = GroundY() + .2f;
        }
    }

    private float GroundY()
    {
        float y = target.position.y - 1f;
        float nearest = 2.1f;
        foreach (var h in Physics.RaycastAll(target.position, Vector3.down, 2.1f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.distance < nearest && !h.transform.IsChildOf(target) &&
                !h.transform.IsChildOf(transform) && h.normal.y > .5f)
            { nearest = h.distance; y = h.point.y; }
        }
        return y;
    }

    private void Shake(float power, float duration)
    {
        shakeAt = Time.time; shakePower = power; shakeDuration = duration;
    }

    private static float Ease(float value) => Mathf.SmoothStep(0, 1, value);

    private void RestoreMovement()
    {
        if (slowed && player && player.Motion != null)
        {
            player.Motion.LinearSpeed = healthySpeed;
            player.Motion.Height = healthyHeight;
            if (chase && chase.Cellar) chase.Cellar.UpdateRecoveredHeight(healthyHeight);
        }
        slowed = false;
    }

    private bool masked, savedLook, savedSolver;
    private void RestoreGaze()
    {
        if (!masked) return;
        if (look) look.enabled=savedLook;
        if (ik) ik.enabled=savedSolver;
        masked=false;
    }

    internal void CheckWardrobes(bool coughing)
    {
        if (hiding==null) return;
        if (!view) view=Camera.main;
        hiding.Frame(view,Busy,wounds==2);
        if (Busy || coughing) return;
        if (!hiding.Searching) RestoreGaze();
        else if (!masked)
        {
            savedLook=look && look.enabled;
            savedSolver=ik && ik.enabled;
            if (look) look.enabled=false;
            if (ik) ik.enabled=false;
            masked=true;
        }
    }

    private void Update()
    {

        // Continue recovery even while smoke keeps the pursuer occupied.
        if (wounds == 1)
        {
            float severity = Injury;
            if (slowed && player && player.Motion != null)
            {
                player.Motion.LinearSpeed = healthySpeed * (1f - .5f * severity);
                // UnitDriverController offsets the centre by half the height change to keep feet planted.
                player.Motion.Height = Mathf.Lerp(healthyHeight, Mathf.Max(healthyHeight*.62f,
                    player.Motion.Radius*2f+.05f), Dip);
                if (chase && chase.Cellar) chase.Cellar.UpdateRecoveredHeight(player.Motion.Height);
            }
            breath.volume = .32f * severity;
            pulse.volume = .28f * severity;
            if (severity <= 0 && (slowed || breath.isPlaying || pulse.isPlaying))
            {
                RestoreMovement();
                breath.Stop(); pulse.Stop();
            }
        }
        if (!target || !chase || !chase.IsChasing || Time.timeScale <= 0f)
        {
            hunting = false;
            if (haunt && haunt.isPlaying) haunt.Stop();
            return;
        }
        if (!hunting)
        {
            hunting = true; previousTarget = target.position; velocity = Vector3.zero;
            nextHaunt = Time.time + Random.Range(.6f,2.2f);
        }
        Vector3 raw = (target.position-previousTarget)/Mathf.Max(.001f,Time.deltaTime);
        previousTarget = target.position;
        velocity = Vector3.Lerp(velocity,Vector3.ClampMagnitude(raw,7f),1f-Mathf.Exp(-16f*Time.deltaTime));
        if (Busy || (hiding!=null && hiding.Searching) || !agent.isActiveAndEnabled || !agent.isOnNavMesh || agent.isStopped || agent.speed < .3f)
        {
            if (haunt.isPlaying) haunt.Stop();
            nextHaunt = Mathf.Max(nextHaunt,Time.time+1.2f);
            return;
        }
        if (Time.time < nextHaunt || haunt.isPlaying || (target.position-transform.position).sqrMagnitude > 400f) return;
        int index = previousHaunt < 0 ? Random.Range(0,3) : (previousHaunt + Random.Range(1,3)) % 3;
        previousHaunt = index;
        haunt.pitch = Random.Range(.83f,1.02f);
        Play(haunt,calls[index],Random.Range(.36f,.56f) * (index == 2 ? .6f : 1f));
        nextHaunt = Time.time + Random.Range(6f,13f);
    }

    private void LateUpdate()
    {
        if (hiding!=null && !Busy) hiding.PullDoor();
        if (phase == Phase.Attack || phase == Phase.Rage || phase == Phase.Down)
            SwingPose();
        if (wounds != 2) return;
        if (player && player.Player != null) player.Player.IsControllable = false;
        float elapsed = Time.time - lastHit;
        if (!fallen && elapsed >= .57f)
        {
            fallen = true;
            Play(close, fall, .94f);
            Shake(.68f, .25f);
        }
        breath.volume = .32f * (1 - Ease(elapsed / 2.4f));
        pulse.pitch = Mathf.Lerp(1f, .6f, Ease(elapsed / 3f));
        pulse.volume = .38f * (1 - Ease(elapsed / 5f));
        if (elapsed > 5f && pulse.isPlaying) { pulse.Stop(); breath.Stop(); }
        if (elapsed >= 5f && gameObject.scene.name == "Shrek Play Room" && Keyboard.RequestRetry())
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
    }

    private void SwingPose()
    {
        RestoreBones();
        if (!arm || !elbow || !hand || !spine || !upper || !weapon) return;
        bool rage = phase == Phase.Rage;
        float at = rage ? SlamAt : HitAt;
        float t = Time.time - start;
        float lift = Ease(t / (at - .34f));
        float strike = Ease((t - at + .34f) / .34f);
        float fade = wounds == 2 ? 0f : Ease((t - at - .14f) / .58f);
        float w = lift * (1f - fade);
        if (w <= 0) return;
        spineRot = spine.localRotation;
        upperPos = upper.localPosition; upperRot = upper.localRotation;
        armRot = arm.localRotation; elbowRot = elbow.localRotation; handRot = hand.localRotation;
        posed = true;
        float recoil = Mathf.Sin((t-at)*28f) * Mathf.Exp(-Mathf.Max(0,t-at)*10f) * strike;
        float pitch = Mathf.Lerp(-14f, rage ? 39f : 23f, strike) + recoil*4f;
        Quaternion lean = Quaternion.AngleAxis(pitch*w, transform.right) *
                          Quaternion.AngleAxis(Mathf.Lerp(17f,-11f,strike)*w,Vector3.up);
        upper.SetPositionAndRotation(spine.position + lean*(upper.position-spine.position), lean*upper.rotation);
        spine.rotation = lean * spine.rotation;

        // Solve the two arm segments with an outward pole. Keep the hand on the grip.
        Vector3 shoulder = arm.position;
        Vector3 right = transform.right, forward = transform.forward, up = Vector3.up;
        float a = Vector3.Distance(shoulder, elbow.position);
        float b = Vector3.Distance(elbow.position, hand.position);
        if (a < .001f || b < .001f) return;
        ceiling = CeilingHeight();
        float room = Mathf.Clamp01((ceiling - shoulder.y - .75f)/1.5f);
        Vector3 high = (right*.27f + up*Mathf.Lerp(-.32f,.95f,room) +
            forward*Mathf.Lerp(.93f,.11f,room)).normalized;
        Vector3 low = (forward*(rage ? .66f : .93f) - up*(rage ? .78f : .35f) - right*.26f).normalized;
        Vector3 aim = Vector3.Slerp(high, low, strike);
        float length = Mathf.Clamp((a+b)*Mathf.Lerp(.72f,.98f,strike),Mathf.Abs(a-b)+.0001f,a+b);
        float along = (a*a - b*b + length*length)/(2f*length);
        Vector3 pole = Vector3.ProjectOnPlane(right - up*.48f,aim).normalized;
        Vector3 bend = shoulder + aim*along + pole*Mathf.Sqrt(Mathf.Max(0f,a*a - along*along));
        Vector3 grip = shoulder + aim*length;
        Quaternion armGoal = Quaternion.FromToRotation(elbow.position-shoulder, bend-shoulder)*arm.rotation;
        arm.rotation = Quaternion.Slerp(arm.rotation,armGoal,w);
        Quaternion elbowGoal = Quaternion.FromToRotation(hand.position-elbow.position,grip-elbow.position)*elbow.rotation;
        elbow.rotation = Quaternion.Slerp(elbow.rotation,elbowGoal,w);
        Vector3 tip = rage ? transform.position + forward*1.04f + up*.32f :
            transform.position + forward*1.53f + up*(1.28f - .41f*Dip);
        if (!rage)
        {
            Vector3 aimed = Vector3.RotateTowards(forward,attackForward,.52f,0f);
            tip = transform.position + aimed*1.53f + up*(1.28f-.41f*Dip);
        }
        Vector3 raised = Vector3.Slerp((forward+up*.18f).normalized,(up-forward*.54f).normalized,room);
        Vector3 axis = Vector3.Slerp(raised,(tip-weapon.position).normalized,strike);
        Quaternion wrist = Quaternion.FromToRotation(weapon.TransformDirection(weaponAxis),axis)*hand.rotation;
        hand.rotation = Quaternion.Slerp(hand.rotation,wrist,w);
        LimitHammer();
    }

    private float CeilingHeight()
    {
        // Sweep up from chest level over the whole swing, including the backswing.
        Vector3 basePoint = transform.position + Vector3.up * 1.04f + transform.forward * .28f;
        int count = Physics.BoxCastNonAlloc(basePoint, new Vector3(1.25f,.025f,1.85f),
            Vector3.up, roofHits, transform.rotation, 4f, ~0, QueryTriggerInteraction.Ignore);
        float limit = float.PositiveInfinity;
        for (int i=0;i<count;i++)
        {
            RaycastHit h = roofHits[i];
            if (h.distance <= .001f || h.normal.y > -.32f ||
                h.transform.IsChildOf(transform) || h.transform.IsChildOf(target)) continue;
            limit = Mathf.Min(limit,basePoint.y + .025f + h.distance - .09f);
        }
        // For a single-sided roof whose triangles face up, check from above as well.
        if (float.IsInfinity(limit))
        {
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up*5.1f,Vector3.down,
                roofHits,3.65f,~0,QueryTriggerInteraction.Ignore);
            for (int i=0;i<n;i++)
            {
                var h = roofHits[i];
                if (!(h.collider is MeshCollider) || h.normal.y < .32f ||
                    h.transform.IsChildOf(transform) || h.transform.IsChildOf(target)) continue;
                limit = Mathf.Min(limit,h.point.y-.09f);
            }
        }
        return limit;
    }

    private float HighestPoint()
    {
        Bounds b = hammerMesh.sharedMesh.bounds;
        Matrix4x4 m = hammerMesh.transform.localToWorldMatrix;
        Vector3 ext = b.extents;
        return m.MultiplyPoint3x4(b.center).y + Mathf.Abs(m.m10)*ext.x +
            Mathf.Abs(m.m11)*ext.y + Mathf.Abs(m.m12)*ext.z;
    }

    private void LimitHammer()
    {
        if (!hammerMesh || !hammerMesh.sharedMesh || float.IsInfinity(ceiling) ||
            HighestPoint() <= ceiling) return;
        // Preserve the grip. Lower the wrist, then the whole arm if the grip is too high.
        for (int pass=0;pass<2;pass++)
        {
            Transform joint = pass == 0 ? hand : arm;
            Quaternion original = joint.rotation;
            Vector3 direction = pass == 0 ? weapon.TransformDirection(weaponAxis) : hand.position-arm.position;
            Vector3 flat = Vector3.ProjectOnPlane(direction,Vector3.up);
            if (flat.sqrMagnitude < .05f || Vector3.Dot(flat,transform.forward)<0f) flat=transform.forward;
            Vector3 lowered = (flat.normalized - Vector3.up*(pass==0 ? .34f : 2.5f)).normalized;
            Quaternion end = Quaternion.FromToRotation(direction,lowered) * original;
            joint.rotation = end;
            if (HighestPoint() > ceiling) continue;
            float lo=0,hi=1;
            for (int step=0;step<9;step++)
            {
                float mid=(lo+hi)*.5f;
                joint.rotation = Quaternion.Slerp(original,end,mid);
                if (HighestPoint() > ceiling) lo=mid; else hi=mid;
            }
            joint.rotation = Quaternion.Slerp(original,end,hi);
            return;
        }
        // Under very low beams keep the weapon level beside the lowered arm.
        hand.rotation = Quaternion.FromToRotation(weapon.TransformDirection(weaponAxis),
            transform.forward - Vector3.up*.32f) * hand.rotation;
    }

    private void RestoreBones()
    {
        if (!posed) return;
        posed = false;
        if (spine) spine.localRotation = spineRot;
        if (upper) upper.SetLocalPositionAndRotation(upperPos,upperRot);
        if (arm) arm.localRotation = armRot;
        if (elbow) elbow.localRotation = elbowRot;
        if (hand) hand.localRotation = handRot;
    }

    // Apply camera offsets for rendering only, without feeding them back to Game Creator.
    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginRender;
        RenderPipelineManager.endCameraRendering += EndRender;
        Camera.onPreCull += Before;
        Camera.onPostRender += After;
    }
    private void BeginRender(ScriptableRenderContext context, Camera camera) => Before(camera);
    private void EndRender(ScriptableRenderContext context, Camera camera) => After(camera);
    private void Before(Camera cam)
    {
        if (!view) view = Camera.main;
        var cellar=chase ? chase.Cellar : null;
        if (cam != view || cameraChanged || ((!cellar || !cellar.Duck) && wounds == 0 && Time.time >= shakeAt + shakeDuration && (hiding==null || !hiding.Occupied))) return;
        cameraChanged = true;
        cameraPosition = cam.transform.position;
        cameraRotation = cam.transform.rotation;
        Vector3 pos = cameraPosition;
        Quaternion rot = cameraRotation;
        float elapsed = Time.time - lastHit;
        float kick = Mathf.Sin(Mathf.Clamp01(elapsed/.43f)*Mathf.PI);
        if (wounds == 1)
        {
            float sink = Dip;
            pos.y = Mathf.Lerp(pos.y, Mathf.Min(pos.y, SeatedEyeY), sink);
            pos.y += Mathf.Sin(Time.time*4.6f)*.012f*sink;
            rot *= Quaternion.Euler(4f*sink-10f*kick,0,tiltSign*(3f*sink+6f*kick));
        }
        else if (wounds == 2)
        {
            float down = Ease(elapsed/.65f);
            pos = Vector3.Lerp(fallStart,floorPose,down);
            pos.y += .043f*Mathf.Sin(Mathf.Clamp01((elapsed-.65f)/.24f)*Mathf.PI);
            rot = Quaternion.Slerp(fallRotation,floorRot*Quaternion.Euler(-6f,0,tiltSign*78f),down);
        }
        if (cellar) cellar.LowerView(ref pos);
        if (hiding!=null) hiding.CameraPose(ref pos,ref rot);
        float age = Time.time - shakeAt;
        float power = shakePower * (1f - Ease(age/Mathf.Max(.01f,shakeDuration)));
        rot *= Quaternion.Euler(Mathf.Sin(age*69f)*2.7f*power,Mathf.Sin(age*88f)*1.2f*power,Mathf.Sin(age*49f)*2f*power);
        cam.transform.SetPositionAndRotation(pos,rot);
    }

    private void After(Camera cam)
    {
        if (cam != view || !cameraChanged) return;
        cam.transform.SetPositionAndRotation(cameraPosition,cameraRotation);
        cameraChanged = false;
    }

    private static Texture2D BuildStains()
    {
        const int size = 512;
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size*size];
        var random = new System.Random(74011);
        for (int y=0; y<size; ++y)
        for (int x=0; x<size; ++x)
        {
            float u = x/511f*2-1, v = y/511f*2-1;
            float grain = Mathf.PerlinNoise(x*.035f,y*.035f);
            float edge = Mathf.Max(Mathf.Abs(u),Mathf.Abs(v));
            float opacity = Ease((edge-.6f+grain*.18f)*2.1f);
            pixels[y*size+x] = new Color( .27f+.22f*grain,.009f,.012f,opacity*.86f);
        }
        for (int i=0; i<700; i++)
        {
            float a = (float)random.NextDouble()*Mathf.PI*2;
            float r = .52f+.65f*Mathf.Sqrt((float)random.NextDouble());
            int cx = (int)(256+255*r*Mathf.Cos(a)), cy = (int)(256+255*r*Mathf.Sin(a));
            float radius = .65f + 11f*Mathf.Pow((float)random.NextDouble(),5);
            float stretch = 1.3f + (float)random.NextDouble();
            int bounds = Mathf.CeilToInt(radius*stretch*1.2f);
            for (int y=Mathf.Max(0,cy-bounds); y<=Mathf.Min(511,cy+bounds); ++y)
            for (int x=Mathf.Max(0,cx-bounds); x<=Mathf.Min(511,cx+bounds); ++x)
            {
                float dx=(x-cx)/radius,dy=(y-cy)/(radius*stretch);
                float d=dx*dx+dy*dy+.29f*Mathf.PerlinNoise(x*.22f,y*.22f);
                if (d<1f) pixels[y*size+x] = new Color(.54f-.31f*d,.009f,.013f,.92f*Ease((1f-d)*5f));
            }
        }
        texture.SetPixels32(pixels); texture.Apply(false,true);
        return texture;
    }

    private void OnGUI()
    {
        if (hiding!=null && wounds<2) hiding.Prompt();
        if (wounds == 0 || (wounds == 1 && Injury <= 0) || !stains || Event.current.type != EventType.Repaint || Time.timeScale == 0f) return;
        Color old = GUI.color;
        Rect screen = new Rect(0,0,Screen.width,Screen.height);
        float age = Time.time - lastHit;
        float beat = .5f+.5f*Mathf.Sin(Time.time*6.83f);
        GUI.color = new Color(.43f,.005f,.007f,.38f*Mathf.Exp(-age*5.4f)+(wounds==2?.14f:0));
        GUI.DrawTexture(screen,Texture2D.whiteTexture);
        GUI.color = new Color(1,1,1,(wounds==1 ? (.35f+beat*.075f)*Injury : .89f+beat*.075f));
        GUI.DrawTexture(screen,stains);
        if (wounds == 2)
        {
            GUI.color = new Color(.58f,.42f,.42f,.57f*Ease(age/.4f));
            GUI.DrawTexture(new Rect(-Screen.width*.125f,-Screen.height*.12f,Screen.width*1.25f,Screen.height*1.25f),stains);
        }
        GUI.color = old;
    }

    private void OnDisable()
    {
        if (view) After(view);
        Camera.onPreCull -= Before;
        Camera.onPostRender -= After;
        RenderPipelineManager.beginCameraRendering -= BeginRender;
        RenderPipelineManager.endCameraRendering -= EndRender;
        ClearBoost();
        if (Busy) Release();
        if (hiding!=null) hiding.Reset();
        RestoreGaze();
        if (wounds==2 && player && player.Player!=null) player.Player.IsControllable = controlled;
        RestoreMovement();
        hunting = false;
        if (haunt) haunt.Stop();
        if (world) world.Stop();
        if (close) close.Stop();
        if (breath) breath.Stop();
        if (pulse) pulse.Stop();
        if (heldInventory) heldInventory.enabled = true;
        heldInventory = null;
        fallen = false;
        wounds = 0;
    }

    private void OnDestroy()
    {
        if (hiding!=null) hiding.Dispose();
        if (stains) Destroy(stains);
    }
}
