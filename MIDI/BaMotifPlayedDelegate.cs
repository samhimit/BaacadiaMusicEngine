using System;
using System.Collections.Generic;
using UnityEngine;

// this is just the same as action (for now, we might have reasons to add or do more things here)
namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    public delegate void BaScheduledMIDIDelegate(BaScheduledMIDISequence scheduledMotif);
    public delegate void BaMIDINotesPostedDelegate(BaScheduledMIDISequence scheduledMotif, List<AkMIDIPost> postedNotes);
    public delegate void BaMIDISequenceFinishedDelegate(BaScheduledMIDISequence scheduledMotif);
}
