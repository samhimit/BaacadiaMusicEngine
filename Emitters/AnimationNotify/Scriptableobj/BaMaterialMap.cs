using UnityEngine;
using System.Collections.Generic;


namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    [System.Serializable]
    public enum MaterialType
    {
        surfaceType_default,
        surfaceType_dirt,
        surfaceType_elevator,
        surfaceType_metal,
        surfaceType_sand,
        surfaceType_water,
        surfaceType_stone,
        surfaceType_plant
    };

    [System.Serializable]
    public struct MaterialtoEnum
    {
        public MaterialType type;
        public Material material;
    };

    [CreateAssetMenu(fileName = "MaterialMap", menuName = "AnimationNotify/MaterialMap")]
    public class BaMaterialMap : ScriptableObject
    {

        public List<MaterialtoEnum> materialMap;
        [SerializeField] private List<LayerMask> groundLayers;
        public LayerMask groundLayer;

        [HideInInspector]
        public Dictionary<Material, MaterialType> materialToEnum;

        public void OnEnable()
        {

            BuildRuntimeMap();
        }

        private void BuildRuntimeMap()
        {
            materialToEnum = new Dictionary<Material, MaterialType>();

            foreach (MaterialtoEnum mat in materialMap)
            {
                if (mat.material == null)
                    continue;

                materialToEnum.TryAdd(mat.material, mat.type);
            }

            groundLayer = groundLayers[0];
            foreach (var layer in groundLayers)
            {
                groundLayer |= layer;
            }
        }
    }
}
