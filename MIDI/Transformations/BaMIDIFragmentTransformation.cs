using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIFragmentTransformation : BaMIDITransformDefinition
    {
        public float noteChance = 0.75f;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            // create new events array then calculate how many notes to keep, then if prefer downbeats copy those over
            int newLength = (int)(sequence.Events.Length * noteChance);
            if (newLength < 1)
                newLength = 1;

            BaMIDIEvent[] newEvents = new BaMIDIEvent[newLength];
            List<BaMIDIEvent> oldEvents = new List<BaMIDIEvent>(sequence.Events);
            var ordered = oldEvents.OrderBy(x => Random.Range(0.0f,1.0f));

            int i = 0;
            foreach (var midiEvent in ordered)
            {
                newEvents[i] = midiEvent;
                if (++i >= newLength)
                    break;
            }

            sequence.Events = newEvents;
        }
    }
}
