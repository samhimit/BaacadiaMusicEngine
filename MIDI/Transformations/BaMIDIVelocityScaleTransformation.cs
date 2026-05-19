using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using UnityEngine;

namespace GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIVelocityScaleTransformation : BaMIDITransformDefinition
    {
        public float scale = 1.0f;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                sequence.Events[i].Velocity = (byte) Mathf.Clamp(sequence.Events[i].Velocity * scale,0,127);
                sequence.Events[i].EndVelocity = (byte) Mathf.Clamp(sequence.Events[i].EndVelocity * scale, 0 ,127);
            }
        }
    }
}
