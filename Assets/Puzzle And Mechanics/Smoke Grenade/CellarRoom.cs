using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

internal sealed class CellarRoom
{
    readonly Transform root;
    readonly CellarSceneLayout layout;
    readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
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

    public CellarRoom(CellarSceneLayout saved)
    {
        layout = saved;
        root = saved.transform;
        upper = root.TransformPoint(0,3.8f,-.45f);
        if(saved.ambience)
        {
            if(!saved.ambience.clip)saved.ambience.clip=Resources.Load<AudioClip>("CellarRoom");
            if(saved.ambience.clip && !saved.ambience.isPlaying)saved.ambience.Play();
        }
    }

    void CollectSources()
    {
        // Use scene-authored colliders, including any adjustments made in the
        // editor. The corridor's baked NavMesh is never replaced.
        sources.Clear();
        foreach(var box in layout.navigationBoxes)
        {
            if(!box || !box.enabled || !box.gameObject.activeInHierarchy) continue;
            var scale=box.transform.lossyScale;
            var size=Vector3.Scale(box.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,
                transform=Matrix4x4.TRS(box.transform.TransformPoint(box.center),box.transform.rotation,Vector3.one),
                size=size,area=box==layout.walkableFloor?0:1});
        }
    }

    public void Connect(int id)
    {
        if(link.valid)return;
        var cfg=NavMesh.GetSettingsByID(id);
        if(!instance.valid)
        {
            CollectSources();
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
    public void Dispose()
    {
        Disconnect();
        if(instance.valid)instance.Remove();
        if(nav)Object.Destroy(nav);
        if(layout && layout.ambience)layout.ambience.Stop();
    }
}
