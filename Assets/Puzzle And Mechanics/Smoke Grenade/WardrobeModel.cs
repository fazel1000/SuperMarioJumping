using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Three shared, pre-bevelled meshes. Vertex coordinates in metres, front along +Z.
internal sealed class WardrobeModel
{
    internal readonly Transform root, left, right;
    internal readonly BoxCollider front;
    internal readonly AudioSource source;
    internal Vector3 At(float x,float y,float z) => root.TransformPoint(x,y,z);
    internal sealed class Kit
    {
        internal readonly Mesh[] pieces = new Mesh[3];
        internal readonly Material[] finishes = new Material[4];
        internal readonly AudioClip hinge = Resources.Load<AudioClip>("WardrobeHinge");
        internal readonly AudioClip latch = Resources.Load<AudioClip>("WardrobeLatch");
        internal readonly AudioClip breach = Resources.Load<AudioClip>("WardrobeBreach");
        internal Kit()
        {
            var texture = Resources.Load<Texture2D>("WardrobeWalnut");
            Material oak = Resources.Load<Material>("WardrobeWood");
            Color[] tint = {new Color(.94f,.91f,.86f),new Color(.54f,.49f,.45f),
                new Color(.16f,.13f,.10f),new Color(.64f,.45f,.24f)};
            for(int i=0;i<4;i++)
            {
                var mat = new Material(oak);
                mat.SetColor("_BaseColor",tint[i]);
                if(i<2) mat.SetTexture("_BaseMap", texture);
                mat.SetFloat("_Metallic", i<2 ? 0f : .54f);
                mat.SetFloat("_Smoothness",i<2 ? .16f : .42f);
                finishes[i]=mat;
            }
            using(var input = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WardrobeJoinery").bytes)))
            for(int n=0;n<3;n++)
            {
                var points=new List<Vector3>(); var normals=new List<Vector3>(); var uv=new List<Vector2>();
                var faces=new int[4][];
                for(int j=0;j<4;j++)
                {
                    faces[j]=new int[input.ReadInt32()];
                    for(int k=0;k<faces[j].Length;k++)
                    {
                        faces[j][k]=points.Count;
                        points.Add(new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()));
                        normals.Add(new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()));
                        uv.Add(new Vector2(input.ReadSingle(),input.ReadSingle()));
                    }
                }
                Mesh mesh=new Mesh {name="Walnut "+n};
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0,uv);
                mesh.subMeshCount=4;
                for(int j=0;j<4;j++) mesh.SetTriangles(faces[j],j);
                mesh.RecalculateBounds(); mesh.UploadMeshData(true); pieces[n]=mesh;
            }
        }
        internal void Dispose()
        {
            foreach(var mesh in pieces) Object.Destroy(mesh);
            foreach(var mat in finishes) Object.Destroy(mat);
        }
    }

    internal WardrobeModel(Kit kit,Transform parent,Vector3 position,float yaw,int number)
    {
        root=new GameObject("Wardrobe "+number).transform;
        root.SetParent(parent,false);
        root.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
        Part(kit,"Carcass",0,Vector3.zero);
        left=Part(kit,"Left leaf",1,new Vector3(-.59f,0,.29f));
        right=Part(kit,"Right leaf",2,new Vector3(.59f,0,.29f));
        Box(0,-.297f,1.32f,.045f);
        Box(-.63f,0,.07f,.62f); Box(.63f,0,.07f,.62f);
        front=Box(0,.30f,1.19f,.066f);
        var obstacle=root.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;
        obstacle.size=new Vector3(1.36f,2.13f,.66f);
        obstacle.center=Vector3.up*1.07f;
        obstacle.carving=true;
        source=root.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.spatialBlend=.88f; source.minDistance=1.6f;
        source.maxDistance=13;source.dopplerLevel=0;
    }
    private BoxCollider Box(float x,float z,float w,float d)
    {
        var collider=root.gameObject.AddComponent<BoxCollider>();
        collider.center=new Vector3(x,1.065f,z);collider.size=new Vector3(w,2.13f,d);
        return collider;
    }
    private Transform Part(Kit kit,string name,int index,Vector3 position)
    {
        var child=new GameObject(name);
        child.transform.SetParent(root,false);child.transform.localPosition=position;
        child.AddComponent<MeshFilter>().sharedMesh=kit.pieces[index];
        child.AddComponent<MeshRenderer>().sharedMaterials=kit.finishes;
        return child.transform;
    }
    internal void Open(float fraction)
    {
        left.localRotation=Quaternion.Euler(0,-98*fraction,0);
        right.localRotation=Quaternion.Euler(0,94*fraction,0);
        front.enabled=fraction<.025f;
    }
    internal void Play(AudioClip clip,float gain,float pitch=1)
    {
        source.pitch=pitch;
        if(clip) source.PlayOneShot(clip,gain);
    }
}
