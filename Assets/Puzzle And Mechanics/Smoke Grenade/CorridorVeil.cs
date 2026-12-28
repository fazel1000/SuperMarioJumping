using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Camera-facing translucent layers. No grenade contacts, colliders or NavMesh obstacles.
internal sealed class CorridorVeil : MonoBehaviour
{
    const int Groups=16, Layers=5;
    struct Drift
    {
        public Vector3 origin,direction,tile;
        public float age,life,seed,width;
        public bool pale;
    }
    readonly Drift[] wisps=new Drift[Groups];
    readonly ParticleSystem.Particle[] particles=new ParticleSystem.Particle[Groups*Layers];
    readonly List<Vector3> tiles=new List<Vector3>(72);
    readonly List<Vector3> visible=new List<Vector3>(32);
    readonly System.Random dice=new System.Random();
    float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)dice.NextDouble());
    ParticleSystem mist;
    Material material;
    Texture2D cloud;
    Camera eye;
    float nextScan;
    bool warmed;

    void Start()
    {
        var shader=Resources.Load<Shader>("CellarMist");
        if(!shader || !shader.isSupported)
        {
            Debug.LogError("Corridor haze needs the cellar's CellarMist shader.",this);
            enabled=false;return;
        }
        foreach(var obj in gameObject.scene.GetRootGameObjects())
        foreach(var tr in obj.GetComponentsInChildren<Transform>(true))
        {
            if(!tr.name.StartsWith("Floor Corridor",System.StringComparison.Ordinal))continue;
            for(var parent=tr.parent;parent;parent=parent.parent)
            {
                if(parent.name!="Enter Corridor" && parent.name!="Exit Corridor")continue;
                // Floor pivots are on the corner of a 2.4 m square, including rotated tiles.
                Vector3 center=tr.position+tr.rotation*new Vector3(-1.2f,.05f,-1.2f);
                var mesh=tr.GetComponentInChildren<MeshRenderer>(true);
                if(mesh && mesh.bounds.size.x>1.9f && mesh.bounds.size.x<2.9f &&
                   mesh.bounds.size.z>1.9f && mesh.bounds.size.z<2.9f)
                {
                    center=mesh.bounds.center;center.y=mesh.bounds.max.y;
                }
                if(center.y<2)tiles.Add(center);
                break;
            }
        }
        // Always cover the long halls, even after static batching or a prefab rename.
        void Add(float x,float z)
        {
            var p=new Vector3(x,.05f,z);
            foreach(var old in tiles)if((old-p).sqrMagnitude<.4f)return;
            tiles.Add(p);
        }
        for(int k=0;k<8;k++)Add(3.6f,1.2f+2.4f*k);
        for(int k=0;k<12;k++){Add(-6,20.4f+2.4f*k);Add(13.2f,20.4f+2.4f*k);}
        for(int k=0;k<9;k++)
        {
            float x=-6+2.4f*k;
            Add(x,18);Add(x,34.8f);Add(x,49.2f);
        }
        Add(3.6f,-10.8f);Add(3.6f,-8.4f);
        var emitter=new GameObject("Hallway haze - near camera");
        emitter.transform.SetParent(transform,false);
        mist=emitter.AddComponent<ParticleSystem>();
        mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=mist.main;main.playOnAwake=false;main.loop=true;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=particles.Length;main.startSize3D=true;
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        var emission=mist.emission;emission.enabled=false;
        var shape=mist.shape;shape.enabled=false;
        const int n=256;
        cloud=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        cloud.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            float x=(i+.5f)/n,y=(j+.5f)/n;
            float curve=Mathf.PerlinNoise(x*3.2f,4+y*2.1f)-.5f;
            float v=y+curve*.42f;
            float a=.52f*Mathf.PerlinNoise(3*x,5*v)+.31f*Mathf.PerlinNoise(9*x,11*v)
                   +.17f*Mathf.PerlinNoise(22*x,27*v);
            float radius=4*((x-.5f)*(x-.5f)+(y-.5f)*(y-.5f));
            float edge=Mathf.Clamp01(1-radius);
            float alpha=Mathf.SmoothStep(0,1,(a-.19f)*1.96f)*edge*(.45f+.55f*edge);
            pixels[j*n+i]=new Color(a,a,a,alpha);
        }
        cloud.SetPixels32(pixels);cloud.Apply(true,true);
        material=new Material(shader){mainTexture=cloud};
        var renderer=emitter.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;
        renderer.sortMode=ParticleSystemSortMode.Distance;renderer.maxParticleSize=1;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        mist.Play();
        Debug.Log("Corridor haze ready. Floor positions: "+tiles.Count,this);
    }

    void Scan(Vector3 pos)
    {
        visible.Clear();
        foreach(var tile in tiles)
        {
            Vector3 delta=tile-pos;
            if(delta.sqrMagnitude>225 || Mathf.Abs(delta.y)>2.55f)continue;
            Vector3 p=tile+Vector3.up*.83f;
            var screen=eye.WorldToViewportPoint(p);
            if(screen.z<1.15f || screen.x<-.18f || screen.x>1.18f)continue;
            if(!Physics.Linecast(pos,p,Physics.DefaultRaycastLayers&~LayerMask.GetMask("Player"),
                QueryTriggerInteraction.Ignore))visible.Add(p);
        }
    }

    // Prefer uncovered tiles so a long stretch has depth instead of one opaque clump.
    Vector3 ChooseTile(bool pale)
    {
        int start=dice.Next(visible.Count);
        for(int k=0;k<visible.Count;k++)
        {
            Vector3 candidate=visible[(start+k)%visible.Count];
            bool occupied=false;
            foreach(var w in wisps)
                if(w.age<w.life && w.pale==pale && w.tile==candidate)
                {occupied=true;break;}
            if(!occupied)return candidate;
        }
        return visible[start];
    }

    void LateUpdate()
    {
        if(!mist || Time.timeScale<=0)return;
        var main=Camera.main;
        if(eye!=main){eye=main;nextScan=0;}
        if(!eye || CardboardEscapeController.EndingInProgress)
        {mist.Clear();return;}
        Vector3 pos=eye.transform.position;
        if(Time.time>=nextScan){Scan(pos);nextScan=Time.time+.37f;}
        int count=0;
        for(int i=0;i<Groups;i++)
        {
            var d=wisps[i];
            d.age+=Time.deltaTime;
            if(d.age>=d.life || (d.origin-pos).sqrMagnitude>256 ||
               Vector3.Dot(d.origin-pos,eye.transform.forward)<-.9f)
            {
                if(i>=visible.Count*2){wisps[i]=default;continue;}
                bool pale=i%2==0;
                Vector3 tile=ChooseTile(pale);
                float level=pale?Pick(-.5f,-.18f):Pick(-.08f,.45f);
                Vector3 p=tile+new Vector3(Pick(-.32f,.32f),level,Pick(-.32f,.32f));
                d=new Drift{tile=tile,origin=p,life=Pick(6f,10f),age=warmed?0:Pick(1f,3.2f),
                    width=Pick(2.8f,4.1f),seed=Pick(0,15),pale=pale,
                    direction=Quaternion.Euler(0,Pick(0,360),0)*Vector3.forward};
            }
            wisps[i]=d;
            float u=d.age/d.life;
            float fade=Mathf.SmoothStep(0,1,u*4)*Mathf.SmoothStep(0,1,(1-u)*4);
            if(fade<.002f)continue;
            for(int j=0;j<Layers;j++)
            {
                float phase=d.seed+j*1.65f+d.age*(.46f+.055f*j);
                float curl=Mathf.Sin(phase);
                Vector3 offset=d.direction*((u-.5f)*1.25f+.32f*curl);
                offset+=Vector3.Cross(Vector3.up,d.direction)*(.42f*Mathf.Cos(phase));
                offset.y=.16f*Mathf.Cos(phase)+.21f*u+.11f*j;
                Vector3 center=d.origin+offset;
                // Fade by camera depth even when the player walks through a wide billboard.
                float depth=Vector3.Dot(center-pos,eye.transform.forward);
                float visibility=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.9f,3.1f,depth))
                    *Mathf.InverseLerp(16,11,depth);
                if(visibility<.002f)continue;
                float alpha=fade*visibility*(d.pale ? .235f : .315f);
                float height=(j==0 ? .83f : 1.24f)+.52f*u+.16f*curl;
                particles[count++]=new ParticleSystem.Particle{
                    position=center,rotation=14*curl,
                    startSize3D=new Vector3(d.width*(1+.15f*curl),height,1),
                    startColor=d.pale?new Color(.79f,.84f,.91f,alpha):new Color(.024f,.018f,.032f,alpha),
                    startLifetime=2,remainingLifetime=2,randomSeed=(uint)(1+i*Layers+j)};
            }
        }
        if(count>0 && !warmed)
        {
            warmed=true;
            Debug.Log("Corridor haze active. Particles: "+count,this);
        }
        mist.SetParticles(particles,count);
    }
    void OnDisable(){if(mist)mist.Clear();}
    void OnDestroy()
    {
        if(mist)Destroy(mist.gameObject);
        if(cloud)Destroy(cloud);
        if(material)Destroy(material);
    }
}
