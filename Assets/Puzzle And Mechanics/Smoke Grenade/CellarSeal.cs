using UnityEngine;

internal sealed class CellarSeal
{
    readonly Transform root,lid,saw,anchor;
    readonly Transform chain;
    // Nine interlocked rings in a single mesh. Only update it during seal motion.
    const int Rings=9;
    const float Pitch=.035f;
    readonly Vector3[] centers=new Vector3[Rings];
    readonly Vector3[] segments=new Vector3[Rings-1];
    readonly Mesh chainMesh;
    readonly Vector3[] original, originalNormals, points, normals;
    Vector3 CutLocal => Vector3.Lerp(centers[3],centers[4],.44f);
    public void Dispose()
    {
        if(chainMesh)Object.Destroy(chainMesh);
    }
    void FitChain(float twist=0,float drop=0)
    {
        var start=StartPoint;
        var end=EndPoint;
        float sag=Mathf.Lerp(.043f,.009f,Mathf.InverseLerp(.268f,.311f,(end-start).magnitude));
        for(int i=0;i<Rings;i++)
        {
            float u=i/8f;
            float bow=4*u*(1-u);
            centers[i]=Vector3.Lerp(start,end,u)+bow*new Vector3(0,-sag,.024f+.007f*Mathf.Sin(5*u));
        }
        // Rotate each segment around its neighbour. The anchored end stays fixed,
        // and the other rings settle successively in a curve on the floor.
        for(int i=7;i>=0 && drop>0;i--)
        {
            float j=7-i;
            float t=Mathf.Clamp01((drop-.014f*j)/.39f);
            float turn=-.83f+.233f*j;
            float dy=i==7 ? -.026f : i==6 ? -.020f : i==5 ? -.002f : 0;
            float dxz=Mathf.Sqrt(.039f*.039f-dy*dy);
            var rest=new Vector3(Mathf.Sin(turn)*dxz,dy,Mathf.Cos(turn)*dxz);
            var from=centers[i]-centers[i+1];
            segments[i]=Vector3.Slerp(from,rest,t*t);
        }
        if(drop>0)for(int i=7;i>=0;i--)centers[i]=centers[i+1]+segments[i];
        int stride=points.Length/Rings;
        for(int i=0;i<Rings;i++)
        {
            var axis=(centers[Mathf.Min(8,i+1)]-centers[Mathf.Max(0,i-1)]).normalized;
            var rotation=Quaternion.LookRotation(Vector3.Cross(axis,Vector3.up),Vector3.Cross(Vector3.Cross(axis,Vector3.up),axis))
                *Quaternion.AngleAxis(twist*Mathf.Sin(i*.81f),Vector3.right);
            for(int k=i*stride;k<(i+1)*stride;k++)
            {
                points[k]=centers[i]+rotation*((original[k]-Vector3.right*(i*Pitch))*1.15f);
                normals[k]=rotation*originalNormals[k];
            }
        }
        chainMesh.vertices=points;
        chainMesh.normals=normals;
        chainMesh.RecalculateBounds();
    }
    readonly BoxCollider pickup;
    readonly AudioSource metal;
    readonly AudioClip clank,snap,file,take;
    readonly Vector3 handle;
    readonly RaycastHit[] hits=new RaycastHit[24];
    bool owned,cut;
    float pull,progress,noticeUntil,fall;
    const float Duration=2.4f;
    const float Settle=.54f;
    public bool Severed=>cut;
    public bool Cutting=>progress>0;
    public float Stroke=>Mathf.Max(0,progress-Settle)*2*Mathf.PI/.48f;
    public Vector3 CutPoint=>root.TransformPoint(CutLocal);
    public Vector3 Grip(bool right)=>saw.TransformPoint(right ?
        new Vector3(-.335f,.04f,-.018f):new Vector3(-.107f,.04f,-.114f));
    // Separate channels keep the pitch and stop commands off the player's saw and latch.
    readonly AudioSource[] knocks=new AudioSource[2];
    readonly AudioClip[] wood=new AudioClip[3];
    readonly AudioSource linksSound;
    readonly AudioClip clink;
    readonly Vector3 centre;
    readonly AudioSource voice;
    readonly AudioClip[] pleas=new AudioClip[2];
    float speakAt=-1,voiceCooldown;
    int nextPlea;
    float nextHit,hitTime,amplitude;
    int remaining,channel,lastClip=-1;
    bool nearby;
    static AudioSource LocalSound(Transform owner)
    {
        var s=owner.gameObject.AddComponent<AudioSource>();
        s.playOnAwake=false;s.spatialBlend=1;s.dopplerLevel=0;
        s.minDistance=1.8f;s.maxDistance=7.5f;s.rolloffMode=AudioRolloffMode.Linear;
        return s;
    }
    void Quiet()
    {
        if(nearby)
        {
            foreach(var s in knocks)if(s)s.Stop();
            if(linksSound)linksSound.Stop();
        }
        speakAt=-1;
        if(voice && voice.isPlaying)voice.Stop();
        nearby=false;remaining=0;
        if(amplitude<=0)return;
        amplitude=0;
        if(!lid)return;
        lid.localRotation=Quaternion.identity;
        if(!cut && root && anchor)FitChain();
    }
    void Strike(float now)
    {
        if(remaining==0)
        {
            float choice=Random.value;
            remaining=choice<.24f?1:choice<.64f?2:choice<.92f?3:4;
        }
        remaining--;
        int index=lastClip<0?Random.Range(0,3):(lastClip+Random.Range(1,3))%3;
        lastClip=index;
        float power=Random.Range(.56f,.91f);
        if(remaining==0 && Random.value<.55f)power=1;
        var speaker=knocks[channel];channel=1-channel;
        speaker.pitch=Random.Range(.88f,1.06f);
        if(wood[index])speaker.PlayOneShot(wood[index],power);
        if(!cut && clink)
        {
            linksSound.pitch=Random.Range(.89f,1.12f);
            linksSound.PlayOneShot(clink,power*.36f);
        }
        hitTime=now;amplitude=power*.87f;
        nextHit=now+(remaining>0?Random.Range(.28f,.63f):Random.Range(4.8f,11f));
    }
    void Haunt(Transform player,bool allowed)
    {
        Vector3 delta=player.position-centre;
        float range=nearby?4.8f:4.1f;
        if(!allowed || Mathf.Abs(delta.y)>2.35f || delta.x*delta.x+delta.z*delta.z>range*range)
        {
            Quiet();return;
        }
        float now=Time.time;
        if(!nearby){nearby=true;nextHit=now+Random.Range(.55f,1.95f);}
        if(speakAt>=0 && now>=speakAt)
        {
            speakAt=-1;
            var clip=pleas[nextPlea];
            nextPlea=1-nextPlea;
            if(clip)
            {
                voice.clip=clip;voice.Play();
                voiceCooldown=now+Random.Range(25f,38f);
                nextHit=now+clip.length+Random.Range(2.4f,5.8f);
            }
        }
        if(now>=nextHit && !voice.isPlaying)
        {
            Strike(now);
            if(remaining==0 && now>=voiceCooldown && Random.value<.42f)
                speakAt=now+Random.Range(.65f,1.42f);
        }
        if(amplitude<=0)return;
        float t=now-hitTime;
        // A short impulse against the hinge, then two diminishing rebounds.
        float bounce=Mathf.Abs(Mathf.Sin(23f*t))*Mathf.Exp(-10f*t);
        if(t>=.39f)amplitude=0;
        lid.localRotation=Quaternion.Euler(0,0,-amplitude*bounce);
        if(cut)return;
        FitChain(7f*Mathf.Sin(t*57f)*amplitude*Mathf.Exp(-11f*t));
    }
    public CellarSeal(Transform panel,Transform equipmentSaw)
    {
        lid=panel;
        root=panel.parent.Find("Cellar seal");
        anchor=root.Find("Floor staple");
        chain=root.Find("Chain");
        chainMesh=chain.GetComponent<MeshFilter>().mesh;
        chainMesh.MarkDynamic();
        original=chainMesh.vertices;
        originalNormals=chainMesh.normals;
        points=new Vector3[original.Length];
        normals=new Vector3[original.Length];
        chain.localPosition=Vector3.zero;
        chain.localRotation=Quaternion.identity;
        chain.localScale=Vector3.one;
        saw=equipmentSaw;
        pickup=saw.GetComponent<BoxCollider>();
        var bounds=saw.GetComponent<MeshFilter>().sharedMesh.bounds;
        pickup.center=bounds.center;
        pickup.size=bounds.size+new Vector3(.02f,.055f,.02f);
        handle=panel.InverseTransformPoint(root.TransformPoint(-2.027f,.202f,-1.20f));
        FitChain();
        centre=panel.TransformPoint(panel.GetComponent<BoxCollider>().center);
        var below=new GameObject("Knocking beneath the hatch").transform;
        below.SetParent(root,false);
        below.position=centre-Vector3.up*.38f;
        for(int i=0;i<knocks.Length;i++)knocks[i]=LocalSound(below);
        for(int i=0;i<wood.Length;i++)wood[i]=Resources.Load<AudioClip>("Seal/Knock"+i);
        voice=LocalSound(below);
        voice.minDistance=2.1f;voice.volume=.79f;
        for(int i=0;i<pleas.Length;i++)pleas[i]=Resources.Load<AudioClip>("Seal/Plea"+i);
        nextPlea=Random.Range(0,2);
        linksSound=LocalSound(anchor);
        clink=Resources.Load<AudioClip>("Seal/LinkClink");
        metal=anchor.gameObject.AddComponent<AudioSource>();
        metal.playOnAwake=false;metal.spatialBlend=1;metal.minDistance=2;metal.maxDistance=12;
        clank=Resources.Load<AudioClip>("Seal/Rattle");snap=Resources.Load<AudioClip>("Seal/Snap");
        file=Resources.Load<AudioClip>("Seal/File");take=Resources.Load<AudioClip>("Seal/Take");
    }
    Vector3 StartPoint=>root.InverseTransformPoint(lid.TransformPoint(handle));
    Vector3 EndPoint=>anchor.localPosition+Vector3.up*.073f;
    bool LookingAtSaw(Camera cam,Transform player)
    {
        var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(!pickup.Raycast(ray,out var h,2.65f))return false;
        int n=Physics.RaycastNonAlloc(ray,hits,h.distance,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!hits[i].collider.transform.IsChildOf(player))return false;
        return true;
    }
    void CancelCut()
    {
        if(progress<=0)return;
        progress=0;saw.gameObject.SetActive(false);
        metal.Stop();metal.loop=false;
    }
    public void Stop()
    {
        Quiet();
        CancelCut();
        if(pull>0){pull=0;lid.localRotation=Quaternion.identity;FitChain();}
    }
    // Returns true while this interaction owns the hatch, including the frame of the cut.
    public bool Block(Camera cam,Transform player,bool ready,ref bool focus,ref string hint)
    {
        // Block runs only until the first real opening. Never take input or advance possession.
        bool usingHatch=focus && Input.GetKey(KeyCode.E);
        Haunt(player,ready && !usingHatch && pull<=0 && progress<=0 &&
            (!cut || fall>=.51f) && !CardboardEscapeController.EndingInProgress);
        if(cut)
        {
            if(fall>=.51f)return false;
            fall+=Time.deltaTime;
            FitChain(0,fall);
            focus=false;return true;
        }
        if(pull>0)
        {
            pull=Mathf.Max(0,pull-Time.deltaTime);
            float t=.74f-pull;
            float lift=Mathf.SmoothStep(0,1,t/.21f)*(1-Mathf.SmoothStep(0,1,(t-.34f)/.4f));
            lid.localRotation=Quaternion.Euler(0,0,-1.65f*lift);
            FitChain();
            focus=false;return true;
        }
        if(!ready || !cam || CardboardEscapeController.InteractConsumed || CardboardEscapeController.EndingInProgress)
        {CancelCut();focus=false;return true;}
        bool pressed=Input.GetKeyDown(KeyCode.E);
        if(!owned && LookingAtSaw(cam,player))
        {
            focus=true;hint="E   TAKE SAW";
            if(pressed)
            {
                owned=true;pickup.enabled=false;saw.gameObject.SetActive(false);
                saw.SetParent(root,false);
                saw.localScale=Vector3.one*.73f;
                if(player.TryGetComponent<SmokeGrenadeInventory>(out var inventory))
                    inventory.SetHacksaw(true);
                if(take)AudioSource.PlayClipAtPoint(take,cam.transform.position,.7f);
                focus=false;
            }
            return true;
        }
        if(!focus){CancelCut();return true;}
        if(!owned)
        {
            hint=Time.time<noticeUntil?"CHAINED  /  FIND A SAW IN THE EQUIPMENT ROOM":"E   LIFT HATCH";
            if(pressed)
            {
                pull=.74f;noticeUntil=Time.time+4.7f;
                if(clank)metal.PlayOneShot(clank,.82f);
            }
            return true;
        }
        hint="HOLD E   CUT CHAIN";
        if(!Input.GetKey(KeyCode.E)){CancelCut();return true;}
        if(progress<=0)
        {
            if(!pressed)return true;
            metal.clip=file;metal.loop=true;
            saw.gameObject.SetActive(true);
        }
        progress+=Time.deltaTime;
        float elapsed=Mathf.Max(0,progress-Settle);
        if(elapsed>0 && file && !metal.isPlaying)metal.Play();
        float phase=Stroke;
        float bladeLift=.16f*(1-Mathf.SmoothStep(0,1,progress/Settle));
        // Saw.fbx lies flat on the table. Align the sloping tooth line with the stroke.
        saw.localRotation=Quaternion.Euler(0,-90,0)*Quaternion.Euler(90,0,0)
            * Quaternion.Euler(0,-11.9f,0);
        Vector3 teeth=new Vector3(.40f,.041f,.029f);
        Vector3 contact=CutLocal
            +new Vector3(0,.018f+bladeLift-.022f*elapsed/Duration,.148f*Mathf.Sin(phase));
        saw.localPosition=contact-saw.localRotation*Vector3.Scale(teeth,saw.localScale);
        hint="CUTTING CHAIN   "+Mathf.Min(100,Mathf.FloorToInt(100*elapsed/Duration))+"%";
        if(elapsed>=Duration)
        {
            CancelCut();cut=true;focus=false;
            if(player.TryGetComponent<SmokeGrenadeInventory>(out var inventory))
                inventory.SetHacksaw(false);
            if(snap)metal.PlayOneShot(snap,.95f);
        }
        return true;
    }
}
