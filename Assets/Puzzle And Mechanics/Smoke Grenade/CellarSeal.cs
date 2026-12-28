using System.IO;
using UnityEngine;

// All distances in metres. The root shares Trapdoor1's local frame.
public static class CellarSealArt
{
    public const string RootName="Cellar seal";
    public static readonly string[] Parts={"Notice","Saw","Link","Anchor","Hooks"};
    public static bool BindColor(Material m,Texture2D color)
    {
        bool changed=false;
        foreach(string key in new[]{"_BaseMap","_MainTex"})
        {
            if(!m.HasProperty(key))continue;
            if(m.GetTexture(key)!=color){m.SetTexture(key,color);changed=true;}
            if(m.GetTextureScale(key)!=Vector2.one){m.SetTextureScale(key,Vector2.one);changed=true;}
            if(m.GetTextureOffset(key)!=Vector2.zero){m.SetTextureOffset(key,Vector2.zero);changed=true;}
        }
        if(m.HasProperty("_BaseColor") && m.GetColor("_BaseColor")!=Color.white)
        {m.SetColor("_BaseColor",Color.white);changed=true;}
        return changed;
    }
    // The saved scene and the runtime fallback both need live texture references.
    public static void EnsureColors(Transform root)
    {
        void Check(string part,string texture)
        {
            var renderer=root.Find(part).GetComponent<MeshRenderer>();
            var mat=renderer.sharedMaterial;
            if(!mat || !mat.HasProperty("_BaseMap"))
            {Debug.LogError("Cellar: incompatible material on "+part,renderer);return;}
            var map=mat.GetTexture("_BaseMap") as Texture2D;
            if(!map || map.width!=1024 || (!map.name.StartsWith(texture)))
                map=Resources.Load<Texture2D>("Seal/"+texture);
            if(!map){Debug.LogError("Cellar: missing texture "+texture,renderer);return;}
            BindColor(mat,map);
        }
        Check("Warning","Patina");Check("Hacksaw","SawOak");
        Check("Floor staple","ChainIron");Check("Tool rack","ChainIron");
        for(int i=0;i<8;i++)Check("Link "+i,"ChainIron");
    }
    public static Mesh ReadMesh(string part)
    {
        var raw=Resources.Load<TextAsset>("Seal/"+part);
        if(!raw)throw new FileNotFoundException("Missing cellar mesh: "+part);
        using(var r=new BinaryReader(new MemoryStream(raw.bytes)))
        {
            int n=r.ReadInt32(),m=r.ReadInt32();
            var vertices=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
            for(int i=0;i<n;i++)
            {
                vertices[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                normals[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            }
            var indices=new int[m];
            for(int i=0;i<m;i++)indices[i]=r.ReadUInt16();
            var mesh=new Mesh{name=part,vertices=vertices,normals=normals,uv=uv,triangles=indices};
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }
    }
    public static Transform Install(Transform frame,System.Func<string,Mesh> load)
    {
        var existing=frame.Find(RootName);
        if(existing)
        {
            if(NeedsUpgrade(existing))Upgrade(existing,load);
            return existing;
        }
        var mat=Resources.Load<Material>("Seal/SealMetal");
        if(!mat)throw new FileNotFoundException("Missing SealMetal");
        var meshes=System.Array.ConvertAll(Parts,p=>load(p));
        var root=new GameObject(RootName).transform;
        root.SetParent(frame,false);
        Transform Part(int id,string label)
        {
            var t=new GameObject(label).transform;t.SetParent(root,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[id];
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return t;
        }
        var notice=Part(0,"Warning");
        notice.SetPositionAndRotation(new Vector3(3.60f,1.53f,21.47f),Quaternion.Euler(0,0,-2.2f));
        var hooks=Part(4,"Tool rack");
        hooks.SetPositionAndRotation(new Vector3(8.10f,1.37f,7.09f),Quaternion.identity);
        var saw=Part(1,"Hacksaw");
        saw.SetPositionAndRotation(hooks.position+new Vector3(0,-.063f,-.046f),Quaternion.identity);
        var pick=saw.gameObject.AddComponent<BoxCollider>();
        pick.size=new Vector3(.59f,.235f,.075f);pick.isTrigger=true;
        var anchor=Part(3,"Floor staple");
        anchor.localPosition=new Vector3(-2.284f,.05f,-1.20f);
        var links=new Transform[8];
        for(int i=0;i<links.Length;i++)links[i]=Part(2,"Link "+i);
        links[0].localScale=new Vector3(1.44f,2.32f,1f);
        Fit(links,new Vector3(-2.027f,.202f,-1.2f),anchor.localPosition+Vector3.up*.046f);
        Upgrade(root,load);
        return root;
    }
    public static bool NeedsUpgrade(Transform root)
    {
        var saw=root.Find("Hacksaw");
        if(!saw)return false;
        var mesh=saw.GetComponent<MeshFilter>().sharedMesh;
        return !mesh || mesh.name!="SawV2";
    }
    static void Upgrade(Transform root,System.Func<string,Mesh> load)
    {
        var iron=Resources.Load<Material>("Seal/ChainIron");
        var tool=Resources.Load<Material>("Seal/SawOak");
        var link=load("LinkV2");
        void Apply(Transform t,Mesh mesh,Material material)
        {
            t.GetComponent<MeshFilter>().sharedMesh=mesh;
            t.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        for(int i=0;i<8;i++)Apply(root.Find("Link "+i),link,iron);
        Apply(root.Find("Floor staple"),load("AnchorV2"),iron);
        var rack=root.Find("Tool rack");
        Apply(rack,load("HooksV2"),iron);
        rack.localScale=new Vector3(1.68f,1.35f,1.55f);
        var saw=root.Find("Hacksaw");
        Apply(saw,load("SawV2"),tool);
        saw.localScale=Vector3.one*2;
        // Collider scales with the mesh. Shift the frame down onto the hooks once.
        saw.position+=rack.TransformVector(new Vector3(0,-.057f,-.018f));
    }
    public static void Fit(Transform[] links,Vector3 start,Vector3 end)
    {
        float slack=Mathf.Sqrt(Mathf.Max(0,.318f*.318f-(end-start).sqrMagnitude))*.42f;
        for(int i=0;i<links.Length;i++)
        {
            float t=i/(links.Length-1f);
            var tangent=end-start+Vector3.forward*(Mathf.PI*slack*Mathf.Cos(t*Mathf.PI));
            links[i].localPosition=Vector3.Lerp(start,end,t)+Vector3.forward*(slack*Mathf.Sin(t*Mathf.PI));
            Vector3 normal=Vector3.Cross(tangent,Vector3.up);
            var basis=Quaternion.LookRotation(normal,Vector3.Cross(normal,tangent));
            links[i].localRotation=basis*Quaternion.Euler(i%2==0?0:90,0,0);
        }
    }
}

internal sealed class CellarSeal
{
    readonly Transform root,lid,saw,anchor;
    readonly Transform[] links=new Transform[8];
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
    public Vector3 CutPoint=>root.TransformPoint(Vector3.Lerp(StartPoint,EndPoint,.43f));
    public Vector3 Grip(bool right)=>saw.TransformPoint(right ?
        new Vector3(.263f,-.005f,-.01f):new Vector3(-.11f,0,.098f));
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
        if(!cut && root && anchor)CellarSealArt.Fit(links,StartPoint,EndPoint);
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
        CellarSealArt.Fit(links,StartPoint,EndPoint);
        for(int i=1;i<links.Length-1;i++)
        {
            float wave=Mathf.Sin(t*57f-i*.87f)*amplitude*Mathf.Exp(-11f*t);
            links[i].localRotation*=Quaternion.Euler(10*wave,0,0);
        }
    }
    public CellarSeal(Transform panel)
    {
        lid=panel;
        root=CellarSealArt.Install(panel.parent,CellarSealArt.ReadMesh);
        CellarSealArt.EnsureColors(root);
        saw=root.Find("Hacksaw");anchor=root.Find("Floor staple");
        pickup=saw.GetComponent<BoxCollider>();
        for(int i=0;i<links.Length;i++)links[i]=root.Find("Link "+i);
        handle=panel.InverseTransformPoint(root.TransformPoint(-2.027f,.202f,-1.20f));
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
    Vector3 EndPoint=>anchor.localPosition+Vector3.up*.046f;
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
        if(pull>0){pull=0;lid.localRotation=Quaternion.identity;CellarSealArt.Fit(links,StartPoint,EndPoint);}
    }
    // Returns true while this interaction owns the hatch, including the frame of the cut.
    public bool Block(Camera cam,Transform player,bool ready,ref bool focus,ref string hint)
    {
        // Block runs only until the first real opening. Never take input or advance possession.
        bool usingHatch=focus && Input.GetKey(KeyCode.E);
        Haunt(player,ready && !usingHatch && pull<=0 && progress<=0 &&
            (!cut || fall>=.42f) && !CardboardEscapeController.EndingInProgress);
        if(cut)
        {
            if(fall>=.42f)return false;
            fall+=Time.deltaTime;
            for(int i=0;i<links.Length;i++)
            {
                float t=Mathf.Clamp01((fall-.014f*i)/.30f);
                var rest=EndPoint+new Vector3(.032f*Mathf.Sin(i*1.2f),i==0 ? -.006f : -.024f,(7-i)*.041f);
                links[i].localPosition=Vector3.Lerp(links[i].localPosition,rest,t*t);
                links[i].localRotation=Quaternion.Slerp(links[i].localRotation,Quaternion.Euler(i%2*90,90,0),t);
            }
            focus=false;return true;
        }
        if(pull>0)
        {
            pull=Mathf.Max(0,pull-Time.deltaTime);
            float t=.74f-pull;
            float lift=Mathf.SmoothStep(0,1,t/.21f)*(1-Mathf.SmoothStep(0,1,(t-.34f)/.4f));
            lid.localRotation=Quaternion.Euler(0,0,-1.65f*lift);
            CellarSealArt.Fit(links,StartPoint,EndPoint);
            focus=false;return true;
        }
        if(!ready || !cam || CardboardEscapeController.InteractConsumed || CardboardEscapeController.EndingInProgress)
        {CancelCut();focus=false;return true;}
        bool pressed=Input.GetKeyDown(KeyCode.E);
        if(!owned && LookingAtSaw(cam,player))
        {
            focus=true;hint="E   TAKE HACKSAW";
            if(pressed)
            {
                owned=true;pickup.enabled=false;saw.gameObject.SetActive(false);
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
            hint=Time.time<noticeUntil?"CHAINED  /  FIND A HACKSAW IN THE EQUIPMENT ROOM":"E   LIFT HATCH";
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
        saw.localRotation=Quaternion.Euler(0,90,0);
        saw.localPosition=Vector3.Lerp(StartPoint,EndPoint,.43f)+
            new Vector3(.018f,.159f+bladeLift-.022f*elapsed/Duration,.063f+.148f*Mathf.Sin(phase));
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
