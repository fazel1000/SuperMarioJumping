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
    readonly Transform guard;
    readonly ShrekChaseTrigger chase;
    readonly NavMeshAgent agent;
    readonly SmokeCoughResponse smoke;
    readonly WardrobeModel.Kit kit;
    readonly WardrobeModel[] cabinets;
    readonly EquipmentRoomDoor exitDoor;
    Vector3 priorRoomFeet;
    bool haveRoomFeet, finalVisit, finalWitness;
    float entranceSeenAt=-100f, nextDoorLinkCheck;
    NavMeshLinkInstance finalDoorLink;
    readonly NavMeshPath finalDoorPath=new NavMeshPath();
    readonly NavMeshPath path = new NavMeshPath();
    readonly RaycastHit[] hits = new RaycastHit[40];
    // One anchor per corridor sector, not a repeated sequence of nearby junctions.
    // These are centres of the main floor grid in Shrek Play Room. NavMesh sampling
    // and a complete path check below handle doors, obstacles and absent sectors.
    static readonly Vector3[] patrol = {
        new Vector3(3.6f,0,7.2f),        // entrance stem
        new Vector3(-2.4f,0,18),         // near cross-corridor, west
        new Vector3(9.6f,0,18),          // near cross-corridor, east
        new Vector3(-6,0,26.4f),         // west side, near half
        new Vector3(13.2f,0,26.4f),      // east side, near half
        new Vector3(3.6f,0,34.8f),       // middle cross-corridor
        new Vector3(-6,0,42),            // west side, far half
        new Vector3(13.2f,0,42),         // east side, far half
        new Vector3(3.6f,0,49.2f),       // far cross-corridor
        new Vector3(8.4f,0,49.2f)       // far cross-corridor, east; never inside final room
    };
    readonly int[] patrolOrder = new int[patrol.Length];
    int patrolCursor = patrol.Length, lastPatrol = -1;
    bool departCellar, departFinalRoom;
    WardrobeModel current, focus;
    Vector3 feet, cameraStart, waypoint, past;
    Quaternion initial;
    Behaviour inventory;
    bool witnessed, locked, priorControl, heading, pass, patrolActive, latched, exitClear;
    float since, timer, originalStop, lean, nextUse, blockedFor, lastDistance;
    GUIStyle label;
    internal bool Occupied => step!=Step.Free && step!=Step.Dead;
    bool GuardInFinalRoom => finalVisit && InsideFinalRoom(guard.position);
    internal bool FinalRoomBlocksCombat => finalVisit && (!finalWitness || (!exitDoor.FullyOpen && !GuardInFinalRoom));
    internal bool FinalRoomExecution => finalVisit && finalWitness && (exitDoor.FullyOpen || GuardInFinalRoom) &&
        !CardboardEscapeController.EndingInProgress;
    internal bool BlocksCombat => Occupied || patrolActive || FinalRoomBlocksCombat;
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
        kit=new WardrobeModel.Kit();
        var saved=new System.Collections.Generic.List<WardrobeModel>();
        foreach(var sceneRoot in guard.gameObject.scene.GetRootGameObjects())
        {
            foreach(var item in sceneRoot.GetComponentsInChildren<WardrobeSceneLayout>(true))
                if(item.left && item.right && item.front && item.source)
                    saved.Add(new WardrobeModel(item));
            foreach(var item in sceneRoot.GetComponentsInChildren<EquipmentRoomDoor>(true))
                if(item.IsCloseOnly && item.transform.parent && item.transform.parent.name=="Door Enter (3)" &&
                   item.transform.parent.parent && item.transform.parent.parent.name=="Exit Stairs" &&
                   item.transform.name=="Enter Door Handle")
                    exitDoor=item;
        }
        cabinets=saved.ToArray();
        if(cabinets.Length==0)
            Debug.LogError("No saved wardrobe layout. Open Shrek Play Room in the Unity Editor to prepare the scene.",guard);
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
        if(!Navigable || Blind || (chase.Cellar && chase.Cellar.Concealed) ||
           (finalVisit && !finalWitness && exitDoor.ClosingOrClosed)) return false;
        return PlayerInSight();
    }
    bool PlayerInSight()
    {
        Vector3 eyes=guard.position+Vector3.up*1.68f;
        Vector3 chest=player.transform.position+Vector3.up*.16f;
        Vector3 flat=Vector3.ProjectOnPlane(chest-eyes,Vector3.up);
        if(flat.sqrMagnitude>18*18 || Vector3.Dot(guard.forward,flat.normalized)<.5736f) return false;
        return Clear(eyes,chest) || Clear(eyes,player.transform.position+Vector3.up*.47f);
    }
    // Final room is a separate visit, not a wardrobe. Anchor the actual
    // scene's footprint to the lower hinge: x=[-3.10,1.70], z=[0,4.83].
    // The upstairs doorway is deliberately not an entry into this visit.
    static bool RoomInterior(Vector3 p,float margin=0)
        => p.x>=-3.10f-margin && p.x<=1.70f+margin &&
           p.z>.06f-margin && p.z<=4.83f+margin &&
           p.y>=-.35f-margin && p.y<=5.15f+margin;
    bool InsideFinalRoom(Vector3 world,float margin=0)
        => exitDoor && RoomInterior(exitDoor.RoomLocal(world),margin);
    static bool EntranceBand(Vector3 p)
        => p.x>-.22f && p.x<1.12f && p.y>-.30f && p.y<1.20f &&
           p.z>-.80f && p.z<.70f;
    static bool CrossedEntrance(Vector3 from,Vector3 to)
    {
        if(from.z>.06f || to.z<=.06f || to.z-from.z<.0001f ||
           (to-from).sqrMagnitude>4f)return false;
        Vector3 crossing=Vector3.Lerp(from,to,(.06f-from.z)/(to.z-from.z));
        return EntranceBand(crossing) && RoomInterior(to,.12f);
    }
    bool CanWitnessRoom()
        => Navigable && (!smoke || !smoke.IsCoughing) &&
           (!chase.Cellar || !chase.Cellar.Concealed) && PlayerInSight();

    void BeginFinalSearch()
    {
        if(patrolActive)return;
        StartSearch();
        heading=pass=witnessed=false;
        past=Vector3.zero;
        departCellar=false;
        departFinalRoom=!finalWitness && exitDoor &&
            Range(guard.position,exitDoor.RoomPoint(Vector3.zero))<4.5f;
        if(Navigable && !agent.isOnOffMeshLink)agent.ResetPath();
    }
    void ResetFinalRoute()
    {
        heading=pass=false;
        past=Vector3.zero;
        timer=0;
        if(Navigable && !agent.isOnOffMeshLink)agent.ResetPath();
    }
    void EndFinalVisit()
    {
        if(!finalVisit)return;
        finalVisit=finalWitness=false;
        departFinalRoom=false;
        entranceSeenAt=-100f;
        if(exitDoor)exitDoor.EndRoomVisit();
        ResetFinalRoute();
        // If Shrek did not see the player leave, keep the corridor patrol.
        // The ordinary sight check below will reacquire when actually visible.
    }
    void FinalRoomFrame()
    {
        if(!exitDoor || !exitDoor.doorTransform)return;
        CheckFinalDoorLink();
        Vector3 local=exitDoor.RoomLocal(player.Feet);
        if(!finalVisit)
        {
            if(!exitDoor.ClosingOrClosed && EntranceBand(local) && CanWitnessRoom())
                entranceSeenAt=Time.time;
            if(haveRoomFeet && CrossedEntrance(priorRoomFeet,local))
            {
                finalVisit=true;
                witnessed=false;
                // Previous visible threshold sample covers a last-frame turn
                // or occlusion as the player crosses the door.
                finalWitness=Time.time-entranceSeenAt<=.35f ||
                    (!exitDoor.ClosingOrClosed && CanWitnessRoom());
                ResetFinalRoute();
                if(!finalWitness && patrolActive)
                {
                    departCellar=false;
                    departFinalRoom=Range(guard.position,exitDoor.RoomPoint(Vector3.zero))<4.5f;
                    patrolCursor=patrolOrder.Length;
                }
            }
        }
        priorRoomFeet=local;
        haveRoomFeet=true;
        if(!finalVisit)return;
        if(!RoomInterior(local,.24f))
        {
            bool wasWitness=finalWitness;
            EndFinalVisit();
            if(wasWitness)StopSearch();
            return;
        }
        // Only genuine line of sight while the entry is still open can
        // turn an unseen visit into a witnessed one. Once closure begins,
        // the decision is latched until exit; no x-ray pursuit in the room.
        if(!finalWitness && !exitDoor.ClosingOrClosed && CanWitnessRoom())
        {
            finalWitness=true;
            ResetFinalRoute();
        }
        if(finalWitness && (exitDoor.FullyOpen || GuardInFinalRoom))
        {
            CheckFinalDoorLink();
            if(patrolActive)StopSearch();
            return;
        }
        // Unseen: patrol outside, even while the door is open. If Shrek later
        // actually sees through the open doorway, normal chase resumes.
        // Witnessed and closing: this route is owned until opening finishes.
        BeginFinalSearch();
    }

    void RemoveFinalDoorLink()
    {
        if(finalDoorLink.valid)finalDoorLink.Remove();
    }

    // A 0.90m authored doorway can be narrower than the baked Humanoid's
    // diameter (1m), even though this Shrek's live agent diameter is .60m.
    // Bridge only a genuinely clear opened doorway, and only when the baked
    // polygons on the two sides otherwise have no complete path.
    void CheckFinalDoorLink()
    {
        if(!exitDoor.FullyOpen)
        {
            if(finalDoorLink.valid && (!Navigable || !agent.isOnOffMeshLink))
                RemoveFinalDoorLink();
            return;
        }
        if(!finalVisit || !finalWitness || !Navigable || finalDoorLink.valid ||
           Time.time<nextDoorLinkCheck)return;
        nextDoorLinkCheck=Time.time+1f;
        var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        if(!SampleDoorLanding(false,filter,out var outside) ||
           !SampleDoorLanding(true,filter,out var inside))return;
        // Do not let an artificial link bypass an actual wall, closed leaf
        // or obstacle. The sampled landings must lie on the lower floor.
        for(int side=-1;side<=1;side++)
        {
            float x=.45f+side*.27f;
            if(!Clear(exitDoor.RoomPoint(new Vector3(x,1.0f,-.85f)),
                      exitDoor.RoomPoint(new Vector3(x,1.0f,.85f))))return;
        }
        if(NavMesh.CalculatePath(outside,inside,filter,finalDoorPath) &&
           finalDoorPath.status==NavMeshPathStatus.PathComplete)return;
        finalDoorLink=NavMesh.AddLink(new NavMeshLinkData{
            startPosition=outside,endPosition=inside,width=.12f,
            costModifier=-1,bidirectional=true,area=0,agentTypeID=agent.agentTypeID});
    }

    bool SampleDoorLanding(bool inside,NavMeshQueryFilter filter,out Vector3 position)
    {
        for(int i=0;i<3;i++)
        {
            float z=(inside?1:-1)*(.85f+i*.35f);
            if(!NavMesh.SamplePosition(exitDoor.RoomPoint(new Vector3(.45f,0,z)),
                                       out var sample,.60f,filter))continue;
            Vector3 p=exitDoor.RoomLocal(sample.position);
            if(Mathf.Abs(p.x-.45f)>.28f || Mathf.Abs(p.y)>.5f ||
               (inside ? p.z<.35f : p.z>-.35f))continue;
            position=sample.position;
            return true;
        }
        position=Vector3.zero;
        return false;
    }

    void NavigateFinalDoor()
    {
        if(agent.isOnOffMeshLink || !finalWitness || !exitDoor)return;
        Vector3 spot=exitDoor.RoomPoint(new Vector3(.45f,0,-.85f));
        Vector3 front=exitDoor.RoomPoint(new Vector3(.45f,1.40f,-.12f));
        agent.stoppingDistance=.08f;
        if(Range(guard.position,spot)<.55f && Mathf.Abs(guard.position.y-spot.y)<.65f &&
           Clear(guard.position+Vector3.up*1.42f,front))
        {
            agent.ResetPath();
            heading=false;
            Vector3 aim=Vector3.ProjectOnPlane(front-guard.position,Vector3.up);
            if(aim.sqrMagnitude>.01f)
                guard.rotation=Quaternion.RotateTowards(guard.rotation,Quaternion.LookRotation(aim),90f);
            // Existing SFX and animated opening. Never open for an unseen visit.
            if(exitDoor.FullyClosed)exitDoor.OpenForWitness();
            return;
        }
        if(agent.pathPending)return;
        if(heading && agent.hasPath && !agent.isPathStale &&
           agent.pathStatus==NavMeshPathStatus.PathComplete &&
           Range(guard.position,waypoint)>.23f)
        {
            float distance=agent.remainingDistance;
            blockedFor=distance<lastDistance-.035f?0:blockedFor+.2f;
            lastDistance=distance;
            if(blockedFor<3f)return;
        }
        heading=false;
        blockedFor=0;lastDistance=float.MaxValue;
        agent.ResetPath();
        // Retry the actual exterior frontage; never trigger a breach remotely.
        if(!Plan(spot,false,true) &&
           !Plan(exitDoor.RoomPoint(new Vector3(.28f,0,-.92f)),false,true) &&
           !Plan(exitDoor.RoomPoint(new Vector3(.62f,0,-.92f)),false,true))
            timer=Time.time+1f;
    }

    internal bool CanEnter(Camera cam) => step==Step.Free && !finalVisit && Looking(cam)!=null;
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
    readonly WardrobeVision vision=new WardrobeVision();
    void State(Step next)
    {
        step=next; since=Time.time; latched=false;
        if(next==Step.Enter)CardboardEscapeController.ConcealBox(true);
        if(next==Step.Free || next==Step.Dead)
        {
            CardboardEscapeController.ConcealBox(false);
            vision.Clear();
        }
    }
    void Enter(Camera cam)
    {
        current=focus; focus=null; feet=player.Feet;
        cameraStart=cam.transform.position;initial=cam.transform.rotation;lean=0;
        blockedFor=0;lastDistance=float.MaxValue;witnessed=SeesPlayer(); Lock(); State(Step.Enter);
        current.Play(kit.hinge,.78f,1.13f);
        StartSearch(); heading=false; pass=true;
        departCellar=false;
    }
    internal void PatrolAfterHiding()
    {
        if(Occupied)return;
        StartSearch();
        heading=pass=witnessed=false;
        past=Vector3.zero;
        // Start the unseen-cellar search by leaving this area, if a distant
        // corridor is reachable; then continue the ordinary shuffled circuit.
        patrolCursor=patrolOrder.Length;
        departCellar=true;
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
            patrolCursor=patrolOrder.Length;
            departCellar=false;departFinalRoom=false;
        }
        timer=0;
    }
    void StopSearch()
    {
        if(!patrolActive)return;
        patrolActive=false; heading=false; pass=false; departCellar=departFinalRoom=false;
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
        if(down || !player || player.IsDead || CardboardEscapeController.EndingInProgress)
        {
            vision.Clear();
            CardboardEscapeController.ConcealBox(false);
            if(finalVisit){EndFinalVisit();StopSearch();}
            if(finalDoorLink.valid && (!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh || !agent.isOnOffMeshLink))
                RemoveFinalDoorLink();
            haveRoomFeet=false;
            return;
        }
        if(player.Player==null || player.Driver==null || Time.timeScale<=0f)return;
        if(step==Step.Free)
        {
            FinalRoomFrame();
            if(!busy && !finalVisit) focus=Looking(cam);
            if(focus!=null && !CardboardEscapeController.InteractConsumed && Input.GetKeyDown(KeyCode.E)) Enter(cam);
        }
        if(Occupied)
        {
            player.Player.IsControllable=false;
            float t=Age;
            float shade=step==Step.Enter ? S((t-.55f)/.95f) :
                step==Step.Leave ? 1-S(t/.75f) : step==Step.Hide ? 1 : 0;
            vision.Frame(shade,step==Step.Hide);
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
                    if(exitClear && !CardboardEscapeController.InteractConsumed && Input.GetKeyDown(KeyCode.E))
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
        if(!finalVisit && (step==Step.Free || step==Step.Leave && Age>.74f) && SeesPlayer())
        {
            if(step==Step.Leave) { witnessed=true; return; }
            StopSearch();agent.SetDestination(player.transform.position);return;
        }
        if(!finalVisit && step==Step.Free && witnessed)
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

    bool Plan(Vector3 goal,bool patrolGoal=false,bool outsideFinal=false)
    {
        var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        if(!NavMesh.SamplePosition(goal,out var sample,1.15f,filter)) return false;
        if(patrolGoal && (Mathf.Abs(sample.position.y-goal.y)>.8f ||
                          Range(sample.position,guard.position)<2f))return false;
        if((patrolGoal || outsideFinal) && InsideFinalRoom(sample.position))return false;
        if(!agent.CalculatePath(sample.position,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
        if((patrolGoal || outsideFinal) && !InsideFinalRoom(guard.position))
            foreach(var corner in path.corners)
                if(InsideFinalRoom(corner))return false;
        if(!agent.SetPath(path))return false;
        waypoint=sample.position; heading=true;
        if(!witnessed){lastDistance=float.MaxValue;blockedFor=0;}
        return true;
    }
    static float Range(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;

    void SwapPatrol(int first,int second)
    {
        int value=patrolOrder[first];patrolOrder[first]=patrolOrder[second];patrolOrder[second]=value;
    }
    void ShufflePatrol()
    {
        for(int i=0;i<patrolOrder.Length;i++)patrolOrder[i]=i;
        // Fisher-Yates: every sector appears once per circuit; never favour a
        // waypoint merely because it lies close to the player's hiding spot.
        for(int i=patrolOrder.Length-1;i>0;i--)
            SwapPatrol(i,Random.Range(0,i+1));

        int departureCount=0;
        if(departCellar && chase.Cellar)
        {
            // Prefer a destination well clear of the hatch on the first leg.
            // Distant entries remain randomly ordered, and nearer ones are
            // retained as fallbacks if every distant path is blocked.
            Vector3 hatch=chase.Cellar.transform.position;
            for(int i=0;i<patrolOrder.Length;i++)
                if(Range(patrol[patrolOrder[i]],hatch)>=14f)
                    SwapPatrol(departureCount++,i);
        }
        if(departFinalRoom && finalVisit && exitDoor)
        {
            // A nearby unseen Shrek should leave the doorway behind,
            // not try a succession of equally close patrol destinations.
            Vector3 sill=exitDoor.RoomPoint(Vector3.zero);
            for(int i=0;i<patrolOrder.Length;i++)
                if(Range(patrol[patrolOrder[i]],sill)>=6f)
                    SwapPatrol(departureCount++,i);
        }
        // Avoid an immediate repeat at a circuit boundary where possible,
        // without sacrificing the first leg away from the cellar.
        int alternatives=departureCount>0 ? departureCount : patrolOrder.Length;
        // Put the previous destination last in this priority group. Even if
        // the first few alternatives are blocked, try the other sectors first.
        for(int i=0;i<alternatives-1;i++)
            if(patrolOrder[i]==lastPatrol){SwapPatrol(i,alternatives-1);break;}
        patrolCursor=0;
    }
    bool NextPatrol()
    {
        if(patrolCursor>=patrolOrder.Length)ShufflePatrol();
        // Try the remaining sectors of this circuit at most once. A blocked
        // door or temporarily unavailable NavMesh is retried on the next
        // circuit, not by constantly issuing destinations near the hatch.
        while(patrolCursor<patrolOrder.Length)
        {
            // Keep the special departure choice and visit each sector once per circuit.
            if(!departCellar && !departFinalRoom && chase.PatrolDistanceMultiplier!=1f)
            {
                float first=Range(patrol[patrolOrder[patrolCursor]],guard.position);
                float desired=first*chase.PatrolDistanceMultiplier;
                float error=Mathf.Abs(first-desired);
                int best=patrolCursor;
                for(int i=patrolCursor+1;i<patrolOrder.Length;i++)
                {
                    float d=Range(patrol[patrolOrder[i]],guard.position);
                    if(d<=2f || Mathf.Abs(d-desired)>=error)continue;
                    best=i;
                    error=Mathf.Abs(d-desired);
                }
                if(best!=patrolCursor)SwapPatrol(best,patrolCursor);
            }
            int index=patrolOrder[patrolCursor++];
            if(Range(patrol[index],guard.position)<=2f || !Plan(patrol[index],true))continue;
            lastPatrol=index;
            if(departCellar || departFinalRoom)
            {
                // Only the departure leg is biased away from concealment.
                // Randomize the unused sectors for the rest of this circuit.
                for(int i=patrolOrder.Length-1;i>patrolCursor;i--)
                    SwapPatrol(i,Random.Range(patrolCursor,i+1));
                departCellar=departFinalRoom=false;
            }
            return true;
        }
        return false;
    }
    void Navigate()
    {
        // Replanning an active OffMeshLink can strand the agent on stairs.
        if(agent.isOnOffMeshLink)return;
        if(finalVisit && finalWitness){NavigateFinalDoor();return;}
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
            if(agent.hasPath && !agent.isPathStale && agent.pathStatus==NavMeshPathStatus.PathComplete &&
               Range(guard.position,waypoint)>.43f && blockedFor<3f)return;
            // A finished, stale or blocked route is discarded before another
            // destination is planned; no residual path back to concealment.
            agent.ResetPath();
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
        if(!NextPatrol())timer=Time.time+1f;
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
        if(CardboardEscapeController.HasInteractPrompt || Time.timeScale<=0 || Event.current.type!=EventType.Repaint)return;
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
        Unlock();EndFinalVisit();StopSearch();State(Step.Free);focus=null;witnessed=false;
        haveRoomFeet=false;entranceSeenAt=-100f;
        if(!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh || !agent.isOnOffMeshLink)
            RemoveFinalDoorLink();
    }
    internal void Dispose()
    {
        vision.Dispose();
        CardboardEscapeController.ConcealBox(false);
        RemoveFinalDoorLink();
        // Wardrobes, their materials and meshes belong to the scene.
        // Do not destroy scene-authored objects or move the player at teardown.
    }
}
