using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIPitchShiftTransformation : BaMIDITransformDefinition
    {
        public int offset;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            sequence.Events[0].ScaleDegree = (short)(offset + sequence.Events[0].ScaleDegree);
            /*
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                sequence.Events[i].ScaleDegree = (short)(offset + sequence.Events[i].ScaleDegree);
            }
            */
        }
    }
}
