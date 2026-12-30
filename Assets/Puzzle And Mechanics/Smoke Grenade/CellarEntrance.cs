using UnityEngine;
using UnityEngine.AI;
using Character=GameCreator.Runtime.Characters.Character;

[DefaultExecutionOrder(3450)]
public sealed class CellarEntrance : MonoBehaviour
{
    Character hero;
    Transform lid;
    CellarSeal seal;
    SawKneel kneel;
    BoxCollider door;
    NavMeshAgent guard;
    ShrekChaseTrigger chase;
    CellarRoom room;
    CellarSceneLayout cellarAudio;
    AudioSource timber,wind;
    ParticleSystem fog;
    Texture2D cloud;
    Material mist;
    GUIStyle prompt;
    Camera view;
    float openedAt, count, ceilingLimit, previousHeight, nextBake;
    bool opening, released, focus, under, onLid, clearing;
    Vector3 from,to;
    float clearStart,clearTime;
    readonly RaycastHit[] hits=new RaycastHit[32];
    const float Turn=.93f, Delay=.34f, Flight=4.55f;
    internal bool Duck => under;
    internal float NormalHeight => previousHeight;
    internal void UpdateRecoveredHeight(float height)
    {
        if(under)previousHeight=height;
    }
    internal Vector3 Goal => (Sealed || reservingStairs) ? room.Top :
        room.Connected && opening ? room.ChaseGoal(hero.Feet,guard.transform.position) : hero.Feet;
    internal float Arch
    {
        get
        {
            if(!opening || !guard.isOnNavMesh || !guard.isOnOffMeshLink)return 0;
            var p=room.Root.InverseTransformPoint(guard.transform.position);
            return Mathf.Abs(p.x)>.95f ? 0 : Mathf.SmoothStep(0,1,1-Mathf.Abs(p.z-1.84f)/1.23f);
        }
    }
    internal void Bind(ShrekChaseTrigger owner,Character player,NavMeshAgent npc,Transform panel)
    {
        hero=player; guard=npc;chase=owner;lid=panel;
        combat=guard.GetComponent<HammerEncounter>();
        latch=Resources.Load<AudioClip>("WardrobeLatch");
        door=lid.GetComponent<BoxCollider>();
        lid.localRotation=Quaternion.identity;
        door.enabled=true;
        seal=new CellarSeal(lid,hero.GetComponent<SmokeGrenadeInventory>().EquipmentSaw);
        kneel=new SawKneel(hero,seal);
        if(owner.EnableCorridorFog && !GetComponent<CorridorVeil>())gameObject.AddComponent<CorridorVeil>();
        cellarAudio=lid.parent.GetComponentInChildren<CellarSceneLayout>(true);
        room=new CellarRoom(cellarAudio);
        // Keep the player on the reachable side of the prompt when the hatch is shut.
        lowerGate=room.Root.gameObject.AddComponent<BoxCollider>();
        lowerGate.center=new Vector3(0,1.43f,3.56f);
        lowerGate.size=new Vector3(1.82f,2.86f,.075f);
        timber=lid.parent.gameObject.AddComponent<AudioSource>();
        timber.playOnAwake=false;timber.spatialBlend=1;timber.minDistance=2.7f;timber.maxDistance=14;
        timber.clip=Resources.Load<AudioClip>("CellarHatch");
        CreateMist();
    }
    void CreateMist()
    {
        var o=new GameObject("The breath beneath");
        o.transform.SetParent(transform,false);
        o.transform.position=room.Root.TransformPoint(0,3.2f,.83f);
        wind=o.AddComponent<AudioSource>();wind.playOnAwake=false;wind.spatialBlend=.74f;
        wind.rolloffMode=AudioRolloffMode.Linear;wind.minDistance=3;wind.maxDistance=29;wind.dopplerLevel=0;
        wind.clip=Resources.Load<AudioClip>("CellarWraith");
        fog=o.AddComponent<ParticleSystem>();
        fog.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=fog.main;main.playOnAwake=false;main.loop=false;main.duration=9;
        main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=360;
        var emission=fog.emission;emission.enabled=false;
        var shape=fog.shape;shape.enabled=false;
        var size=fog.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.44f,1,1.6f));
        var color=fog.colorOverLifetime;color.enabled=true;
        var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.08f),new GradientAlphaKey(.77f,.44f),new GradientAlphaKey(0,1)});
        color.color=new ParticleSystem.MinMaxGradient(g);
        var spin=fog.rotationOverLifetime;spin.enabled=true;
        spin.z=new ParticleSystem.MinMaxCurve(-1.05f,1.05f);
        const int n=128;
        cloud=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        var pixels=new Color32[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            float x=(i+.5f)/n,y=(j+.5f)/n;
            float a=.54f*Mathf.PerlinNoise(x*5,y*5)+.28f*Mathf.PerlinNoise(x*12,y*12)
                +.13f*Mathf.PerlinNoise(x*25,y*25)+.05f*Mathf.PerlinNoise(x*59,y*59);
            float edge=Mathf.Clamp01(1-2*Vector2.Distance(new Vector2(x,y),new Vector2(.5f,.5f)));
            pixels[j*n+i]=new Color(a,a,a,Mathf.SmoothStep(0,1,edge*(a*2.4f)));
        }
        cloud.SetPixels32(pixels);cloud.Apply(true,true);
        mist=new Material(Resources.Load<Shader>("CellarMist")){mainTexture=cloud};
        var renderer=o.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=mist;
        renderer.sortMode=ParticleSystemSortMode.Distance;
    }
    bool Aimed()
    {
        if(!view || hero.IsDead || hero.Player==null || !hero.Player.IsControllable)return false;
        Ray ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
        int n=Physics.RaycastNonAlloc(ray,hits,3.35f,~0,QueryTriggerInteraction.Ignore);
        float closest=3.36f;Collider first=null;
        for(int i=0;i<n;i++)
        {
            if(hits[i].collider.transform.IsChildOf(hero.transform) || hits[i].distance>=closest)continue;
            first=hits[i].collider;closest=hits[i].distance;
        }
        if(first!=door)return false;
        var feet=room.Root.InverseTransformPoint(hero.Feet);
        onLid=feet.z>-.22f && Mathf.Abs(feet.x)<1.18f;
        return true;
    }
    // The initial possession sequence is independent of subsequent door cycles.
    float lidAmount, lidTarget, unlockAt, pullAt=-1;
    bool sawEntry, below, safe, crossing, ascending, savedInput, reservingStairs;
    float releaseStairs;
    BoxCollider lowerGate;
    bool GuardBelow => guard.transform.position.y<room.Root.position.y+1.5f;
    float pathTime, pathDuration, guideHeight;
    Vector3 guideFrom;
    CharacterController capsule;
    HammerEncounter combat;
    AudioClip latch;
    WardrobeDirector Search => combat ? combat.Corridor : null;
    bool ActiveGuard => chase.IsChasing && guard.isActiveAndEnabled && guard.isOnNavMesh;
    bool OnLink => ActiveGuard && guard.isOnOffMeshLink &&
        (guard.transform.position-room.Root.TransformPoint(0,1.9f,2)).sqrMagnitude<18f;
    internal bool Concealed => below && safe && lidTarget==0;
    internal bool Sealed => below && (lidTarget==0 || lidAmount<1);
    bool settled => lidAmount==lidTarget;
    string hint;

    bool SeesDescent()
    {
        return ActiveGuard && Search!=null && Search.SeesPlayer() &&
               guard.transform.position.y>room.Root.position.y+3f;
    }

    void SetLid(bool open,bool forced=false)
    {
        if(!open)
        {
            if(OnLink)return;
            if(ActiveGuard && !guard.isStopped && !guard.isOnOffMeshLink)guard.ResetPath();
            reservingStairs=false;
            room.Disconnect();
            safe=!sawEntry;
            if(safe)Search?.PatrolAfterHiding();
            else Search?.PursueWitness();
        }
        lidTarget=open ? 1f : 0f;
        lidSpeed=forced ? 1.75f : 1f;
        pullAt=-1f;focus=false;
        timber.pitch=forced ? .8f : open ? 1 : 1.22f;
        timber.Play();
        if(forced && latch)timber.PlayOneShot(latch,.9f);
    }
    float lidSpeed=1;
    void DoorUpdate()
    {
        if(!settled)
        {
            lidAmount=Mathf.MoveTowards(lidAmount,lidTarget,Time.deltaTime*lidSpeed/Turn);
            lid.localRotation=Quaternion.Euler(0,0,-90f*Mathf.SmoothStep(0,1,lidAmount));
            if(settled && lidTarget==0 && latch)timber.PlayOneShot(latch,.69f);
        }
        lowerGate.enabled=below && !crossing && (lidAmount<1 || lidTarget==0);
        if(reservingStairs && !crossing && Time.time>=releaseStairs)reservingStairs=false;
        if(!reservingStairs && lidAmount==1 && lidTarget==1 && !room.Connected && Time.time>=nextBake)
        {
            room.Connect(guard.agentTypeID);nextBake=Time.time+2;
            if(!room.Connected)Debug.LogWarning("Cellar: retrying the stairs link.",this);
        }
        if(!below || !sawEntry || lidTarget!=0 || !settled || !ActiveGuard ||
           guard.isStopped || OnLink || (combat && combat.Busy))
        {
            pullAt=-1;return;
        }
        Vector3 delta=room.Top-guard.transform.position;
        delta.y=0;
        if(delta.sqrMagnitude>3.61f || guard.transform.position.y<room.Root.position.y+3f)
        {pullAt=-1;return;}
        Vector3 front=guard.transform.position+Vector3.up*1.47f;
        Vector3 target=room.Root.TransformPoint(0,3.99f,.25f);
        if(Search==null || !Search.Clear(front,target)){pullAt=-1;return;}
        guard.transform.rotation=Quaternion.RotateTowards(guard.transform.rotation,
            Quaternion.LookRotation(Vector3.ProjectOnPlane(target-front,Vector3.up)),Time.deltaTime*315f);
        if(pullAt<0)pullAt=Time.time+.53f;
        if(Time.time>=pullAt)SetLid(true,true);
    }

    void BeginPassage(bool up,Vector3 p)
    {
        ascending=up;crossing=true;guideFrom=p;pathTime=0;
        pathDuration=Mathf.Clamp(Mathf.Abs((up?-.5f:4.43f)-p.z)/2.05f,1.25f,2.52f);
        savedInput=hero.Player.IsControllable;
        hero.Player.IsControllable=false;
        under=true;previousHeight=hero.Motion.Height;ceilingLimit=previousHeight;
        capsule=hero.GetComponent<CharacterController>();
        if(!up)
        {
            sawEntry=SeesDescent();safe=false;
            // Avoid two bodies entering the narrow link simultaneously. Leave a brief
            // opportunity to close it once the player can interact again.
            if(room.Connected && !OnLink && !GuardBelow)
            {
                reservingStairs=true;
                if(ActiveGuard && !guard.isStopped && !guard.isOnOffMeshLink && !chase.Searching)guard.ResetPath();
                room.Disconnect();nextBake=0;
            }
            if(sawEntry)Search?.PursueWitness();
        }
    }

    void Guide()
    {
        hero.Player.IsControllable=false;
        pathTime+=Time.deltaTime;
        float t=Mathf.Clamp01(pathTime/pathDuration);
        float travel=t-Mathf.Sin(t*2*Mathf.PI)*.063f;
        float z=Mathf.Lerp(guideFrom.z,ascending?-.5f:4.43f,travel);
        float x=Mathf.Lerp(guideFrom.x,0,Mathf.SmoothStep(0,1,t*3.6f));
        float floor=Mathf.Clamp(3.8f-.95f*z,0,3.8f);
        float weight=Mathf.Min(Mathf.InverseLerp(-.1f,.88f,z),1-Mathf.InverseLerp(2.23f,3.34f,z));
        guideHeight=Mathf.Lerp(previousHeight,Mathf.Max(.74f,hero.Motion.Radius*2f+.08f),Mathf.SmoothStep(0,1,weight));
        ceilingLimit=guideHeight;
        // Keep the GC centre and physical capsule in sync even between fixed steps.
        hero.Motion.Height=guideHeight;
        if(capsule)capsule.height=guideHeight;
        float lift=.015f+.09f*Mathf.Clamp01(Mathf.Min(z,4-z)*5f);
        float y=Mathf.Lerp(guideFrom.y,floor+lift,Mathf.SmoothStep(0,1,t*7));
        hero.Driver.ResetVerticalVelocity();
        hero.Driver.SetPosition(room.Root.TransformPoint(x,y,z));
        if(!ascending && !sawEntry && z<=2.35f && SeesDescent())
        {
            sawEntry=true;Search?.PursueWitness();
        }
        if(t<1)return;
        below=!ascending;
        if(below)releaseStairs=Time.time+1.6f;
        if(ascending){sawEntry=false;safe=false;}
        EndPassage();
        unlockAt=Time.time+.09f;
    }
    void EndPassage()
    {
        if(!crossing)return;
        crossing=false;
        if(hero && hero.Player!=null && !hero.IsDead)hero.Player.IsControllable=savedInput;
        Restore();
    }

    // Cargo E is reserved for opening the lower hatch when the player
    // is deliberately facing the staircase, not when aiming down to drop a box.
    internal bool WantsCarryInteract(Camera camera)
    {
        if(!camera || room==null || !below || crossing || !settled || OnLink || GuardBelow)return false;
        Vector3 feet=room.Root.InverseTransformPoint(hero.Feet);
        if(Mathf.Abs(feet.x)>=.85f || feet.z<3.2f || feet.z>5.95f || feet.y>1.2f)return false;
        Vector3 aim=room.Root.InverseTransformDirection(camera.transform.forward);
        return aim.z<-.15f && camera.transform.forward.y>-.35f;
    }

    void PassageInput()
    {
        if(crossing || hero.IsDead || !hero.Player.IsControllable || Time.time<unlockAt)return;
        var p=room.Root.InverseTransformPoint(hero.Feet);
        bool centered=Mathf.Abs(p.x)<.85f;
        if(!below)
        {
            if(lidAmount==1 && centered && p.z<2.12f && p.y>1.68f)
            {
                // Support a deliberate step as well as an E press at the sill.
                if(p.z>=-.055f)BeginPassage(false,p);
                else if(p.z>-.94f && view && view.transform.forward.z>.2f)
                {
                    focus=true;hint="E   DESCEND";
                    if(!CardboardEscapeController.InteractConsumed && Input.GetKeyDown(KeyCode.E)){focus=false;BeginPassage(false,p);}
                }
            }
            return;
        }
        if(!centered || p.z<3.2f || p.z>5.95f || p.y>1.2f)return;
        if(settled && !OnLink && !GuardBelow)
        {
            focus=true;
            hint=lidTarget==1?"E   CLOSE HATCH":"E   OPEN HATCH";
            if(!CardboardEscapeController.InteractConsumed && Input.GetKeyDown(KeyCode.E)){SetLid(lidTarget==0);return;}
        }
        if(p.z<=3.99f && lidAmount==1 && lidTarget==1){focus=false;BeginPassage(true,p);}
    }

    void Update()
    {
        focus=false;hint="E";
        if(cellarAudio)cellarAudio.TickHaunting(below && !crossing && hero && !hero.IsDead &&
            !CardboardEscapeController.EndingInProgress, hero ? hero.Feet : Vector3.zero);
        if(room==null || !hero || !guard || Time.timeScale<=0f)return;
        if(!view)view=Camera.main;
        if(!opening)
        {
            if(!clearing)
            {
                // Moving the viewpoint to knee height must not break the original raycast.
                if(kneel.Active && !seal.Cutting && !seal.Severed)return;
                focus=seal.Cutting || Aimed();
                bool ready=!hero.IsDead && hero.Player!=null && (hero.Player.IsControllable || kneel.Active) && view;
                if(seal.Block(view,hero.transform,ready,ref focus,ref hint))return;
                if(kneel.Active || !focus || (!Input.GetKeyDown(KeyCode.E) || CardboardEscapeController.InteractConsumed))return;
                focus=false;
                if(onLid)
                {
                    from=hero.Feet;
                    to=room.Root.TransformPoint(0,3.81f,-.53f);
                    clearStart=Time.time;clearTime=Mathf.Clamp(Vector3.Distance(from,to)/2.8f,.3f,1f);
                    clearing=true;hero.Player.IsControllable=false;
                }
            }
            if(clearing)
            {
                float u=(Time.time-clearStart)/clearTime;
                Vector3 point=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,u));
                point.y=Mathf.Max(point.y,room.Root.position.y+3.89f);
                hero.Driver.SetPosition(point);
                if(u<1)return;
                clearing=false;hero.Player.IsControllable=true;
            }
            opening=true;focus=false;openedAt=Time.time;lidTarget=1;
            timber.Play();fog.Play();
        }
        float t=Time.time-openedAt;
        DoorUpdate();
        PassageInput();
        if(t>=Delay && !released)
        {
            if(!windStarted){windStarted=true;wind.Play();}
            Smoke(t-Delay);
        }
    }
    bool windStarted;
    void Smoke(float t)
    {
        float u=Mathf.Clamp01(t/Flight);
        Vector3 source=room.Root.TransformPoint(0,3.46f,.72f);
        Vector3 bend=new Vector3(source.x,1.31f,.32f);
        Vector3 chest=guard.transform.position+Vector3.up*1.34f;
        Vector3 pos;
        if(u<.17f)pos=Vector3.Lerp(source,source+new Vector3(0,1.55f,-.59f),Mathf.SmoothStep(0,1,u/.17f));
        else if(u<.82f)pos=Vector3.Lerp(source+new Vector3(0,1.55f,-.59f),bend,(u-.17f)/.65f);
        else pos=Vector3.Lerp(bend,chest,Mathf.SmoothStep(0,1,(u-.82f)/.18f));
        float wave=Mathf.Sin(Mathf.PI*u);
        pos+=new Vector3(.21f*Mathf.Sin(t*8),.17f*Mathf.Cos(t*6),0)*wave;
        fog.transform.position=pos;
        count+=Mathf.Min(Time.deltaTime,.1f)*155;
        while(count>=1)
        {
            count--;
            bool plume=u<.23f || (u<.59f && Random.value<.28f);
            var puff=new ParticleSystem.EmitParams();
            puff.position=(plume ? source+Vector3.up*Mathf.Min(1.28f,t*1.65f) : pos)+Random.insideUnitSphere*(plume?.5f:.32f);
            puff.velocity=Random.insideUnitSphere*.37f+Vector3.up*(plume?.63f:.21f);
            puff.startLifetime=Random.Range(1.03f,2.08f);
            puff.startSize=Random.Range(.74f,1.56f);puff.rotation=Random.Range(0,360f);
            puff.startColor=Random.value<.23f ? new Color(.23f,.29f,.135f,.6f) : new Color(.038f,.048f,.041f,.84f);
            fog.Emit(puff,1);
        }
        if(u>=1)
        {
            released=true;
            chase.AwakenFromCellar();
        }
    }
    void LateUpdate()
    {
        if(Time.timeScale>0 && kneel!=null && (seal.Cutting || kneel.Active))kneel.Tick(view);
        if(!crossing || Time.timeScale<=0)return;
        if(!hero || hero.IsDead || hero.Motion==null){EndPassage();return;}
        Guide();
    }
    internal void LowerView(ref Vector3 pos)
    {
        if(under && hero)
        {
            var feet=hero.Feet;
            pos.y=Mathf.Clamp(pos.y,feet.y+.38f,feet.y+ceilingLimit-.105f);
            if(crossing)
            {
                float w=Mathf.SmoothStep(0,1,Mathf.Min(pathTime,pathDuration-pathTime)/.24f);
                pos.x=Mathf.Lerp(pos.x,feet.x,w);pos.z=Mathf.Lerp(pos.z,feet.z,w);
            }
        }
    }
    void Restore()
    {
        if(under && hero && hero.Motion!=null)hero.Motion.Height=previousHeight;
        under=false;
    }
    void OnGUI()
    {
        if(!focus || CardboardEscapeController.HasInteractPrompt || Time.timeScale<=0 || Event.current.type!=EventType.Repaint)return;
        if(prompt==null)prompt=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        int px=Mathf.Clamp(Screen.height/35,18,40);prompt.fontSize=px;
        prompt.normal.textColor=new Color(1,.91f,.74f);
        float w=Mathf.Min(Screen.width*.96f,Mathf.Max(px*1.8f,prompt.CalcSize(new GUIContent(hint)).x+px));
        GUI.Box(new Rect((Screen.width-w)/2,Screen.height*.55f,w,px*1.7f),hint,prompt);
    }
    void OnDisable()
    {
        if(cellarAudio)cellarAudio.StopHaunting();
        kneel?.Stop();
        seal?.Stop();
        if(clearing && hero && hero.Player!=null)hero.Player.IsControllable=true;
        clearing=false;EndPassage();Restore();
    }
    void OnDestroy()
    {
        Restore();seal?.Dispose();room?.Dispose();
        if(fog)Destroy(fog.gameObject);
        if(mist)Destroy(mist);if(cloud)Destroy(cloud);
    }
}


// Temporary pose for the first-person saw interaction. Sample the animated rig
// on each render and restore it afterwards so the offsets cannot accumulate.
internal sealed class SawKneel
{
    readonly Character hero;
    readonly CellarSeal seal;
    readonly CharacterController capsule;
    readonly Transform[] bones=new Transform[15];
    readonly Quaternion[] rotations=new Quaternion[15];
    float weight,height,phase;
    bool savedInput,rendering;
    Vector3 feet,oldEye,oldHips;
    Quaternion oldLook;
    Camera view;
    public bool Active=>weight>0;
    public SawKneel(Character actor,CellarSeal tool)
    {
        hero=actor;seal=tool;capsule=actor.GetComponent<CharacterController>();
        string[] names={"Hips","Spine","Spine2","LeftUpLeg","LeftLeg","LeftFoot",
            "RightUpLeg","RightLeg","RightFoot","LeftArm","LeftForeArm","LeftHand",
            "RightArm","RightForeArm","RightHand"};
        foreach(var bone in hero.GetComponentsInChildren<Transform>(true))
        {
            int index=System.Array.IndexOf(names,bone.name);
            if(index>=0 && !bones[index])bones[index]=bone;
        }
    }
    void Resize(float value)
    {
        hero.Motion.Height=value;
        if(capsule)capsule.height=value;
        hero.Driver.ResetVerticalVelocity();
        hero.Driver.SetPosition(feet);
    }
    public void Tick(Camera camera)
    {
        if(!hero || hero.IsDead || !camera || CardboardEscapeController.EndingInProgress)
        {Stop();return;}
        if(!Active)
        {
            if(!seal.Cutting || Time.deltaTime<=0)return;
            height=hero.Motion.Height;feet=hero.Feet;view=camera;
            savedInput=hero.Player.IsControllable;
            hero.Player.IsControllable=false;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Begin;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=End;
        }
        if(seal.Cutting)phase=seal.Stroke;
        float next=Mathf.MoveTowards(weight,seal.Cutting?1:0,Time.deltaTime/(seal.Cutting ? .54f : .52f));
        if(next<=0){Stop();return;}
        weight=next;
        float crouch=Mathf.Min(height,Mathf.Max(1.08f,hero.Motion.Radius*2+.12f));
        Resize(Mathf.SmoothStep(height,crouch,weight));
    }
    public void Stop()
    {
        if(!Active)return;
        End(default,view);
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Begin;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=End;
        weight=0;
        if(!hero || hero.Motion==null || hero.Driver==null)return;
        Resize(height);
        if(hero.Player!=null && !hero.IsDead && !CardboardEscapeController.EndingInProgress)
            hero.Player.IsControllable=savedInput;
    }
    void Aim(int i,Vector3 toward,float w)
    {
        var a=bones[i];var b=bones[i+1];
        if(!a || !b || toward.sqrMagnitude<.00001f)return;
        var delta=Quaternion.FromToRotation(b.position-a.position,toward);
        a.rotation=Quaternion.Slerp(Quaternion.identity,delta,w)*a.rotation;
    }
    void Begin(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
    {
        if(rendering || camera!=view || !view || !Active)return;
        rendering=true;
        oldEye=view.transform.position;oldLook=view.transform.rotation;
        float w=Mathf.SmoothStep(0,1,weight);
        float work=w*Mathf.Sin(phase);
        Vector3 target=seal.CutPoint;
        Vector3 f=Vector3.ProjectOnPlane(target-feet,Vector3.up);
        if(f.sqrMagnitude<.01f)f=hero.transform.forward;
        f.Normalize();
        Vector3 side=Vector3.Cross(Vector3.up,f);
        Vector3 eye=feet+Vector3.up*(.91f-.021f*work)+f*(.16f+.035f*work);
        if(Physics.Linecast(feet+Vector3.up*.87f,eye,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            eye-=f*.16f;
        Vector3 pos=Vector3.Lerp(oldEye,eye,w);
        Vector3 look=target+Vector3.up*.09f-eye;
        Quaternion q=Quaternion.LookRotation(look,Vector3.ProjectOnPlane(look,Vector3.up).sqrMagnitude<.002f?f:Vector3.up);
        view.transform.SetPositionAndRotation(pos,Quaternion.Slerp(oldLook,q*Quaternion.Euler(1.1f*work,0,.85f*work),w));
        if(!bones[0])return;
        oldHips=bones[0].localPosition;
        for(int i=0;i<bones.Length;i++)if(bones[i])rotations[i]=bones[i].localRotation;
        bones[0].position=Vector3.Lerp(bones[0].position,feet+Vector3.up*(.51f-.014f*work)-f*.10f,w);
        for(int i=3;i<=6;i+=3)
        {
            Aim(i,f*.285f-Vector3.up*.40f+side*(i==3?-.065f:.065f),w);
            Aim(i+1,-f+Vector3.up*.08f,w);
        }
        if(bones[1])bones[1].rotation=Quaternion.AngleAxis((34+3*work)*w,side)*bones[1].rotation;
        if(bones[2])bones[2].rotation=Quaternion.AngleAxis(13*w,side)*bones[2].rotation;
        if(!seal.Cutting)return;
        for(int i=9;i<=12;i+=3)
        {
            if(!bones[i] || !bones[i+1])continue;
            Vector3 grip=seal.Grip(i==12);
            Aim(i,grip-bones[i].position-Vector3.up*.24f+side*(i==9?-.16f:.16f),w);
            Aim(i+1,grip-bones[i+1].position,w);
        }
    }
    void End(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
    {
        if(!rendering || camera!=view)return;
        rendering=false;
        if(view)view.transform.SetPositionAndRotation(oldEye,oldLook);
        if(!bones[0])return;
        bones[0].localPosition=oldHips;
        for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=rotations[i];
    }
}
