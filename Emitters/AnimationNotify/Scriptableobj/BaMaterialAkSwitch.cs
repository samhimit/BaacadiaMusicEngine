using System.Collections.Generic;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    [System.Serializable]
    public struct EnumtoSwitch
    {
        public MaterialType type;
        public AK.Wwise.Switch akSwitch;
    };


    [CreateAssetMenu(fileName = "MaterialAkSwitch", menuName = "AnimationNotify/MaterialAkSwitch")]
    public class BaMaterialAkSwitch : ScriptableObject
    {
        public List<EnumtoSwitch> materialMap;

        [HideInInspector]
        public Dictionary<MaterialType, AK.Wwise.Switch> enumToSwitch;

        public void OnEnable()
        {
            BuildRuntimeMap();
        }

        private void BuildRuntimeMap()
        {
            enumToSwitch = new Dictionary<MaterialType, AK.Wwise.Switch>();

            foreach (EnumtoSwitch mat in materialMap)
            {

                if (!enumToSwitch.ContainsKey(mat.type))
                {
                    enumToSwitch.Add(mat.type, mat.akSwitch);
                }
            }
        }
    }
}
