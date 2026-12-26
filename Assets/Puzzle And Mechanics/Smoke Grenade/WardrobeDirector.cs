using UnityEngine;
using UnityEngine.AI;
using Character = GameCreator.Runtime.Characters.Character;

internal sealed class WardrobeDirector
{
    enum Step { Free, Enter, Hide, Leave, Rip, Execute, Dead }
    Step step;
    readonly Transform shoulder, elbow, wrist;
    Quaternion shoulderStart, elbowStart;
    bool reaching;
    readonly Character player;
    readonly Transform guard, container;
    readonly ShrekChaseTrigger chase;
    readonly NavMeshAgent agent;
    readonly SmokeCoughResponse smoke;
    readonly WardrobeModel.Kit kit;
    readonly WardrobeModel[] cabinets;
    readonly NavMeshPath path = new NavMeshPath();
    readonly RaycastHit[] hits = new RaycastHit[40];
    readonly Vector3[] patrol = {
        new Vector3(3.6f,0,3),new Vector3(3.6f,0,18),new Vector3(-6,0,18),
        new Vector3(-6,0,34.8f),new Vector3(-6,0,49.2f),new Vector3(13.2f,0,49.2f),
        new Vector3(13.2f,0,34.8f),new Vector3(13.2f,0,18),new Vector3(3.6f,0,18),
        new Vector3(-6,0,18),new Vector3(-6,0,34.8f),new Vector3(13.2f,0,34.8f),
        new Vector3(13.2f,0,18),new Vector3(3.6f,0,18)
    };
    WardrobeModel current, focus;
    Vector3 feet, cameraStart, waypoint, past;
    Quaternion initial;
    Behaviour inventory;
    bool witnessed, locked, priorControl, heading, pass, patrolActive, latched, exitClear;
    float since, timer, originalStop, lean, nextUse, blockedFor, lastDistance;
    int route;
    GUIStyle label;
    internal bool Occupied => step!=Step.Free && step!=Step.Dead;
    internal bool BlocksCombat => Occupied || patrolActive;
    internal bool Executing => step==Step.Execute;
    internal bool Searching => patrolActive;
    float Age => Time.time-since;
    bool Navigable => chase.IsChasing && agent.isActiveAndEnabled && agent.isOnNavMesh;
    bool Blind => smoke.IsCoughing || (Navigable && agent.isStopped && step!=Step.Rip);
    static float S(float x) => Mathf.SmoothStep(0,1,x);
    internal WardrobeDirector(Character hero,ShrekChaseTrigger owner,NavMeshAgent mover)
    {
        player=hero; chase=owner; agent=mover; guard=mover.transform;
        smoke=guard.GetComponent<SmokeCoughResponse>();
        foreach(var bone in guard.GetComponentsInChildren<Transform>(true))
        {
            if(bone.name=="DEF-upper_arm.L") shoulder=bone;
            if(bone.name=="DEF-forearm.L") elbow=bone;
            if(bone.name=="DEF-hand.L") wrist=bone;
        }
        container=new GameObject("Hall wardrobes").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(container.gameObject,guard.gameObject.scene);
        kit=new WardrobeModel.Kit();
        cabinets=new[]{Place(8.52f,18.69f,180,1),Place(-6.69f,26.1f,90,2),Place(13.89f,29.4f,-90,3)};
    }
    WardrobeModel Place(float x,float z,int yaw,int index)
    {
        Vector3 floor=new Vector3(x,.055f,z);
        if(Physics.Raycast(floor+Vector3.up*.75f,Vector3.down,out var h,1.1f,~0,QueryTriggerInteraction.Ignore))
            floor.y=h.point.y;
        return new WardrobeModel(kit,container,floor,yaw,index);
    }
    internal bool Clear(Vector3 a,Vector3 b)
    {
        Vector3 delta=b-a;
        int n=Physics.RaycastNonAlloc(a,delta.normalized,hits,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            Transform t=hits[i].collider.transform;
            if(!t.IsChildOf(guard) && !t.IsChildOf(player.transform)) return false;
        }
        return n<hits.Length;
    }
    internal bool SeesPlayer()
    {
        if(!Navigable || Blind || (chase.Cellar && chase.Cellar.Concealed)) return false;
        Vector3 eyes=guard.position+Vector3.up*1.68f;
        Vector3 chest=player.transform.position+Vector3.up*.16f;
        Vector3 flat=Vector3.ProjectOnPlane(chest-eyes,Vector3.up);
        if(flat.sqrMagnitude>18*18 || Vector3.Dot(guard.forward,flat.normalized)<.5736f) return false;
        return Clear(eyes,chest) || Clear(eyes,player.transform.position+Vector3.up*.47f);
    }
    WardrobeModel Looking(Camera cam)
    {
        if(!cam || Time.time<nextUse || !player.Player.IsControllable) return null;
        Ray ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
        int n=Physics.RaycastNonAlloc(ray,hits,2.15f,~0,QueryTriggerInteraction.Ignore);
        Collider first=null;float nearest=2.16f;
        for(int k=0;k<n;k++)
        {
            if(hits[k].collider.transform.IsChildOf(player.transform) || hits[k].distance>=nearest) continue;
            nearest=hits[k].distance; first=hits[k].collider;
        }
        foreach(var c in cabinets)
        {
            if(first!=c.front) continue;
            Vector3 rel=c.root.InverseTransformPoint(player.transform.position);
            if(rel.z>.36f && Mathf.Abs(rel.x)<1.26f && rel.z<2.2f) return c;
        }
        return null;
    }
    void Lock()
    {
        priorControl=player.Player.IsControllable;
        player.Player.IsControllable=false; locked=true;
        inventory=player.GetComponent("SmokeGrenadeInventory") as Behaviour;
        if(inventory && inventory.enabled) inventory.enabled=false;
        else inventory=null;
    }
    void Unlock()
    {
        if(!locked) return;
        if(player && player.Player!=null) player.Player.IsControllable=priorControl;
        if(inventory) inventory.enabled=true;
        inventory=null; locked=false;
    }
    void State(Step next){ step=next; since=Time.time; latched=false; }
    void Enter(Camera cam)
    {
        current=focus; focus=null; feet=player.Feet;
        cameraStart=cam.transform.position;initial=cam.transform.rotation;lean=0;
        blockedFor=0;lastDistance=float.MaxValue;witnessed=SeesPlayer(); Lock(); State(Step.Enter);
        current.Play(kit.hinge,.78f,1.13f);
        StartSearch(); heading=false; pass=true;
    }
    internal void PatrolAfterHiding()
    {
        if(Occupied)return;
        StartSearch();
        heading=pass=witnessed=false;
        past=Vector3.zero;
    }
    internal void PursueWitness()
    {
        if(!Occupied)StopSearch();
    }
    void StartSearch()
    {
        if(!patrolActive)
        {
            originalStop=agent.stoppingDistance;
            patrolActive=true; chase.Searching=true;
        }
        timer=0;
    }
    void StopSearch()
    {
        if(!patrolActive)return;
        patrolActive=false; heading=false; pass=false;
        if(chase) chase.Searching=false;
        if(agent)agent.stoppingDistance=originalStop;
    }
    void CloseSound()
    {
        if(latched)return;
        latched=true; current.Play(kit.latch,.73f);
    }
    Vector3 Outside => current.At(0,0,1.19f);
    Vector3 Inside => current.At(0,.008f,-.012f);
    internal void Frame(Camera cam,bool busy,bool down)
    {
        Relax();
        focus=null;
        if(down || !player || player.IsDead || player.Player==null || player.Driver==null || Time.timeScale<=0f)return;
        if(step==Step.Free)
        {
            if(!busy) focus=Looking(cam);
            if(focus!=null && Input.GetKeyDown(KeyCode.E)) Enter(cam);
        }
        if(Occupied)
        {
            player.Player.IsControllable=false;
            float t=Age;
            if(step==Step.Enter)
            {
                current.Open(S(t/.59f)*(1-S((t-1.26f)/.56f)));
                Vector3 approach=Vector3.Lerp(feet,Outside,S(t/.48f));
                player.Driver.SetPosition(Vector3.Lerp(approach,Inside,S((t-.49f)/.72f)));
                if(!witnessed && t<1.69f && SeesPlayer()) { witnessed=true; heading=false; timer=0; }
                if(t>=1.76f) CloseSound();
                if(t>=1.84f) { State(Step.Hide);exitClear=false; }
            }
            else if(step==Step.Leave)
            {
                current.Open(S(t/.54f)*(1-S((t-1.15f)/.53f)));
                player.Driver.SetPosition(Vector3.Lerp(Inside,Outside,S((t-.41f)/.69f)));
                if(t>=1.61f) CloseSound();
                if(t>=1.69f)
                {
                    current.Open(0);Unlock();State(Step.Free);nextUse=Time.time+.4f;
                    if(!chase.IsChasing)StopSearch();
                }
            }
            else
            {
                player.Driver.SetPosition(Inside);
                if(step==Step.Hide)
                {
                    lean=Mathf.MoveTowards(lean,Input.GetKey(KeyCode.A)?-1:Input.GetKey(KeyCode.D)?1:0,Time.deltaTime*4);
                    exitClear=!witnessed && (!Navigable || (guard.position-Outside).sqrMagnitude>.86f);
                    if(exitClear && Input.GetKeyDown(KeyCode.E))
                    {
                        State(Step.Leave);current.Play(kit.hinge,.72f,1.19f);
                    }
                }
                if(step==Step.Rip)
                {
                    if(smoke.IsCoughing || busy) { since+=Time.deltaTime; return; }
                    if(!latched && t>.36f){latched=true;current.Play(kit.breach,1);}
                    current.Open(S((t-.38f)/.31f)+.06f*Mathf.Sin(S((t-.69f)/.22f)*Mathf.PI));
                    if(t>1.03f)State(Step.Execute);
                }
            }
        }
        if(step==Step.Hide && witnessed && !Navigable && Age>5f)witnessed=false;
        if(!patrolActive || !Navigable || busy || smoke.IsCoughing || agent.isStopped)return;
        if((step==Step.Free || step==Step.Leave && Age>.74f) && SeesPlayer())
        {
            if(step==Step.Leave) { witnessed=true; return; }
            StopSearch();agent.SetDestination(player.transform.position);return;
        }
        if(step==Step.Free && witnessed)
        {
            StopSearch();agent.SetDestination(player.transform.position);return;
        }
        if(step==Step.Execute || step==Step.Rip)return;
        if(Time.time>=timer)
        {
            timer=Time.time+.2f;
            Navigate();
        }
    }

    bool Plan(Vector3 goal)
    {
        if(!NavMesh.SamplePosition(goal,out var sample,1.15f,agent.areaMask)) return false;
        if(!agent.CalculatePath(sample.position,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
        if(!agent.SetPath(path))return false;
        waypoint=sample.position; heading=true;
        if(!witnessed){lastDistance=float.MaxValue;blockedFor=0;}
        return true;
    }
    static float Range(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
    void Navigate()
    {
        agent.stoppingDistance=.08f;
        if(witnessed && Occupied && step!=Step.Leave)
        {
            Vector3 spot=current.At(0,0,1.31f);
            if(Range(guard.position,spot)<.38f && Clear(guard.position+Vector3.up*1.42f,current.At(0,1.2f,.42f)))
            {
                agent.ResetPath();
                guard.rotation=Quaternion.LookRotation(-current.root.forward);
                if(step==Step.Hide)
                {
                    State(Step.Rip);
                }
                return;
            }
            float distanceToDoor=Range(guard.position,spot);
            if(distanceToDoor<lastDistance-.03f)blockedFor=0;
            else blockedFor+=.2f;
            lastDistance=distanceToDoor;
            if(blockedFor>6f && step==Step.Hide)
            {
                witnessed=false; heading=false; pass=true;blockedFor=0;return;
            }
            if(!agent.pathPending && (!heading || !agent.hasPath || agent.isPathStale || agent.pathStatus!=NavMeshPathStatus.PathComplete))
            {
                heading=Plan(spot);
                if(!heading)
                {
                    // Retry along the same frontage, never execute from across a wall.
                    heading=Plan(current.At(.25f,0,1.33f)) || Plan(current.At(-.25f,0,1.33f));
                    if(!heading && Age>5f){witnessed=false; pass=true;}
                }
            }
            return;
        }
        if(heading)
        {
            if(agent.pathPending)return;
            float distance=agent.remainingDistance;
            blockedFor=distance<lastDistance-.035f ? 0:blockedFor+.2f;
            lastDistance=distance;
            if(agent.hasPath && !agent.isPathStale && Range(guard.position,waypoint)>.43f && blockedFor<3f)return;
            heading=false;
            if(pass && past!=Vector3.zero)
            {
                Vector3 goal=past;past=Vector3.zero;
                if(Plan(goal))return;
            }
            pass=false;
        }
        if(pass)
        {
            Vector3 line=current.At(0,0,1.42f);
            Vector3 along=current.root.right;
            float dir=Vector3.Dot(guard.position-line,along)<0?1:-1;
            past=line+along*(dir*4.25f);
            if(Plan(line))return;
            if(Plan(past)){past=Vector3.zero;return;}
            pass=false;
        }
        for(int j=0;j<patrol.Length;j++)
        {
            Vector3 p=patrol[route];route=(route+1)%patrol.Length;
            if(Range(p,guard.position)>2 && Plan(p))return;
        }
    }

    void Relax()
    {
        if(!reaching)return;
        if(shoulder)shoulder.localRotation=shoulderStart;
        if(elbow)elbow.localRotation=elbowStart;
        reaching=false;
    }
    // Pull the ring on the right leaf with the free left hand.
    internal void PullDoor()
    {
        if(step!=Step.Rip || !shoulder || !elbow || !wrist || smoke.IsCoughing)return;
        float weight=S(Age/.36f)*(1-S((Age-.67f)/.34f));
        if(weight<=0)return;
        var a=shoulder.position;
        float upper=Vector3.Distance(a,elbow.position),lower=Vector3.Distance(elbow.position,wrist.position);
        if(upper<.01f || lower<.01f)return;
        var grip=current.right.TransformPoint(-.497f,1.06f,.10f)+current.root.forward*.07f;
        var axis=(grip-a).normalized;
        float d=Mathf.Clamp(Vector3.Distance(a,grip),Mathf.Abs(upper-lower)+.003f,(upper+lower)*.994f);
        float along=(upper*upper-lower*lower+d*d)/(2*d);
        var pole=Vector3.ProjectOnPlane(-guard.right-Vector3.up*.72f,axis).normalized;
        var bend=a+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
        shoulderStart=shoulder.localRotation;elbowStart=elbow.localRotation;reaching=true;
        Quaternion turn=Quaternion.FromToRotation(elbow.position-a,bend-a);
        shoulder.rotation=Quaternion.Slerp(shoulder.rotation,turn*shoulder.rotation,weight);
        turn=Quaternion.FromToRotation(wrist.position-elbow.position,a+axis*d-elbow.position);
        elbow.rotation=Quaternion.Slerp(elbow.rotation,turn*elbow.rotation,weight);
    }

    internal void CameraPose(ref Vector3 pos,ref Quaternion rot)
    {
        if(!Occupied)return;
        float t=Age;
        Vector3 eye=current.At(-lean*.028f,1.54f+.006f*Mathf.Sin(Time.time*3),.153f);
        Quaternion outwards=current.root.rotation*Quaternion.Euler(2,lean*10,0);
        if(step==Step.Enter)
        {
            Vector3 mid=current.At(0,1.56f,1.19f);
            pos=Vector3.Lerp(Vector3.Lerp(cameraStart,mid,S(t/.48f)),eye,S((t-.49f)/.77f));
            rot=Quaternion.Slerp(initial,outwards,S((t-.62f)/.8f));
        }
        else if(step==Step.Leave)
        {
            pos=Vector3.Lerp(eye,pos,S((t-.42f)/.79f));
            rot=Quaternion.Slerp(outwards,rot,S((t-.66f)/.69f));
        }
        else { pos=eye; rot=outwards; }
    }
    internal void Fatal(out Vector3 start,out Quaternion angle)
    {
        start=current.At(0,1.54f,.153f);angle=current.root.rotation;
        Unlock();StopSearch();State(Step.Dead);
    }
    internal void Prompt()
    {
        if(Time.timeScale<=0 || Event.current.type!=EventType.Repaint)return;
        if(focus==null && (step!=Step.Hide || !exitClear))return;
        int size=Mathf.Clamp(Screen.height/34,18,42);
        if(label==null)label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        label.fontSize=size;label.normal.textColor=new Color(1,.91f,.74f);
        var r=new Rect((Screen.width-size*1.64f)/2,Screen.height*(focus!=null?.55f:.85f),size*1.64f,size*1.64f);
        Color old=GUI.color;
        GUI.color=new Color(.8f,.69f,.5f,.9f);GUI.DrawTexture(r,Texture2D.whiteTexture);
        r.x+=2;r.y+=2;r.width-=4;r.height-=4;
        GUI.color=new Color(.034f,.026f,.02f,.94f);GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.Label(r,"E",label);GUI.color=old;
    }
    internal void Reset()
    {
        Relax();
        if(Occupied && player && player.Driver!=null)player.Driver.SetPosition(Outside);
        if(current!=null)current.Open(0);
        Unlock();StopSearch();State(Step.Free);focus=null;witnessed=false;
    }
    internal void Dispose()
    {
        if(container)Object.Destroy(container.gameObject);
        kit.Dispose();
    }
}
