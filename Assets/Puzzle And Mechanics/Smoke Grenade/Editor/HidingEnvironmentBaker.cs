using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// One-time Edit Mode migration. The first opening of the target scene creates
// real scene objects + ordinary persistent mesh/material assets, then saves the
// scene. Future openings and Play re-use them and never overwrite artist edits.
[InitializeOnLoad]
public static class HidingEnvironmentBaker
{
    public const string ScenePath = "Assets/Scene/Shrek Play Room.unity";
    const string AssetFolder = "Assets/Scene/Shrek Play Room/HiddenEnvironmentAssets";
    const string ResourceFolder = "Assets/Puzzle And Mechanics/Smoke Grenade/Resources";
    static bool busy;
    static readonly Color[] CellarColors = {
        new Color(.76f,.71f,.62f),new Color(.69f,.67f,.64f),new Color(.89f,.84f,.79f),
        new Color(.56f,.52f,.51f),new Color(.24f,.217f,.20f),new Color(.47f,.28f,.19f),
        new Color(.64f,.13f,.07f),new Color(.14f,.28f,.20f),new Color(1,.52f,.17f),new Color(.35f,.76f,1)};
    static readonly string[] CellarMaterials = {
        "Weathered wood walls","Stone floor","Timber furnishings","Dark beams and trim",
        "Aged iron","Rusty pipes","Rust red metal","Green glass","Amber glass","Blue glass"};
    static readonly int[] WallBoxIndices = {1,3,4,5,10,11,12,18,23,24,25,26};
    static readonly string[] WallNames = {
        "Rear wall","Left wall","Left entrance wall","Left stair wall",
        "Right wall","Right entrance wall","Right stair wall","Stair end wall",
        "Left partition","Left partition post","Right partition","Right partition post"};

    static HidingEnvironmentBaker()
    {
        EditorApplication.delayCall += PrepareLoaded;
        EditorSceneManager.sceneOpened += (scene,mode) => {
            if(scene.path==ScenePath) EditorApplication.delayCall += PrepareLoaded;
        };
        EditorApplication.playModeStateChanged += state => {
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += PrepareLoaded;
                return;
            }
            if(state!=PlayModeStateChange.ExitingEditMode)return;
            var scene=SceneManager.GetSceneByPath(ScenePath);
            if(scene.IsValid() && scene.isLoaded && !Ready(scene))
            {
                // Do not import or save assets while Unity is switching modes.
                // Complete the one-time preparation back in stable Edit Mode.
                EditorApplication.isPlaying=false;
                EditorApplication.delayCall += PrepareLoaded;
                Debug.Log("Preparing Shrek's hiding environment in Edit Mode. Press Play again after preparation completes.");
            }
        };
    }

    [MenuItem("Tools/Shrek/Prepare hiding environment")]
    static void PrepareOpenScene()
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);
        if(!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Open Shrek Play Room first.");
            return;
        }
        Prepare(scene);
    }

    static void PrepareLoaded()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || busy)return;
        var scene=SceneManager.GetSceneByPath(ScenePath);
        if(scene.IsValid() && scene.isLoaded)Prepare(scene);
    }

    static T[] FindAll<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();

    static bool ValidCellar(CellarSceneLayout x) =>
        x && x.walkableFloor && x.navigationBoxes!=null && x.navigationBoxes.Length>0 &&
        x.bulbs!=null && x.bulbs.Length>=4 && x.ambience;
    static bool ValidWardrobe(WardrobeSceneLayout x) => x && x.left && x.right && x.front && x.source;
    public static bool Ready(Scene scene) =>
        FindAll<CellarSceneLayout>(scene).Any(ValidCellar) &&
        FindAll<WardrobeSceneLayout>(scene).Any(ValidWardrobe);

    public static bool Prepare(Scene scene)
    {
        if(busy || !scene.IsValid() || !scene.isLoaded || scene.path!=ScenePath)return false;
        if(Ready(scene))
        {
            CellarLightingOptimization.TryUpgrade(scene);
            return true;
        }
        bool wasDirty=scene.isDirty;
        var created=new List<GameObject>();
        busy=true;
        try
        {
            var cellar=FindAll<CellarSceneLayout>(scene);
            var wards=FindAll<WardrobeSceneLayout>(scene);
            if(cellar.Length>0 && !cellar.Any(ValidCellar) || wards.Length>0 && !wards.Any(ValidWardrobe))
                throw new InvalidOperationException("An existing edited hiding layout has missing references. Repair the layout rather than replacing it.");
            if(!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/Scene/Shrek Play Room","HiddenEnvironmentAssets");
            if(!cellar.Any(ValidCellar))
            {
                var hatch=FindAll<Transform>(scene).FirstOrDefault(t=>t.name=="Trapdoor1" && t.Find("Trapdoor"));
                if(!hatch)throw new InvalidOperationException("Cannot find Trapdoor1/Trapdoor.");
                var root=New("The Cistern - cellar",hatch,scene);
                created.Add(root.gameObject);
                root.SetPositionAndRotation(hatch.TransformPoint(-2.08557f,-3.75f,-1.2f),Quaternion.identity);
                BuildCellar(root);
            }
            if(!wards.Any(ValidWardrobe))
            {
                var root=New("Hall wardrobes",null,scene);
                created.Add(root.gameObject);
                BuildWardrobes(root,scene);
            }
            if(!Ready(scene))throw new InvalidOperationException("The hiding environment could not be validated.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            // Do not save unrelated unsaved changes the user was making in the scene.
            if(!wasDirty)
            {
                if(!EditorSceneManager.SaveScene(scene))
                    Debug.LogWarning("Hiding environment was created; save Shrek Play Room to persist it.");
            }
            else Debug.Log("Hiding environment is now editable in the Hierarchy. Save the scene together with your existing unsaved changes.");
            Debug.Log("Shrek Play Room: cellar and wardrobes are now persistent, editable scene objects.");
            CellarLightingOptimization.TryUpgrade(scene);
            return true;
        }
        catch(Exception e)
        {
            foreach(var root in created)if(root)Object.DestroyImmediate(root);
            Debug.LogError("Could not prepare Shrek hiding environment: "+e);
            return false;
        }
        finally { busy=false; }
    }

    static Transform New(string name,Transform parent,Scene scene)
    {
        var o=new GameObject(name);
        if(parent)o.transform.SetParent(parent,false);
        else if(o.scene!=scene)SceneManager.MoveGameObjectToScene(o,scene);
        return o.transform;
    }

    // This baker runs in the Editor, where the asset database is authoritative.
    // Resources.Load can return null during editor import even for a real file.
    static T FindEditorResource<T>(string name, string extension) where T:Object
    {
        string path=ResourceFolder+"/"+name+extension;
        var asset=AssetDatabase.LoadAssetAtPath<T>(path);
        if(asset)return asset;
        foreach(var sub in AssetDatabase.LoadAllAssetsAtPath(path))
            if(sub is T typed && typed)return typed;
        return Resources.Load<T>(name);
    }

    static T Resource<T>(string name) where T:Object
    {
        string extension=typeof(T)==typeof(Material)?".mat":
            typeof(T)==typeof(TextAsset)?".bytes":
            typeof(T)==typeof(AudioClip)?".wav":"";
        var value=FindEditorResource<T>(name,extension);
        if(!value)throw new InvalidOperationException("Missing resource: "+ResourceFolder+"/"+name+extension);
        return value;
    }

    // Re-use imported textures when possible. In older checkouts a JPG may not
    // have an importable Texture2D yet, or may be absent altogether. Decode the
    // actual JPG bytes and save a persistent texture asset in that case.
    static Texture2D ColorTexture(string name)
    {
        string original=ResourceFolder+"/"+name+".jpg";
        var imported=FindEditorResource<Texture2D>(name,".jpg");
        if(imported)return imported;

        string assetName=name+" recovered color";
        var cached=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder+"/"+assetName+".asset");
        if(cached)return cached;
        // The fallback is deliberately outside Resources; only the recovered
        // texture actually referenced by a scene material enters the build.
        string backup="Assets/Puzzle And Mechanics/Smoke Grenade/Editor/TextureFallback/"+name+".bytes";
        foreach(string path in new[]{original,backup})
        {
            if(!File.Exists(path))continue;
            Texture2D texture=null;
            try
            {
                texture=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
                if(ImageConversion.LoadImage(texture,File.ReadAllBytes(path),false))
                {
                    texture.wrapMode=TextureWrapMode.Repeat;
                    texture.filterMode=FilterMode.Trilinear;
                    texture.anisoLevel=4;
                    texture.Apply(true,false);
                    Debug.Log("Shrek: recovered "+name+" directly from image data.");
                    return SaveAsset(texture,assetName,".asset");
                }
            }
            catch(Exception e)
            {
                Debug.LogWarning("Shrek: color texture "+name+" could not be decoded: "+e.Message);
            }
            if(texture)Object.DestroyImmediate(texture);
        }
        Debug.LogWarning("Shrek: missing or unreadable color texture "+original+
            ". The environment will use its material color instead.");
        return null;
    }

    static T SaveAsset<T>(T candidate,string name,string extension) where T:Object
    {
        string path=AssetFolder+"/"+name+extension;
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old)
        {
            // Never replace a mesh/material that the artist might already have edited.
            Object.DestroyImmediate(candidate);
            return old;
        }
        candidate.name=name;
        AssetDatabase.CreateAsset(candidate,path);
        return candidate;
    }

    static Texture2D WallNormal()
    {
        // Decode the original NormalGL JPG directly into a persisted linear
        // RGBA texture. The URP normal decoder accepts RG with alpha=1,
        // as well as the original RGB normal on non-DXT5 platforms.
        // Avoid TextureImporter.SaveAndReimport entirely: it can return a null
        // texture while the editor is importing or switching Play Mode.
        const string name="Cellar wood linear normal";
        var cached=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder+"/"+name+".asset");
        if(cached)return cached;
        string path=ResourceFolder+"/CellarWoodSiding_Normal.jpg";
        Texture2D texture=null;
        try
        {
            if(File.Exists(path))
            {
                texture=new Texture2D(2,2,TextureFormat.RGBA32,true,true);
                if(ImageConversion.LoadImage(texture,File.ReadAllBytes(path),false))
                {
                    texture.wrapMode=TextureWrapMode.Repeat;
                    texture.filterMode=FilterMode.Trilinear;
                    texture.anisoLevel=4;
                    texture.Apply(true,false);
                    return SaveAsset(texture,name,".asset");
                }
            }
        }
        catch(Exception e)
        {
            Debug.LogWarning("Shrek: wall normal data could not be decoded: "+e.Message);
        }
        if(texture)Object.DestroyImmediate(texture);
        // The normal map is cosmetic; never abort scene construction for it.
        Debug.LogWarning("Shrek: wall normal map unavailable. Wood color and geometry are still prepared.");
        return null;
    }

    static byte[] PlanBytes(string name)
    {
        // Binary geometry is required, but importing it as a TextAsset is not.
        string path=ResourceFolder+"/"+name+".bytes";
        if(File.Exists(path))
        {
            var bytes=File.ReadAllBytes(path);
            if(bytes.Length>0)return bytes;
        }
        return Resource<TextAsset>(name).bytes;
    }

    static AudioClip OptionalAmbience()
    {
        var clip=FindEditorResource<AudioClip>("CellarRoom",".wav");
        if(!clip)Debug.LogWarning("Shrek: cellar ambience is not imported yet; it will be retried during gameplay.");
        return clip;
    }

    static Material[] CellarFinishes()
    {
        var source=Resource<Material>("WardrobeWood");
        var stone=ColorTexture("CellarMasonry");
        var timber=ColorTexture("WardrobeWalnut");
        var wood=ColorTexture("CellarWoodSiding_Color");
        var normal=WallNormal();
        var finishes=new Material[10];
        for(int i=0;i<10;i++)
        {
            var m=new Material(source);
            m.SetColor("_BaseColor",CellarColors[i]);
            if(i<4)
            {
                var color=i==0?(wood?wood:timber):i==1?stone:timber;
                m.SetTexture("_BaseMap",color);
            }
            m.SetFloat("_Smoothness",i==1?.52f:i==7?.72f:.23f);
            if(i==0)
            {
                m.SetFloat("_Smoothness",.12f);
                if(normal)
                {
                    m.SetTexture("_BumpMap",normal);
                    m.SetFloat("_BumpScale",.9f);
                    m.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    m.SetTexture("_BumpMap",null);
                    m.DisableKeyword("_NORMALMAP");
                }
            }
            if(i>=4 && i<=6)m.SetFloat("_Metallic",.55f);
            if(i>=8){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",CellarColors[i]*3f);}
            finishes[i]=SaveAsset(m,"Cellar Material "+i+" "+CellarMaterials[i],".mat");
        }
        return finishes;
    }

    readonly struct Vertex
    {
        internal readonly Vector3 p,n;
        internal readonly Vector2 uv;
        internal Vertex(Vector3 p,Vector3 n,Vector2 uv){this.p=p;this.n=n;this.uv=uv;}
        internal Vertex(BinaryReader b){p=Read3(b);n=Read3(b);uv=new Vector2(b.ReadSingle(),b.ReadSingle());}
        internal Vertex Translate(Vector3 offset)=>new Vertex(p-offset,n,uv);
    }
    readonly struct CollisionBox
    {
        internal readonly Vector3 center,size;
        internal CollisionBox(BinaryReader b){center=Read3(b);size=Read3(b);}
    }
    static Vector3 Read3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Vertex[] ReadVertices(BinaryReader b)
    {
        int count=b.ReadInt32();
        if(count<0 || count%3!=0 || count>1000000)
            throw new InvalidDataException("Invalid generated mesh triangle data.");
        var vertices=new Vertex[count];
        for(int i=0;i<count;i++)vertices[i]=new Vertex(b);
        return vertices;
    }

    static Mesh MeshAsset(string name,IReadOnlyList<Vertex[]> parts,Vector3 origin)
    {
        var points=new List<Vector3>();
        var normals=new List<Vector3>();
        var uvs=new List<Vector2>();
        var indices=new List<int[]>();
        foreach(var part in parts)
        {
            var ids=new int[part.Length];
            for(int j=0;j<part.Length;j++)
            {
                ids[j]=points.Count;
                points.Add(part[j].p-origin);normals.Add(part[j].n);uvs.Add(part[j].uv);
            }
            indices.Add(ids);
        }
        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);
        mesh.subMeshCount=parts.Count;
        for(int i=0;i<parts.Count;i++)mesh.SetTriangles(indices[i],i);
        mesh.RecalculateBounds();mesh.RecalculateTangents();
        return SaveAsset(mesh,name,".asset");
    }

    static Transform Render(Transform parent,string display,string assetName,Vertex[][] parts,
        Material[] materials,Vector3 origin)
    {
        var t=New(display,parent,parent.gameObject.scene);
        t.localPosition=origin;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=MeshAsset(assetName,parts,origin);
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
        return t;
    }

    static BoxCollider Box(Transform child,Vector3 center,Vector3 size)
    {
        var c=child.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;return c;
    }

    static void BuildCellar(Transform root)
    {
        var finish=CellarFinishes();
        var parts=new Vertex[10][];
        CollisionBox[] boxes;
        var lamps=new List<Light>();
        using(var b=new BinaryReader(new MemoryStream(PlanBytes("CellarPlan"))))
        {
            for(int j=0;j<parts.Length;j++)parts[j]=ReadVertices(b);
            boxes=new CollisionBox[b.ReadInt32()];
            for(int j=0;j<boxes.Length;j++)boxes[j]=new CollisionBox(b);
            int count=b.ReadInt32();
            var lightParent=New("Lighting",root,root.gameObject.scene);
            for(int j=0;j<count;j++)
            {
                var light=New("Caged light "+(j+1),lightParent,root.gameObject.scene).gameObject.AddComponent<Light>();
                light.transform.localPosition=Read3(b);
                light.type=LightType.Point;light.color=CellarColors[(int)b.ReadSingle()];
                light.intensity=b.ReadSingle();light.range=b.ReadSingle();
                lamps.Add(light);
            }
            if(b.BaseStream.Position!=b.BaseStream.Length)
                throw new InvalidDataException("Unexpected cellar plan data.");
        }
        if(parts[0].Length!=WallBoxIndices.Length*36 || boxes.Length!=44)
            throw new InvalidDataException("The cellar plan has changed; preserve your original data and check the migration.");
        var savedBoxes=new BoxCollider[boxes.Length];
        var walls=New("Wood walls",root,root.gameObject.scene);
        for(int i=0;i<WallBoxIndices.Length;i++)
        {
            int bi=WallBoxIndices[i];
            var vertices=parts[0].Skip(i*36).Take(36).ToArray();
            var wall=Render(walls,WallNames[i],"Cellar "+WallNames[i],new[]{vertices},
                new[]{finish[0]},boxes[bi].center);
            savedBoxes[bi]=Box(wall,Vector3.zero,boxes[bi].size);
        }
        var floor=Render(root,"Stone floor","Cellar floor",new[]{parts[1]},new[]{finish[1]},boxes[0].center);
        savedBoxes[0]=Box(floor,Vector3.zero,boxes[0].size);

        // Remove only the exact triangle sets that comprise the old seven
        // low-poly barrel bodies and hoops. Replace with independent, editable
        // 48-sided profiles (curved normals, hard lid/hoop edges).
        var props=New("Barrels",root,root.gameObject.scene);
        for(int i=28;i<=34;i++)
        {
            Vector3 center=boxes[i].center;
            var position=new Vector3(center.x,0,center.z);
            parts[2]=WithoutBarrel(parts[2],position,384);
            parts[4]=WithoutBarrel(parts[4],position,768);
            var barrel=New("Barrel "+(i-27),props,root.gameObject.scene);
            barrel.localPosition=position;
            var mesh=BarrelAsset();
            barrel.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            barrel.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{finish[2],finish[4]};
            savedBoxes[i]=Box(barrel,center-position,boxes[i].size);
        }

        var details=New("Stairs and furnishings",root,root.gameObject.scene);
        for(int j=2;j<parts.Length;j++)
        {
            if(parts[j].Length==0)continue;
            Render(details,CellarMaterials[j],"Cellar "+CellarMaterials[j],
                new[]{parts[j]},new[]{finish[j]},Vector3.zero);
        }

        var physics=New("Structural collision",root,root.gameObject.scene);
        for(int i=0;i<boxes.Length;i++)
        {
            if(savedBoxes[i])continue;
            var t=New("Collision "+i,physics,root.gameObject.scene);
            t.localPosition=boxes[i].center;savedBoxes[i]=Box(t,Vector3.zero,boxes[i].size);
        }
        foreach(int sign in new[]{-1,1})
        {
            var t=New(sign<0?"Left hatch edge":"Right hatch edge",physics,root.gameObject.scene);
            t.localPosition=new Vector3(sign*1.043f,3.75f,.885f);
            Box(t,Vector3.zero,new Vector3(.314f,.1f,1.79f));
        }
        var ramp=New("Stair walk surface",root,root.gameObject.scene);
        ramp.localRotation=Quaternion.Euler(Mathf.Atan2(3.8f,4f)*Mathf.Rad2Deg,0,0);
        ramp.localPosition=new Vector3(0,1.9f,2)-ramp.up*.055f;
        Box(ramp,Vector3.zero,new Vector3(1.78f,.11f,Mathf.Sqrt(16f+3.8f*3.8f)));
        var loop=root.gameObject.AddComponent<AudioSource>();
        loop.playOnAwake=false;loop.spatialBlend=1;loop.minDistance=3;loop.maxDistance=14;
        loop.rolloffMode=AudioRolloffMode.Linear;loop.clip=OptionalAmbience();
        loop.loop=true;loop.volume=.29f;
        var binding=root.gameObject.AddComponent<CellarSceneLayout>();
        binding.walkableFloor=savedBoxes[0];
        binding.navigationBoxes=savedBoxes.Where((box,index)=>boxes[index].center.y<=3f).ToArray();
        binding.bulbs=lamps.ToArray();binding.ambience=loop;
    }

    static bool InBarrel(Vector3 p,Vector3 origin)
    {
        var delta=p-origin;
        return delta.x*delta.x+delta.z*delta.z < .42f*.42f && p.y>=-.001f && p.y<=1.075f;
    }
    static Vertex[] WithoutBarrel(Vertex[] vertices,Vector3 origin,int expected)
    {
        var remaining=new List<Vertex>(vertices.Length);
        for(int i=0;i<vertices.Length;i+=3)
        {
            if(InBarrel(vertices[i].p,origin)&&InBarrel(vertices[i+1].p,origin)&&InBarrel(vertices[i+2].p,origin))
                continue;
            remaining.Add(vertices[i]);remaining.Add(vertices[i+1]);remaining.Add(vertices[i+2]);
        }
        if(vertices.Length-remaining.Count!=expected)
            throw new InvalidDataException("Barrel removal did not match the expected geometry.");
        return remaining.ToArray();
    }

    const int BarrelSides=48;
    static readonly float[] BodyY={0,.075f,.27f,.535f,.8f,.995f,1.07f};
    static readonly float[] BodyR={.329f,.345f,.375f,.39f,.375f,.345f,.329f};
    static Vector3 Circle(float theta,float radius,float y)=>new Vector3(Mathf.Sin(theta)*radius,y,-Mathf.Cos(theta)*radius);

    static Vertex RingVertex(float theta,float y,float radius,float slope,float u,float v)
    {
        var n=new Vector3(Mathf.Sin(theta),-slope,-Mathf.Cos(theta)).normalized;
        return new Vertex(Circle(theta,radius,y),n,new Vector2(u,v));
    }

    static float Slope(float[] y,float[] r,int i)
    {
        int lo=Mathf.Max(i-1,0),hi=Mathf.Min(i+1,y.Length-1);
        return (r[hi]-r[lo])/Mathf.Max(.0001f,y[hi]-y[lo]);
    }

    static void Profiles(List<Vertex> triangles,float[] heights,float[] radii,float tile,bool smoothAcross)
    {
        for(int j=0;j<heights.Length-1;j++)
        {
            float segment=(radii[j+1]-radii[j])/(heights[j+1]-heights[j]);
            float bottom=smoothAcross?Slope(heights,radii,j):segment;
            float top=smoothAcross?Slope(heights,radii,j+1):segment;
            for(int i=0;i<BarrelSides;i++)
            {
                float u0=(float)i/BarrelSides,u1=(float)(i+1)/BarrelSides;
                float a=u0*2*Mathf.PI,b=u1*2*Mathf.PI;
                var p00=RingVertex(a,heights[j],radii[j],bottom,u0*tile,heights[j]);
                var p01=RingVertex(b,heights[j],radii[j],bottom,u1*tile,heights[j]);
                var p10=RingVertex(a,heights[j+1],radii[j+1],top,u0*tile,heights[j+1]);
                var p11=RingVertex(b,heights[j+1],radii[j+1],top,u1*tile,heights[j+1]);
                triangles.Add(p00);triangles.Add(p10);triangles.Add(p11);
                triangles.Add(p11);triangles.Add(p01);triangles.Add(p00);
            }
        }
    }

    static void Cap(List<Vertex> triangles,float y,float radius,bool top)
    {
        Vector3 normal=top?Vector3.up:Vector3.down;
        var center=new Vertex(new Vector3(0,y,0),normal,new Vector2(.5f,.5f));
        for(int i=0;i<BarrelSides;i++)
        {
            float a=2*Mathf.PI*i/BarrelSides,b=2*Mathf.PI*(i+1)/BarrelSides;
            Vector3 p=Circle(a,radius,y),q=Circle(b,radius,y);
            var v=new Vertex(p,normal,new Vector2(.5f+p.x/(2*radius),.5f+p.z/(2*radius)));
            var w=new Vertex(q,normal,new Vector2(.5f+q.x/(2*radius),.5f+q.z/(2*radius)));
            triangles.Add(center);triangles.Add(top?w:v);triangles.Add(top?v:w);
        }
    }

    static float Radius(float h)
    {
        for(int i=0;i<BodyY.Length-1;i++)
            if(h<=BodyY[i+1])
                return Mathf.Lerp(BodyR[i],BodyR[i+1],Mathf.InverseLerp(BodyY[i],BodyY[i+1],h));
        return BodyR[BodyR.Length-1];
    }

    static Mesh BarrelAsset()
    {
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(AssetFolder+"/Cellar Barrel smooth 48.asset");
        if(existing)return existing;
        var wood=new List<Vertex>();var iron=new List<Vertex>();
        Profiles(wood,BodyY,BodyR,2f,true);
        Cap(wood,BodyY[0],BodyR[0],false);Cap(wood,BodyY[BodyY.Length-1],BodyR[BodyR.Length-1],true);
        foreach(float at in new[]{.061f,.32f,.75f,1.009f})
        {
            // Four beveled metal hoops. The circumferential sides are smooth;
            // separate edge bands retain a crisp bevel around the wood.
            float[] y={at-.032f,at-.024f,at+.024f,at+.032f};
            float[] r={Radius(y[0])+.006f,Radius(y[1])+.017f,
                Radius(y[2])+.017f,Radius(y[3])+.006f};
            Profiles(iron,y,r,2f,false);
        }
        return MeshAsset("Cellar Barrel smooth 48",new[]{wood.ToArray(),iron.ToArray()},Vector3.zero);
    }

    static Material[] WardrobeFinishes()
    {
        var texture=ColorTexture("WardrobeWalnut");
        var oak=Resource<Material>("WardrobeWood");
        Color[] tint={new Color(.94f,.91f,.86f),new Color(.54f,.49f,.45f),
            new Color(.16f,.13f,.10f),new Color(.64f,.45f,.24f)};
        var finishes=new Material[4];
        for(int i=0;i<4;i++)
        {
            var mat=new Material(oak);
            mat.SetColor("_BaseColor",tint[i]);
            if(i<2) mat.SetTexture("_BaseMap", texture);
            mat.SetFloat("_Metallic", i<2 ? 0f : .54f);
            mat.SetFloat("_Smoothness",i<2 ? .16f : .42f);
            finishes[i]=SaveAsset(mat,"Wardrobe Material "+i,".mat");
        }
        return finishes;
    }
    static void BuildWardrobes(Transform container,Scene scene)
    {
        var finishes=WardrobeFinishes();
        var pieces=new Mesh[3];
        using(var b=new BinaryReader(new MemoryStream(PlanBytes("WardrobeJoinery"))))
        {
            for(int i=0;i<3;i++)
            {
                var parts=new Vertex[4][];
                for(int j=0;j<4;j++)parts[j]=ReadVertices(b);
                pieces[i]=MeshAsset("Wardrobe mesh "+i,parts,Vector3.zero);
            }
            if(b.BaseStream.Position!=b.BaseStream.Length)
                throw new InvalidDataException("Unexpected wardrobe joinery data.");
        }
        // Preserve the exact positions from the former runtime placement. Raycast
        // against colliders in this scene only, including an additive editor load.
        Physics.SyncTransforms();
        Wardrobe(container,scene,pieces,finishes,8.52f,18.69f,180,1);
        Wardrobe(container,scene,pieces,finishes,-6.69f,26.1f,90,2);
        Wardrobe(container,scene,pieces,finishes,13.89f,29.4f,-90,3);
    }

    static void Wardrobe(Transform parent,Scene scene,Mesh[] pieces,Material[] finishes,
        float x,float z,float yaw,int number)
    {
        Vector3 floor=new Vector3(x,.055f,z);
        var hits=Physics.RaycastAll(floor+Vector3.up*.75f,Vector3.down,1.1f,~0,QueryTriggerInteraction.Ignore);
        var nearest=hits.Where(h=>h.collider.gameObject.scene==scene).OrderBy(h=>h.distance).ToArray();
        if(nearest.Length>0)floor.y=nearest[0].point.y;
        var root=New("Wardrobe "+number,parent,scene);
        root.SetPositionAndRotation(floor,Quaternion.Euler(0,yaw,0));
        Part(root,"Carcass",pieces[0],finishes,Vector3.zero);
        var left=Part(root,"Left leaf",pieces[1],finishes,new Vector3(-.59f,0,.29f));
        var right=Part(root,"Right leaf",pieces[2],finishes,new Vector3(.59f,0,.29f));
        Box(root,new Vector3(0,1.065f,-.297f),new Vector3(1.32f,2.13f,.045f));
        Box(root,new Vector3(-.63f,1.065f,0),new Vector3(.07f,2.13f,.62f));
        Box(root,new Vector3(.63f,1.065f,0),new Vector3(.07f,2.13f,.62f));
        var front=Box(root,new Vector3(0,1.065f,.30f),new Vector3(1.19f,2.13f,.066f));
        var obstacle=root.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;
        obstacle.size=new Vector3(1.36f,2.13f,.66f);
        obstacle.center=Vector3.up*1.07f;obstacle.carving=true;
        var source=root.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.spatialBlend=.88f;source.minDistance=1.6f;
        source.maxDistance=13;source.dopplerLevel=0;
        var layout=root.gameObject.AddComponent<WardrobeSceneLayout>();
        layout.left=left;layout.right=right;layout.front=front;layout.source=source;
    }

    static Transform Part(Transform parent,string name,Mesh mesh,Material[] materials,Vector3 position)
    {
        var t=New(name,parent,parent.gameObject.scene);t.localPosition=position;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
        return t;
    }
}

// A clean batch build can start without manually opening the scene. Prepare it
// in Edit Mode before the build if it is enabled, rather than creating scenery
// inside the running player.
public sealed class HidingEnvironmentBuildCheck : IPreprocessBuildWithReport, IProcessSceneWithReport
{
    public int callbackOrder=>-100;
    public void OnProcessScene(Scene scene,BuildReport report)
    {
        if(report!=null && scene.path==HidingEnvironmentBaker.ScenePath && !HidingEnvironmentBaker.Ready(scene))
            throw new BuildFailedException("Shrek Play Room's hiding layout is not saved. Open/save the scene, then build.");
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        if(!EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==HidingEnvironmentBaker.ScenePath))return;
        var scene=SceneManager.GetSceneByPath(HidingEnvironmentBaker.ScenePath);
        bool opened=!scene.IsValid() || !scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene(HidingEnvironmentBaker.ScenePath,OpenSceneMode.Additive);
        try
        {
            bool needed=!HidingEnvironmentBaker.Ready(scene);
            if(!HidingEnvironmentBaker.Prepare(scene) || needed && scene.isDirty)
                throw new BuildFailedException("Could not persist Shrek's hiding environment. Open/save Shrek Play Room, then build again.");
        }
        finally
        {
            if(opened && scene.IsValid() && scene.isLoaded && !scene.isDirty)
                EditorSceneManager.CloseScene(scene,true);
        }
    }
}
