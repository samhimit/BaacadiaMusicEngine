using System.Collections.Generic;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIOverlayRhythmTransformation : BaMIDITransformDefinition
    {
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            if (other.Events == null)
            {
                return;
            }
            
            SortedSet<short> motifScaleDegrees = sequence.GetNoteRange();
            var scaleDegreesEnum = motifScaleDegrees.GetEnumerator();

            sequence.Events = (BaMIDIEvent[])other.Events.Clone();
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                if (!scaleDegreesEnum.MoveNext())
                {
                    scaleDegreesEnum = motifScaleDegrees.GetEnumerator();
                    scaleDegreesEnum.MoveNext();
                }
                sequence.Events[i].ScaleDegree = scaleDegreesEnum.Current;
            }
            scaleDegreesEnum.Dispose();
        }
    }
}
