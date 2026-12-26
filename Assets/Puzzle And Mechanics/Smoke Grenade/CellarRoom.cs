using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System.IO;

internal sealed class CellarRoom
{
    readonly Transform root;
    readonly Mesh model;
    readonly Material[] finishes = new Material[10];
    readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
    readonly List<Light> bulbs=new List<Light>();
    NavMeshDataInstance instance;
    NavMeshLinkInstance link;
    NavMeshData nav;
    Vector3 upper,lower;
    internal Vector3 Top => upper;
    internal void Disconnect()
    {
        if(link.valid)link.Remove();
        link=default;
    }
    public bool Connected => link.valid;
    public Transform Root => root;

    static Vector3 Read(BinaryReader br) => new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
    public CellarRoom(Transform hatch)
    {
        root=new GameObject("The Cistern - cellar").transform;
        root.SetParent(hatch,false);
        root.SetPositionAndRotation(hatch.TransformPoint(-2.08557f,-3.75f,-1.2f),Quaternion.identity);
        Color[] colors={
            new Color(.91f,.86f,.79f),new Color(.69f,.67f,.64f),new Color(.89f,.84f,.79f),
            new Color(.56f,.52f,.51f),new Color(.24f,.217f,.20f),new Color(.47f,.28f,.19f),
            new Color(.64f,.13f,.07f),new Color(.14f,.28f,.20f),new Color(1,.52f,.17f),new Color(.35f,.76f,1)};
        var stone=Resources.Load<Texture2D>("CellarMasonry");
        var timber=Resources.Load<Texture2D>("WardrobeWalnut");
        var lit=Resources.Load<Material>("WardrobeWood");
        for(int i=0;i<10;i++)
        {
            var m=new Material(lit);
            m.SetColor("_BaseColor",colors[i]);
            if(i<4)m.SetTexture("_BaseMap",i<2?stone:timber);
            m.SetFloat("_Smoothness",i==1?.52f:i==7?.72f:.23f);
            if(i>=4 && i<=6)m.SetFloat("_Metallic",.55f);
            if(i>=8){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",colors[i]*3f);}
            finishes[i]=m;
        }
        var points=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();
        var indices=new int[10][];
        using(var b=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("CellarPlan").bytes)))
        {
            for(int j=0;j<10;j++)
            {
                indices[j]=new int[b.ReadInt32()];
                for(int i=0;i<indices[j].Length;i++)
                {
                    indices[j][i]=points.Count;
                    points.Add(Read(b));normals.Add(Read(b));uv.Add(new Vector2(b.ReadSingle(),b.ReadSingle()));
                }
            }
            model=new Mesh{name="Cistern joinery",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            model.SetVertices(points);model.SetNormals(normals);model.SetUVs(0,uv);model.subMeshCount=10;
            for(int j=0;j<10;j++)model.SetTriangles(indices[j],j);
            model.RecalculateBounds();model.UploadMeshData(true);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=model;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=finishes;
            int count=b.ReadInt32();
            for(int i=0;i<count;i++)
            {
                Vector3 center=Read(b),size=Read(b);
                Box(center,size);
                // Bake only the lower level. Keep the existing corridor data untouched.
                if(center.y>3f)continue;
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,
                    transform=Matrix4x4.TRS(root.TransformPoint(center),Quaternion.identity,Vector3.one),
                    size=size,area=i==0?0:1});
            }
            int lights=b.ReadInt32();
            for(int i=0;i<lights;i++)
            {
                var light=new GameObject("Caged light").AddComponent<Light>();
                light.transform.SetParent(root,false);
                light.transform.localPosition=Read(b);light.type=LightType.Point;
                light.color=colors[(int)b.ReadSingle()];
                light.intensity=b.ReadSingle();light.range=b.ReadSingle();
                bulbs.Add(light);
            }
        }
        // Fill the two narrow side strips missed by the original pair of colliders.
        foreach(int sign in new[]{-1,1})
            Box(new Vector3(sign*1.043f,3.75f,.885f), new Vector3(.314f,.1f,1.79f));
        var ramp=new GameObject("Stair walk surface").transform;
        ramp.SetParent(root,false);
        ramp.localRotation=Quaternion.Euler(Mathf.Atan2(3.8f,4f)*Mathf.Rad2Deg,0,0);
        ramp.localPosition=new Vector3(0,1.9f,2)-ramp.up*.055f;
        ramp.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.78f,.11f,Mathf.Sqrt(16f+3.8f*3.8f));
        var loop=root.gameObject.AddComponent<AudioSource>();
        loop.spatialBlend=1;loop.minDistance=3;loop.maxDistance=14;
        loop.rolloffMode=AudioRolloffMode.Linear;loop.clip=Resources.Load<AudioClip>("CellarRoom");
        loop.loop=true;loop.volume=.29f;loop.Play();
    }
    void Box(Vector3 at,Vector3 size)
    {
        var c=root.gameObject.AddComponent<BoxCollider>();c.center=at;c.size=size;
    }
    public void Connect(int id)
    {
        if(link.valid)return;
        var cfg=NavMesh.GetSettingsByID(id);
        if(!instance.valid)
        {
            cfg.overrideVoxelSize=true;cfg.voxelSize=.075f;
            nav=NavMeshBuilder.BuildNavMeshData(cfg,sources,
                new Bounds(root.TransformPoint(0,1,9.3f),new Vector3(11,5,12)),Vector3.zero,Quaternion.identity);
            if(!nav)return;
            instance=NavMesh.AddNavMeshData(nav);
        }
        var filter=new NavMeshQueryFilter{agentTypeID=id,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(root.TransformPoint(0,3.8f,-.45f),out var a,1.25f,filter) ||
           !NavMesh.SamplePosition(root.TransformPoint(0,0,4.43f),out var b,.96f,filter))return;
        upper=a.position;lower=b.position;
        link=NavMesh.AddLink(new NavMeshLinkData{startPosition=upper,endPosition=lower,
            width=.51f,costModifier=-1,bidirectional=true,area=0,agentTypeID=id});
    }
    public Vector3 ChaseGoal(Vector3 feet,Vector3 enemy)
    {
        Vector3 p=root.InverseTransformPoint(feet);
        if(Mathf.Abs(p.x)<1.15f && p.z>-.05f && p.z<4.23f && p.y<3.95f)
            return enemy.y>root.position.y+2f ? lower : upper;
        return feet;
    }
    public void Flicker(float t)
    {
        bulbs[1].intensity=3.24f+.27f*Mathf.PerlinNoise(t*4,3);
        float phase=t%11.3f;
        bulbs[3].intensity=phase<.14f || (phase>.28f && phase<.35f) ? .24f : 3.7f;
    }
    public void Dispose()
    {
        if(link.valid)link.Remove();
        if(instance.valid)instance.Remove();
        if(nav)Object.Destroy(nav);
        if(root)Object.Destroy(root.gameObject);
        Object.Destroy(model);
        foreach(var m in finishes)Object.Destroy(m);
    }
}
