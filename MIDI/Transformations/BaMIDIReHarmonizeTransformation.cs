using System.Collections.Generic;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIReHarmonizeTransformation : BaMIDITransformDefinition
    {
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            if (other.Events == null)
            {
                return;
            }
            ReHarmonize(ref sequence,other.GetNoteRange());
        }
        
        private void ReHarmonize(ref BaMIDISequence sequence, SortedSet<short> newNotes)
        {
            SortedSet<short> oldNotes = sequence.GetNoteRange();
            Dictionary<short, short> oldToNewNoteMappings = new Dictionary<short, short>();
            // max and min should match between the two, then figure out the inner ranges

            // TODO: figure out how to map the inner notes
            var oldEnd = oldNotes.Reverse().GetEnumerator();
            var oldStart = oldNotes.GetEnumerator();
            var newEnd = newNotes.Reverse().GetEnumerator();
            var newStart = newNotes.GetEnumerator();
            for (int j = 0; j <= (oldNotes.Count / 2) + 1; ++j)
            {
                if (!newStart.MoveNext())
                {
                    newStart = newNotes.GetEnumerator();
                    newStart.MoveNext();
                }

                if (!newEnd.MoveNext())
                {
                    newEnd = newNotes.Reverse().GetEnumerator();
                    newEnd.MoveNext();
                }
                
                if(oldStart.MoveNext())
                    oldToNewNoteMappings.TryAdd(oldStart.Current,newStart.Current);
                if(oldEnd.MoveNext())
                    oldToNewNoteMappings.TryAdd(oldEnd.Current,newEnd.Current);
                
                if(newStart.Current == 0) Debug.LogWarning("setting scale degree to 0"); 
                if(newEnd.Current == 0) Debug.LogWarning("setting scale degree to 0"); 
            }
            newStart.Dispose();
            newEnd.Dispose();
            oldStart.Dispose();
            oldEnd.Dispose();
            
            // map the notes
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                sequence.Events[i].ScaleDegree = oldToNewNoteMappings[sequence.Events[i].ScaleDegree];
            }
        }
    }
}
