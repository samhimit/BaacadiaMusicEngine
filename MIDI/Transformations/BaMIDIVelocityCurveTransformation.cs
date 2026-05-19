using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using UnityEngine;

namespace GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIVelocityCurveTransformation : BaMIDITransformDefinition
    {
        public AnimationCurve velocityCurve;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            double length = sequence.GetLengthInBeats();
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                sequence.Events[i].Velocity = (byte) Mathf.Clamp(sequence.Events[i].Velocity * velocityCurve.Evaluate((float)(sequence.Events[i].NoteStart / length)),0,127);
                sequence.Events[i].EndVelocity = (byte) Mathf.Clamp(sequence.Events[i].EndVelocity * velocityCurve.Evaluate((float)((sequence.Events[i].NoteStart + sequence.Events[i].NoteLength) / length)), 0 ,127);
            }
        }
    }
}
