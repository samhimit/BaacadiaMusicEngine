using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{ 
    [System.Serializable]
    public abstract class BaMIDITransformDefinition
    {
        public float chance;
        public virtual bool Transform(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            if (Random.Range(0.0f, 1.0f) <= chance)
            {
                DoTransformWork(ref sequence, other);
            }

            return false;
        }

        protected abstract void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other);
    }
}
