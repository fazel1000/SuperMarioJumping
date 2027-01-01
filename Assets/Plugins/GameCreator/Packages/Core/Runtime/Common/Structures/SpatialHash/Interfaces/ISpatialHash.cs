using UnityEngine;

namespace GameCreator.Runtime.Common
{
    public interface ISpatialHash
    {
        sealed Vector3 Position => ((Component) this).transform.position;

        sealed int UniqueCode => GameCreator.Runtime.Common.GCSessionIds.Key(((Component) this).transform);
    }
}