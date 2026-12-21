using Spine.Unity;
using UnityEngine;

namespace Game
{
    public interface IManagableAsset
    {
        public SkeletonDataAsset GetSpine(int index);
        public GameObject GetPrefab(int index);
    }
}