using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;

namespace Game
{
    
    public class UnitStackableFxAssetsManager : MonoBehaviour, IManagableAsset
    {
        [SerializeField] public List<GameObject> Prefabs;
        [SerializeField] public List<SkeletonDataAsset> Spines;

        public SkeletonDataAsset GetSpine(int index)
        {
            return Spines.ElementAtOrDefault(index);
        }
    
        public GameObject GetPrefab(int index)
        {
            return Prefabs.ElementAtOrDefault(index);
        }
    }
}