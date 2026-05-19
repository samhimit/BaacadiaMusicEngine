using System;
using System.Collections.Generic;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIRepetitionTransformation : BaMIDITransformDefinition
    {
        public double beatsToRepeat = 1.0;
        /* Additional times to repeat */
        public int repetitionTimes = 1;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            List<BaMIDIEvent> eventsToRepeat = new List<BaMIDIEvent>();
            short endingNote = 0;
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                if (sequence.Events[i].NoteStart < beatsToRepeat)
                {
                    eventsToRepeat.Add(sequence.Events[i]);
                    endingNote += sequence.Events[i].ScaleDegree;
                }
            }

            if (eventsToRepeat.Count <= 0) return;

            
            sequence.Events = new BaMIDIEvent[(repetitionTimes + 1) * eventsToRepeat.Count];
            int index = 0;
            for (int repetition = 0; repetition <= repetitionTimes; ++repetition)
            {
                foreach (var repeatEvent in eventsToRepeat)
                {
                    sequence.Events[index] = repeatEvent;

                    sequence.Events[index].NoteStart += beatsToRepeat * repetition;

                    index++;
                }

                if (repetition == 0)
                {
                    var baMIDIEvent = eventsToRepeat[0];
                    baMIDIEvent.ScaleDegree = (short)(baMIDIEvent.ScaleDegree - endingNote);
                    eventsToRepeat[0] = baMIDIEvent;
                }
            }
        }
    }
}
