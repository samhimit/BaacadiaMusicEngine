using System;
using System.Collections.Generic;
using Baacadia.GameLogic.Runtime;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Mimicry
{
    [CreateAssetMenu(fileName = "SoundTypeDatabase", menuName = "GameData/SoundTypeDatabase", order = -1000)]
    public class BaAudibleSoundTypeDatabase : ScriptableObject
    {
        public List<BaAudibleSoundTypeData> _soundTypesData;
    }

    public enum BaAudibleSoundType
    {
        Empty, // Default value, no sound
        Assemble,
        Sing,
        Noise,
        CreakingTree,
        RecordableSuccess,
        BellBug,
        WhaleKoi,
        VineResponse,
        JellyfishResponse,
        
        // Collectibles
        MushroomSpores = 100,
        LillyPad,
        Fruit,
        
        CollectibleEnd = 999,
    }

    [Serializable]
    public class BaAudibleSoundTypeData
    {
        public BaAudibleSoundType audibleSoundType;
        public AK.Wwise.Event akEvent;
        public BaMotifDefinition motifDefinition;
        public Color vfxColor = Color.white;
        [SerializeField][SerializeReference] private List<BaMIDITransformDefinition> midiTransforms;
        
        public List<BaMIDITransformDefinition> GetTransformations()
        {
            return midiTransforms;
        }
    }
}
