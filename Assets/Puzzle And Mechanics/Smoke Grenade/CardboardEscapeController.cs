using System;
using System.Collections;
using System.Collections.Generic;
using GameCreator.Runtime.Characters;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Binds the two existing Cardboard Box objects and the locally authored Hatch 2.
// Nothing is spawned as scenery and none of their starting transforms are changed.
[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
public sealed class CardboardEscapeController : MonoBehaviour
{
    [SerializeField] Transform finalHatch;
    [SerializeField] PlayableDirector finalTimeline;
    [SerializeField] VideoPlayer finalVideo;
    [SerializeField, Min(1f)] float pickupDistance=2.8f;
    [SerializeField, Min(1f)] float placementDistance=3f;
    [SerializeField, Min(.1f)] float hatchReach=1.85f;

    sealed class Crate
    {
        public Transform root;
        public BoxCollider box;
        public Rigidbody body;
        public Collider[] colliders;
        public bool[] enabled;
        public Bounds Bounds=>box.bounds;
    }

    readonly List<Crate> crates=new List<Crate>(2);
    Character hero;
    Camera view;
    EquipmentRoomDoor exitDoor;
    MainMenuController menu;
    HammerEncounter combat;
    readonly List<EquipmentRoomDoor> lockedLeaves = new List<EquipmentRoomDoor>();
    readonly List<Renderer> concealed = new List<Renderer>();
    internal static void ConcealBox(bool inside)
    {
        if(active)active.SetConcealed(inside);
    }
    void SetConcealed(bool inside)
    {
        if(!inside)
        {
            foreach(var r in concealed)if(r)r.forceRenderingOff=false;
            if(concealed.Count>0)reseat=true;
            concealed.Clear();
            return;
        }
        if(held==null || !held.root || concealed.Count>0)return;
        foreach(var r in held.root.GetComponentsInChildren<Renderer>(true))
        {
            if(r.forceRenderingOff)continue;
            concealed.Add(r);
            r.forceRenderingOff=true;
        }
    }
    Crate held;
    BoxCollider hatchCollider;
    Transform hatchPanel;
    bool ending, complete, warnedHatch;
    float fade;
    string prompt;
    GUIStyle hintStyle, endStyle;
    static int consumedFrame=-1;
    static CardboardEscapeController active;
    public static bool HasInteractPrompt=>active && !string.IsNullOrEmpty(active.prompt);
    public static bool InteractConsumed=>consumedFrame==Time.frameCount;
    public static bool EndingInProgress {get;private set;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics(){EndingInProgress=false;consumedFrame=-1;active=null;SceneManager.sceneLoaded-=InstallOnLoad;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded-=InstallOnLoad;
        SceneManager.sceneLoaded+=InstallOnLoad;
        InstallOnLoad(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }
    static void InstallOnLoad(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="Shrek Play Room" || !scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects())
        foreach(var character in root.GetComponentsInChildren<Character>(true))
            if(character.gameObject.CompareTag("Player") || character.name=="Player")
            {
                if(!character.GetComponent<CardboardEscapeController>())
                    character.gameObject.AddComponent<CardboardEscapeController>();
                return;
            }
    }

    static string Normalized(string s)
    {
        var result=new System.Text.StringBuilder();
        foreach(char c in s)if(char.IsLetterOrDigit(c))result.Append(char.ToLowerInvariant(c));
        return result.ToString();
    }
    static bool BoxName(Transform t)=>Normalized(t.name).StartsWith("cardboardbox",StringComparison.Ordinal);
    static bool HatchName(Transform t)
    {
        string n=Normalized(t.name);
        return n=="hatch2" || n=="trapdoor2" || n=="tapdoor2" ||
               n=="finalhatch" || n=="exithatch" || n=="finaltrapdoor" ||
               n=="endinghatch" || n=="finaltapdoor" || n=="trapdoor1copy" || n=="trapdoor11";
    }
    static bool EndingName(string s)
    {
        string n=Normalized(s);
        return n.Contains("outro") || n.Contains("ending") || n.Contains("finalcinematic") ||
               n.Contains("endcinematic") || n.Contains("finaltimeline") || n.Contains("escape") ||
               n.Contains("finalvideo") || n.Contains("endmovie");
    }

    void Awake(){hero=GetComponent<Character>();active=this;}

    void Start()
    {
        view=Camera.main;
        BindScene();
    }

    void BindScene()
    {
        var scene=gameObject.scene;
        var found=new List<Transform>();
        foreach(var root in scene.GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            if(BoxName(t) && t.GetComponentInChildren<MeshFilter>(true))
            {
                bool nested=false;
                for(var p=t.parent;p;p=p.parent)if(BoxName(p)){nested=true;break;}
                if(!nested)found.Add(t);
            }
            if(!finalHatch && HatchName(t))finalHatch=t;
            if(!menu && t.TryGetComponent<MainMenuController>(out var ui))menu=ui;
            if(!combat && t.TryGetComponent<HammerEncounter>(out var encounter))combat=encounter;
            if(t.TryGetComponent<EquipmentRoomDoor>(out var door))
            {
                if(door.IsCloseOnly)exitDoor=door;
                else if(door.LockedLeaf)lockedLeaves.Add(door);
            }
        }
        // Prefer the actual named pair, never copy or reposition the boxes.
        found.Sort((a,b)=>string.CompareOrdinal(Normalized(a.name),Normalized(b.name)));
        foreach(var t in found)
        {
            if(crates.Count>=2)break;
            var collider=EnsureBox(t);
            if(!collider)continue;
            var body=t.GetComponent<Rigidbody>();
            if(!body)body=t.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true;body.useGravity=false;
            crates.Add(new Crate{root=t,box=collider,body=body,colliders=t.GetComponentsInChildren<Collider>(true)});
        }
        if(crates.Count!=2)Debug.LogWarning("Shrek escape puzzle expects two existing Cardboard Box objects.",this);
        ResolveHatch();
        FindEndingMedia();
    }

    static BoxCollider EnsureBox(Transform t)
    {
        if(!t)return null;
        var existing=t.GetComponent<BoxCollider>();
        if(existing){existing.isTrigger=false;existing.enabled=true;return existing;}
        bool got=false;Bounds local=new Bounds();
        foreach(var filter in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filter.sharedMesh)continue;
            var b=filter.sharedMesh.bounds;
            for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++)
            {
                var corner=new Vector3(x==0?b.min.x:b.max.x,y==0?b.min.y:b.max.y,z==0?b.min.z:b.max.z);
                var v=t.InverseTransformPoint(filter.transform.TransformPoint(corner));
                if(!got){local=new Bounds(v,Vector3.zero);got=true;}else local.Encapsulate(v);
            }
        }
        if(!got)return null;
        var box=t.gameObject.AddComponent<BoxCollider>();
        box.center=local.center;box.size=local.size;box.isTrigger=false;
        return box;
    }

    void ResolveHatch()
    {
        if(!finalHatch)
        {
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                    if(HatchName(t)){finalHatch=t;break;}
                if(finalHatch)break;
            }
        }
        if(!finalHatch)
        {
            if(!warnedHatch){Debug.LogWarning("Shrek escape puzzle: final Hatch 2 / Trapdoor2 not found. Name your ceiling hatch Hatch 2, or assign Final Hatch on the player's CardboardEscapeController.",this);warnedHatch=true;}
            return;
        }
        // A duplicate of the first trapdoor usually has a parent frame and a
        // child called Trapdoor. Rotate only the moving panel, never the frame.
        hatchPanel=finalHatch;
        foreach(var t in finalHatch.GetComponentsInChildren<Transform>(true))
        {
            if(t==finalHatch)continue;
            string n=Normalized(t.name);
            if((n=="trapdoor" || n=="tapdoor" || n=="hatch" || n=="lid" || n=="door" ||
                n=="trapdoor2" || n=="tapdoor2" || n=="hatch2") &&
               t.GetComponentInChildren<MeshFilter>(true)){hatchPanel=t;break;}
        }
        hatchCollider=EnsureBox(hatchPanel);
    }

    void FindEndingMedia()
    {
        foreach(var r in gameObject.scene.GetRootGameObjects())
        {
            if(!finalTimeline)
                foreach(var director in r.GetComponentsInChildren<PlayableDirector>(true))
                    if(director.playableAsset && (EndingName(director.name)||EndingName(director.playableAsset.name)) &&
                       !Normalized(director.name).Contains("intro")){finalTimeline=director;break;}
            if(!finalVideo)
                foreach(var video in r.GetComponentsInChildren<VideoPlayer>(true))
                    if((video.clip || !string.IsNullOrEmpty(video.url)) &&
                       (EndingName(video.name) || (video.clip && EndingName(video.clip.name))))
                    {finalVideo=video;break;}
        }
        if(finalTimeline){finalTimeline.playOnAwake=false;if(finalTimeline.state==PlayState.Playing)finalTimeline.Stop();}
        if(finalVideo){finalVideo.playOnAwake=false;if(finalVideo.isPlaying)finalVideo.Stop();}
    }

    bool CanControl=>hero && hero.Player!=null && hero.Driver!=null && hero.Motion!=null &&
        hero.Player.IsControllable && !hero.IsDead && Time.timeScale>0 && view;
    bool Own(Collider c)=>c && (c.transform==transform || c.transform.IsChildOf(transform));
    bool IsHatchOne(Collider c)
    {
        if(!c)return false;
        // Only the panel is an interactable hatch. The entire authored
        // cellar is parented to Trapdoor1, so do not match its floors/walls.
        for(var t=c.transform;t && t.parent;t=t.parent)
            if(Normalized(t.name)=="trapdoor" && Normalized(t.parent.name)=="trapdoor1")return true;
        return false;
    }
    readonly RaycastHit[] lookBuffer=new RaycastHit[32];
    bool Look(float length,out RaycastHit hit)
    {
        hit=default;
        var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
        float nearest=length+.001f;
        int count=Physics.RaycastNonAlloc(ray,lookBuffer,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            var h=lookBuffer[i];
            if(!h.collider || Own(h.collider) || h.distance>=nearest ||
               (held!=null && h.collider.transform.IsChildOf(held.root)))continue;
            nearest=h.distance;hit=h;
        }
        return hit.collider;
    }
    Crate LookedCrate(RaycastHit hit)
    {
        if(!hit.collider)return null;
        foreach(var c in crates)
            if(c!=held && c.root && hit.collider.transform.IsChildOf(c.root))return c;
        return null;
    }
    static bool InsideXZ(Bounds b,Vector3 p,float margin=0)
        => p.x>=b.min.x+margin && p.x<=b.max.x-margin && p.z>=b.min.z+margin && p.z<=b.max.z-margin;
    static bool Stacked(Crate lower,Crate upper)
    {
        if(lower==null||upper==null||!lower.box||!upper.box||!lower.box.enabled||!upper.box.enabled)return false;
        var a=lower.Bounds;var b=upper.Bounds;
        return Mathf.Abs(b.min.y-a.max.y)<.09f &&
               InsideXZ(a,b.center,.05f) &&
               Mathf.Abs(a.center.x-b.center.x)<.17f && Mathf.Abs(a.center.z-b.center.z)<.17f;
    }
    bool OnCrate(Crate c)
    {
        if(c==null || !c.box || !c.box.enabled)return false;
        var feet=hero.Feet;var b=c.Bounds;
        return Mathf.Abs(feet.y-b.max.y)<.15f && InsideXZ(b,feet,-.035f);
    }
    bool UpperOn(Crate c)
    {
        foreach(var other in crates)if(other!=c && Stacked(c,other))return true;
        return false;
    }
    bool CanEscape()
    {
        if(held!=null || crates.Count!=2 || !hatchCollider || !hatchPanel || !hero.Driver.IsGrounded)return false;
        Crate lower=crates[0],upper=crates[1];
        if(lower.Bounds.center.y>upper.Bounds.center.y){lower=crates[1];upper=crates[0];}
        if(!Stacked(lower,upper) || !OnCrate(upper))return false;
        var bounds=hatchCollider.bounds;
        // Must be directly under the actual final hatch, not simply on any box.
        if(!InsideXZ(bounds,upper.Bounds.center,-.10f))return false;
        if(bounds.center.y<hero.Feet.y+.45f)return false;
        if(Vector3.Distance(view.transform.position,hatchCollider.ClosestPoint(view.transform.position))>hatchReach)return false;
        return true;
    }

    void Update()
    {
        if(ending)
        {
            if(complete && (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Escape)))Restart();
            return;
        }
        prompt=null;
        if(!view)view=Camera.main;
        if(!CanControl)return;
        bool pressed=Input.GetKeyDown(KeyCode.E);
        if(held==null && CanEscape())
        {
            prompt="E   OPEN HATCH";
            if(pressed){Consume();StartCoroutine(Ending());}
            return;
        }

        // Native Game Creator jump, limited to the vicinity of the boxes. The
        // scene's existing Jump Force is 5; a two-box stack is about .86 m.
        if(held==null && Input.GetKeyDown(KeyCode.Space) && hero.Driver.IsGrounded)
        {
            foreach(var c in crates)
                if(Vector3.Distance(c.Bounds.center,hero.Feet)<3.25f){hero.Motion.Jump();break;}
        }
        // The carry controller runs before the wardrobe input pass. Leave E available.
        if(held!=null && combat && combat.isActiveAndEnabled && !combat.Busy &&
           combat.Corridor!=null && combat.Corridor.CanEnter(view))return;
        bool aimed=Look(3f,out var leaf);
        foreach(var locked in lockedLeaves)
        {
            if(!locked || !locked.isActiveAndEnabled || !locked.doorTransform)continue;
            if(!(aimed && leaf.distance<=2f && leaf.collider.transform.IsChildOf(locked.doorTransform))
                && !locked.LockedHandleFocused(view))continue;
            if(pressed && menu){Consume();menu.PlayLockedDoorInteractionSound();}
            return;
        }
        if(exitDoor && (exitDoor.ExitHandleFocused(view) ||
           (aimed && exitDoor.doorTransform && leaf.collider.transform.IsChildOf(exitDoor.doorTransform))))
        {
            if(exitDoor.FullyClosed)prompt="E   OPEN DOOR";
            else if(exitDoor.FullyOpen)prompt="E   CLOSE DOOR";
            if(pressed)
            {
                Consume();
                if(prompt!=null)exitDoor.Interact();
            }
            return;
        }
        if(held!=null)
        {
            if(TryPlacement(out var position,out var rotation,out var surface))
            {
                prompt=surface==null?"E   PUT DOWN":"E   STACK BOX";
                if(pressed){Consume();Drop(position,rotation);}
            }
            return;
        }
        if(!Look(pickupDistance,out var look))return;
        var box=LookedCrate(look);
        if(box==null || OnCrate(box) || UpperOn(box))return;
        prompt="E   PICK UP";
        if(pressed){Consume();Pick(box);}
    }
    static void Consume(){consumedFrame=Time.frameCount;}

    void Pick(Crate c)
    {
        held=c;
        reseat=false;
        lifting=true;
        c.enabled=new bool[c.colliders.Length];
        for(int i=0;i<c.colliders.Length;i++)if(c.colliders[i])
        {c.enabled[i]=c.colliders[i].enabled;c.colliders[i].enabled=false;}
        c.root.SetParent(null,true); // stays in the same scene, not under the moving hatch
        // Separate the underside from its supporting surface before the first sweep.
        c.root.position+=Vector3.up*.009f;
        Physics.SyncTransforms();
    }

    static Vector3 Flat(Vector3 v)
    {
        var f=Vector3.ProjectOnPlane(v,Vector3.up);
        return f.sqrMagnitude>.001f?f.normalized:Vector3.forward;
    }
    Quaternion CarryRotation()=>Quaternion.LookRotation(Flat(view.transform.forward),Vector3.up);
    Vector3 HalfSize(Crate c)
    {
        var s=c.root.lossyScale;
        return Vector3.Scale(c.box.size*.5f,new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z)));
    }
    Vector3 RootFromCenter(Crate c,Vector3 center,Quaternion rot)
        => center-rot*Vector3.Scale(c.box.center,c.root.lossyScale);

    // Query the actual oriented crate, including layers excluded from interaction rays.
    const float Skin=.018f;
    readonly RaycastHit[] carryHits=new RaycastHit[48];
    readonly Collider[] contacts=new Collider[48];
    bool reseat, lifting;
    Vector3 Center(Crate c)=>c.root.TransformPoint(c.box.center);
    bool Blocks(Crate c,Collider col)=>col && !Own(col) && !col.transform.IsChildOf(c.root);

    bool Clear(Crate c,Vector3 center,Quaternion rot,Vector3 half,bool includePlayer=false)
    {
        int n=Physics.OverlapBoxNonAlloc(center,half,contacts,rot,Physics.AllLayers,QueryTriggerInteraction.Ignore);
        if(n==contacts.Length)return false;
        for(int i=0;i<n;i++)
            if(Blocks(c,contacts[i]) || (includePlayer && Own(contacts[i])))return false;
        return true;
    }

    // A cast does not reliably report a shape already overlapping at its origin.
    float Travel(Crate c,Vector3 from,Vector3 to,Quaternion rot,Vector3 half,float gap)
    {
        Vector3 delta=to-from;
        float length=delta.magnitude;
        if(length<.0001f)return 1f;
        int n=Physics.BoxCastNonAlloc(from,half,delta/length,carryHits,rot,length+gap,
            Physics.AllLayers,QueryTriggerInteraction.Ignore);
        if(n==carryHits.Length)return 0f;
        float allowed=length;
        for(int i=0;i<n;i++)
            if(Blocks(c,carryHits[i].collider))
                allowed=Mathf.Min(allowed,Mathf.Max(0f,carryHits[i].distance-gap));
        return allowed/length;
    }

    // Move above both endpoints before lowering onto a support. This keeps a
    // low-held crate from hitting the front face of the box it will rest on.
    bool Route(Crate c,Vector3 a,Vector3 b,Quaternion rot,Vector3 half)
    {
        float height=Mathf.Max(a.y,b.y);
        var up=new Vector3(a.x,height,a.z);
        var across=new Vector3(b.x,height,b.z);
        return Clear(c,a,rot,half) && Clear(c,b,rot,half) &&
            Clear(c,up,rot,half) && Clear(c,across,rot,half) &&
            Travel(c,a,up,rot,half,0f)>=1f && Travel(c,up,across,rot,half,0f)>=1f &&
            Travel(c,across,b,rot,half,0f)>=1f;
    }

    Vector3 Chest(Vector3 half)
    {
        var eye=view.transform.position;
        var f=hero.Feet;
        return new Vector3(f.x,Mathf.Max(f.y+half.y+.055f,eye.y-half.y-.26f),f.z);
    }

    bool CanPlace(Vector3 center,Quaternion rot)
    {
        var half=HalfSize(held);
        var from=Center(held);
        return !reseat && !lifting && Clear(held,center,rot,half,true) &&
            CanTurn(from,held.root.rotation,rot,half) && Route(held,from,center,rot,half);
    }

    bool CanTurn(Vector3 center,Quaternion from,Quaternion to,Vector3 half)
    {
        int steps=Mathf.CeilToInt(Quaternion.Angle(from,to)/5f);
        for(int i=1;i<=steps;i++)
            if(!Clear(held,center,Quaternion.Slerp(from,to,(float)i/steps),half))return false;
        return true;
    }

    void LateUpdate()
    {
        if(held==null || !view || !held.root || concealed.Count>0 || Time.timeScale<=0f)return;
        Physics.SyncTransforms();
        var half=HalfSize(held);
        var eye=view.transform;
        var chest=Chest(half);
        var previous=Center(held);
        var oldRot=held.root.rotation;
        var rot=Quaternion.RotateTowards(oldRot,CarryRotation(),360f*Time.deltaTime);
        var desired=eye.position+eye.forward*(.8f+half.z)-eye.up*(.43f+half.y*.25f)+eye.right*.12f;
        desired.y=Mathf.Max(desired.y,hero.Feet.y+half.y+.04f);

        // A moving door can intrude into the old pose. Re-acquire on the
        // player's side, also after the invisible wardrobe transition.
        bool reset=reseat || !Clear(held,previous,oldRot,half);
        if(reset)lifting=false;
        if(lifting || (!reset && !CanTurn(previous,oldRot,rot,half)))rot=oldRot;
        if(!Clear(held,chest,rot,half))
        {
            rot=oldRot;
            if(!Clear(held,chest,rot,half))
            {
                var back=chest-Flat(eye.forward)*.14f;
                if(!Clear(held,back,rot,half))return;
                chest=back;
            }
        }
        float reach=Travel(held,chest,desired,rot,half,Skin);
        // Lower the box near a wall instead of lifting it into the lens.
        var goal=Vector3.Lerp(chest,desired,reach);
        var low=goal-Vector3.up*Mathf.Clamp(goal.y-hero.Feet.y-half.y-.025f,0f,.2f*(1f-reach));
        goal=Vector3.Lerp(goal,low,Travel(held,goal,low,rot,half,Skin));
        float follow=1f-Mathf.Exp(-16f*Time.deltaTime);
        if(lifting)
        {
            // Clear the supporting ledge before pulling towards the hand.
            if(previous.y<chest.y-.015f)goal=new Vector3(previous.x,chest.y,previous.z);
            else lifting=false;
        }
        var next=reset?goal:Vector3.Lerp(previous,goal,follow);
        if(!reset)
        {
            // A diagonal shortcut during a quick turn must not cut through a jamb.
            float step=Travel(held,previous,next,rot,half,Skin);
            if(step<1f && lifting)
            {
                lifting=false;
                next=Vector3.Lerp(previous,next,step);
            }
            else if(step<1f)
            {
                var retract=Vector3.Lerp(previous,chest,follow);
                next=Vector3.Lerp(previous,retract,Travel(held,previous,retract,rot,half,Skin));
            }
        }
        // If a closing door cuts off the old pose, keep the box on the player's side.
        if(!lifting && Travel(held,chest,next,rot,half,0f)<1f)
            next=Vector3.Lerp(chest,desired,reach);
        if(!Clear(held,next,rot,half))return;
        held.root.SetPositionAndRotation(RootFromCenter(held,next,rot),rot);
        reseat=false;
    }

    bool TryPlacement(out Vector3 position,out Quaternion rotation,out Crate surface)
    {
        position=default;rotation=CarryRotation();surface=null;
        bool seen=Look(placementDistance,out var look);
        // E must still operate the cellar entrance while carrying cargo.
        // Its swept stair passage automatically keeps the camera/box with hero.
        if(seen && IsHatchOne(look.collider) && LookedCrate(look)==null)return false;
        var mainHatch=GameObject.Find("Trapdoor1");
        var entrance=mainHatch?mainHatch.GetComponent<CellarEntrance>():null;
        if(entrance && entrance.WantsCarryInteract(view))return false;
        var target=seen?LookedCrate(look):null;
        if(target!=null && target!=held)
        {
            rotation=Quaternion.LookRotation(Flat(target.root.forward),Vector3.up);
            var b=target.Bounds;
            Vector3 center=new Vector3(b.center.x,b.max.y+HalfSize(held).y+.012f,b.center.z);
            if(CanPlace(center,rotation))
            {
                position=RootFromCenter(held,center,rotation);surface=target;return true;
            }
            return false;
        }
        RaycastHit floor=default;
        if(seen && look.normal.y>.65f)floor=look;
        else
        {
            // If looking ahead, put the box on solid floor in front of the player.
            // Looking up toward a hatch or interaction is left to its own E action.
            if(view.transform.forward.y>.40f)return false;
            var ahead=hero.Feet+Flat(view.transform.forward)*1.10f;
            float closest=4f;
            foreach(var h in Physics.RaycastAll(ahead+Vector3.up*1.15f,Vector3.down,2.65f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!Own(h.collider) && h.normal.y>.65f && h.distance<closest)
                {floor=h;closest=h.distance;}
        }
        if(!floor.collider || Own(floor.collider))return false;
        // Never place it behind a wall even when floor sampling finds a point.
        var centerFloor=floor.point+Vector3.up*(HalfSize(held).y+.015f);
        if(Vector3.Distance(hero.Feet,floor.point)>placementDistance)return false;
        var line=centerFloor-(hero.Feet+Vector3.up*.55f);
        if(line.sqrMagnitude>.001f)
            foreach(var h in Physics.RaycastAll(hero.Feet+Vector3.up*.55f,line.normalized,line.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!Own(h.collider) && h.collider!=floor.collider &&
                   !h.collider.transform.IsChildOf(held.root) && h.distance<line.magnitude-.04f)return false;
        if(!CanPlace(centerFloor,rotation))return false;
        position=RootFromCenter(held,centerFloor,rotation);return true;
    }

    void Drop(Vector3 position,Quaternion rotation)
    {
        var c=held;held=null;
        c.root.SetPositionAndRotation(position,rotation);
        for(int i=0;i<c.colliders.Length;i++)if(c.colliders[i])c.colliders[i].enabled=c.enabled[i];
        c.box.enabled=true;
        Physics.SyncTransforms();
    }

    void DisablePursuit()
    {
        foreach(var root in gameObject.scene.GetRootGameObjects())
        foreach(var chase in root.GetComponentsInChildren<ShrekChaseTrigger>(true))
        {
            chase.EndPursuit();chase.Searching=false;
            chase.StopAllCoroutines();chase.enabled=false;
            // SmokeCoughResponse owns HammerEncounter and disables it.
            foreach(var sceneRoot in gameObject.scene.GetRootGameObjects())
            foreach(var cough in sceneRoot.GetComponentsInChildren<SmokeCoughResponse>(true))
            {
                cough.enabled=false;
                var guard=cough.GetComponent<NavMeshAgent>();
                if(guard && guard.isActiveAndEnabled && guard.isOnNavMesh)
                {guard.isStopped=true;if(!guard.isOnOffMeshLink)guard.ResetPath();}
                foreach(var audio in cough.GetComponentsInChildren<AudioSource>(true))audio.Stop();
                foreach(var animator in cough.GetComponentsInChildren<Animator>(true))animator.speed=0;
                foreach(var b in cough.GetComponentsInChildren<Behaviour>(true))
                    if(b.GetType().Name=="ShrekAnimationAudio" || b.GetType().Name=="ShrekAnimationAudioV2" ||
                       b.GetType().Name=="ShrekRunOverheadShadow")b.enabled=false;
            }
        }
    }

    IEnumerator Ending()
    {
        if(ending)yield break;
        ending=true;EndingInProgress=true;prompt=null;
        DisablePursuit();
        var inventory=hero.GetComponent<SmokeGrenadeInventory>();if(inventory)inventory.enabled=false;
        hero.Player.IsControllable=false;hero.Driver.ResetVerticalVelocity();
        // Lift the panel about a real edge. Calculate the sign that opens up,
        // not down into the player's head, even if the model faces differently.
        Bounds hatchBounds=hatchCollider.bounds;
        Vector3 center=hatchBounds.center;
        Vector3 axis=Flat(hatchPanel.forward);
        Vector3 side=Vector3.Cross(Vector3.up,axis).normalized;
        float extent=Mathf.Abs(side.x)*hatchBounds.extents.x+Mathf.Abs(side.z)*hatchBounds.extents.z;
        float sign=Vector3.Dot(hatchPanel.position-center,side)>=0?1:-1;
        Vector3 hinge=center+side*extent*sign;
        float angle=Vector3.Dot(Quaternion.AngleAxis(90,axis)*(center-hinge),Vector3.up)>0?95:-95;
        var startPosition=hatchPanel.position;var startRotation=hatchPanel.rotation;
        foreach(var collider in hatchPanel.GetComponentsInChildren<Collider>(true))
            if(collider && !collider.isTrigger)collider.enabled=false;
        float t=0;
        while(t<1f)
        {
            t+=Time.unscaledDeltaTime/.9f;
            float u=Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
            Quaternion delta=Quaternion.AngleAxis(angle*u,axis);
            hatchPanel.SetPositionAndRotation(hinge+delta*(startPosition-hinge),delta*startRotation);
            yield return null;
        }
        string movie=System.IO.Path.Combine(Application.streamingAssetsPath,"Shrek-Play-Room-Part-II-Teaser.mp4");
        if(System.IO.File.Exists(movie))
            yield return PlayTeaser(movie);
        if(teaserFinished)
        {
            fade=1f;complete=true;Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
            yield break;
        }
        if(finalTimeline && finalTimeline.playableAsset)
        {
            finalTimeline.gameObject.SetActive(true);finalTimeline.time=0;finalTimeline.Play();
            double duration=finalTimeline.duration;
            float limit=(!double.IsInfinity(duration)&&!double.IsNaN(duration))?Mathf.Clamp((float)duration+2,2,180):30;
            for(float elapsed=0;elapsed<limit;elapsed+=Time.unscaledDeltaTime)
            {if(elapsed>.2f && finalTimeline.state!=PlayState.Playing)break;yield return null;}
        }
        else if(finalVideo && (finalVideo.clip || !string.IsNullOrEmpty(finalVideo.url)))
        {
            finalVideo.gameObject.SetActive(true);finalVideo.Prepare();
            for(float wait=0;!finalVideo.isPrepared && wait<5;wait+=Time.unscaledDeltaTime)yield return null;
            if(finalVideo.isPrepared)
            {
                finalVideo.isLooping=false;finalVideo.Play();
                for(float elapsed=0;elapsed<180;elapsed+=Time.unscaledDeltaTime)
                {if(elapsed>.3f && !finalVideo.isPlaying)break;yield return null;}
            }
            else yield return FallbackCinematic(center);
        }
        else yield return FallbackCinematic(center);
        fade=1f;complete=true;Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
    }

    VideoPlayer teaser;
    bool teaserFinished, previousAudioPause;

    IEnumerator PlayTeaser(string path)
    {
        var host=new GameObject("Hatch 2 - Part II");
        host.transform.SetParent(transform,false);
        previousAudioPause=AudioListener.pause;
        AudioListener.pause=true;
        var sound=host.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.ignoreListenerPause=true;
        sound.spatialBlend=0f;
        teaser=host.AddComponent<VideoPlayer>();
        teaser.playOnAwake=false;
        teaser.isLooping=false;
        teaser.waitForFirstFrame=true;
        teaser.source=VideoSource.Url;
        teaser.url=new Uri(path).AbsoluteUri;
        teaser.renderMode=VideoRenderMode.APIOnly;
        teaser.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;
        teaser.audioOutputMode=VideoAudioOutputMode.AudioSource;
        teaser.controlledAudioTrackCount=1;
        teaser.EnableAudioTrack(0,true);
        teaser.SetTargetAudioSource(0,sound);

        string error=null;
        teaser.errorReceived+=(player,message)=>error=message;
        teaser.loopPointReached+=player=>teaserFinished=true;
        try
        {
            float deadline=Time.realtimeSinceStartup+10f;
            teaser.Prepare();
            while(teaser && !teaser.isPrepared && error==null && Time.realtimeSinceStartup<deadline)
                yield return null;
            if(teaser && teaser.isPrepared && error==null)
            {
                deadline=Time.realtimeSinceStartup+Mathf.Clamp((float)teaser.length+10f,35f,180f);
                teaser.Play();
                while(teaser && !teaserFinished && error==null && Time.realtimeSinceStartup<deadline)
                {
                    if(Input.GetKeyDown(KeyCode.Escape))
                    {
                        teaserFinished=true;
                        break;
                    }
                    yield return null;
                }
            }
            if(!teaserFinished)
                Debug.LogWarning("Hatch 2 movie failed: "+(error ?? "timeout")+". Using original ending.",this);
        }
        finally { ReleaseTeaser(); }
    }

    void ReleaseTeaser()
    {
        if(!teaser)return;
        AudioListener.pause=previousAudioPause;
        teaser.Stop();
        Destroy(teaser.gameObject);
        teaser=null;
    }

    IEnumerator FallbackCinematic(Vector3 hatchCenter)
    {
        // No outro timeline in the public branch. If the user has not supplied one
        // locally, perform a short original in-engine escape shot and fade.
        foreach(var b in view.GetComponents<Behaviour>())
            if(b.GetType().Name=="CinemachineBrain")b.enabled=false;
        Vector3 start=view.transform.position;
        Quaternion rot=view.transform.rotation;
        Quaternion up=Quaternion.LookRotation(Vector3.up,Flat(view.transform.forward));
        Vector3 end=hatchCenter+Vector3.up*.65f;
        for(float elapsed=0;elapsed<2.2f;elapsed+=Time.unscaledDeltaTime)
        {
            float u=Mathf.Clamp01(elapsed/2.2f);
            view.transform.SetPositionAndRotation(Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,u)),Quaternion.Slerp(rot,up,Mathf.SmoothStep(0,1,u*1.7f)));
            fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1f,u));
            yield return null;
        }
    }

    void Restart()
    {
        Time.timeScale=1f;AudioListener.pause=false;EndingInProgress=false;
        SceneManager.LoadScene(gameObject.scene.name);
    }
    void OnDisable(){SetConcealed(false);}
    void OnDestroy(){ReleaseTeaser();if(active==this)active=null;if(ending)EndingInProgress=false;}
    void OnGUI()
    {
        if(!ending && !string.IsNullOrEmpty(prompt) && Event.current.type==EventType.Repaint)
        {
            if(hintStyle==null)hintStyle=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            int h=Mathf.Clamp(Screen.height/32,21,46);hintStyle.fontSize=h;
            float width=h*9.5f;GUI.Box(new Rect((Screen.width-width)/2,Screen.height*.55f,width,h*1.6f),prompt,hintStyle);
        }
        if(!ending)return;
        if(teaser)
        {
            if(Event.current.type!=EventType.Repaint)return;
            int oldDepth=GUI.depth;
            Color oldColor=GUI.color;
            GUI.depth=-32000;
            GUI.color=Color.white;
            var screen=new Rect(0,0,Screen.width,Screen.height);
            GUI.DrawTexture(screen,Texture2D.blackTexture);
            if(teaser.texture)GUI.DrawTexture(screen,teaser.texture,ScaleMode.ScaleToFit,false);
            GUI.color=oldColor;
            GUI.depth=oldDepth;
            return;
        }
        var prior=GUI.color;
        if(fade>0)
        {GUI.color=new Color(0,0,0,fade);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=prior;}
        if(!complete)return;
        if(endStyle==null)endStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        endStyle.fontSize=Mathf.Clamp(Screen.height/13,36,92);endStyle.normal.textColor=Color.white;
        GUI.Label(new Rect(0,Screen.height*.35f,Screen.width,Screen.height*.15f),teaserFinished?"TO BE CONTINUED":"YOU ESCAPED",endStyle);
        float w=Mathf.Min(320,Screen.width*.7f);
        if(GUI.Button(new Rect((Screen.width-w)/2,Screen.height*.60f,w,46),"RETURN TO MAIN MENU"))Restart();
    }
}
