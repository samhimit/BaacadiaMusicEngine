using System.Collections.Generic;
using System.Linq;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using UnityEngine;

namespace GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIPitchInvertTransformation : BaMIDITransformDefinition
    {
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            List<short> notes = sequence.GetNoteRange().ToList();
            notes.Sort();

            for (int i = 0; i < sequence.Events.Length; ++i)
            { 
                short oldScaleDegree = sequence.Events[i].ScaleDegree;
                int index = notes.IndexOf(oldScaleDegree);
                sequence.Events[i].ScaleDegree = notes[(notes.Count-1)-index];
            }
        }
    }
}
