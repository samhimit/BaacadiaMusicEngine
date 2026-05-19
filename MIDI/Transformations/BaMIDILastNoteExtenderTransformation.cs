using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using UnityEngine;

namespace GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDILastNoteExtenderTransformation : BaMIDITransformDefinition
    {
        public double extraLength = 1.0;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            BaMIDIEvent temp = sequence.Events[^1];
            temp.NoteLength += extraLength;
            sequence.Events[^1] = temp;
        }
    }
}
