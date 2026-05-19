using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Runtime.CompilerServices;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    [System.Serializable]
    public struct BaMIDIEvent
    {
        // default midi parameters describing events
        // we use a short bc we want to store negative offsets
        [FormerlySerializedAs("NoteOffsetFromStart")] public short ScaleDegree;
        public byte Chan;
        public byte Velocity;
        public byte EndVelocity;
        // time offset stored by beats maybe?
        public double NoteStart;
        public double NoteLength;

        /// <summary>
        /// Generates a timed midi event using the midi scheduler, requires the midi scheduler instance to exist
        /// </summary>
        public Tuple<AkMIDIPost,AkMIDIPost> ConvertToAkMidiEvent(BaMIDIClock midiClock, ulong startSample, byte prevNote, double beatOffset)
        {
            AkMIDIPost midiPostStart = new AkMIDIPost();
            midiPostStart.byChan = Chan;
            AkMIDIPost midiPostEnd = new AkMIDIPost();
            midiPostEnd.byChan = Chan;
            
            // convert from midi time to samples
            midiPostStart.byVelocity = Velocity;
            midiPostStart.uOffset = midiClock.GetSampleTimeOfBeat(startSample,NoteStart + beatOffset); // (ulong)(NoteStart * samplesPerBeat); 
            midiPostStart.byType = AkMIDIEventTypes.NOTE_ON;
            
            midiPostEnd.byVelocity = EndVelocity;
            midiPostEnd.uOffset = midiClock.GetSampleTimeOfBeat(startSample,NoteStart + NoteLength + beatOffset); // (ulong)((NoteStart+NoteLength) * samplesPerBeat);
            midiPostEnd.byType = AkMIDIEventTypes.NOTE_OFF;
            
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            byte note = (byte)BaChordManager.Ins.GetScaleAtSample(midiPostStart.uOffset).NextNote(prevNote,ScaleDegree); // use the beginning of the notes time for both (so that chord changes don't fuck up stopping notes)
            midiPostStart.byOnOffNote = note;
            midiPostEnd.byOnOffNote = note;

            Tuple<AkMIDIPost, AkMIDIPost> midiPostTuple = new Tuple<AkMIDIPost, AkMIDIPost>(midiPostStart, midiPostEnd);
            return midiPostTuple;
        }
    }

    [System.Serializable]
    public struct BaMIDISequence
    {
        [SerializeField] public BaMIDIEvent[] Events;

        public BaMIDISequence(BaMIDISequence other)
        {
            Events = (BaMIDIEvent[]) other.Events.Clone();
        }
        
        // constructor to make a single note sequence on a midi note
        public BaMIDISequence(short scaleDegree, double noteLength)
        {
            Events = new BaMIDIEvent[1];
            Events[0].ScaleDegree = scaleDegree;
            Events[0].EndVelocity = 0;
            Events[0].Velocity = 127;
            Events[0].NoteLength = noteLength;
            Events[0].Chan = 0;
            Events[0].NoteStart = 0.0;
        }

        public BaMIDISequence(short scaleDegree, double noteLength, byte velocity)
        {
            Events = new BaMIDIEvent[1];
            Events[0].ScaleDegree = scaleDegree;
            Events[0].EndVelocity = 0;
            Events[0].Velocity = velocity;
            Events[0].NoteLength = noteLength;
            Events[0].Chan = 0;
            Events[0].NoteStart = 0.0;
        }
        
        public void FillInfo(MidiFile inputFile)
        {
            var objectsManager = inputFile.GetTrackChunks().First().ManageNotes();
            NoteDetectionSettings settings = new NoteDetectionSettings();
            var notes = inputFile.GetNotes();
            var channelNotes = notes.Where(note => note.Channel == 1 || note.Channel == 0);
            // I don't care it's editor time baby
            var noteList = channelNotes.ToList();
            Events = new BaMIDIEvent[noteList.Count()];
            int i = 0;
            short prevDegree = 0;
            foreach (var note in noteList)
            {
                // assume everything is in F Lyd
                short scaleDegree = BaScale.GetOffsetInScaleDegreesFromRoot(BaMIDIConstants.C4 + 5, note.NoteNumber,
                    new[] { 2, 2, 2, 1, 2, 2, 1 });
                Events[i].ScaleDegree = (short)(scaleDegree - prevDegree);
                prevDegree = scaleDegree;
                Events[i].Chan = note.Channel;
                Events[i].Velocity = note.Velocity;
                Events[i].EndVelocity = note.OffVelocity;
                
                TempoMap tempoMap = inputFile.GetTempoMap();
                TimeSignature timeSignature =
                    tempoMap.GetTimeSignatureAtTime(note.TimeAs<BarBeatFractionTimeSpan>(tempoMap));
                
                BarBeatFractionTimeSpan timeStartBarBeat =
                    TimeConverter.ConvertTo<BarBeatFractionTimeSpan>(note.Time, tempoMap);
                BarBeatFractionTimeSpan noteLengthBarBeat =
                    TimeConverter.ConvertTo<BarBeatFractionTimeSpan>(note.Length, tempoMap);
                Events[i].NoteStart = timeStartBarBeat.Bars * timeSignature.Numerator + timeStartBarBeat.Beats;
                Events[i].NoteLength = noteLengthBarBeat.Bars * timeSignature.Numerator + noteLengthBarBeat.Beats;

                i++;
            }
        }
        
        /// <summary>
        /// Get the MotifDefinition as a MIDIPost list, this "time locks" the motif to the midi moment, do this step last after all transformations. Some events in this list may have negative offsets if the startSample has already passed
        /// </summary>
        [Pure] public List<AkMIDIPost> GetAsMIDIList(BaMIDIClock midiClock, ulong startSample, short startingDegree, double beatOffset = 0.0)
        {
            List<AkMIDIPost> ret = new List<AkMIDIPost>();
            List<BaMIDIEvent> completedEvents = new List<BaMIDIEvent>();
            BaScale scaleAtStartSample = BaChordManager.Ins.GetScaleAtSample(startSample);
            byte prevNote = (byte)scaleAtStartSample.NextNote(scaleAtStartSample.GetRootNote(),startingDegree);
            
            foreach (var baMidiEvent in Events)
            {
                // need to add both tuples to the array
                var midiPosts = baMidiEvent.ConvertToAkMidiEvent(midiClock,startSample, prevNote, beatOffset);
                ret.Add(midiPosts.Item1);
                ret.Add(midiPosts.Item2);
                prevNote = midiPosts.Item1.byOnOffNote;
            }
            
            return ret;
        }

        public static AkMIDIPostArray ConvertListToArray(List<AkMIDIPost> list)
        {
            AkMIDIPostArray midiPostArrayBuffer = new AkMIDIPostArray(list.Count);
            int i = 0;
            foreach (var midiPost in list)
            {
                midiPostArrayBuffer[i] = midiPost;
                i++;
            }
            
            return midiPostArrayBuffer;
        }

        /// <summary>
        /// Gets the length of the motif in seconds (maybe don't call it often this is pretty jank and gross)
        /// </summary>
        public float GetMotifLength(BaMIDIMoment midiMoment)
        {
            return GetMotifLength(midiMoment,midiMoment.GetSampleAtStart());
        }

        /// <summary>
        /// Gets the length of the motif in seconds (maybe don't call it often this is pretty jank and gross)
        /// </summary>
        public float GetMotifLength(BaMIDIMoment midiMoment, ulong startSample)
        {
            uint sampleRate = BaMIDIScheduler.Ins.GetSampleRate();
            double beatLength = GetLengthInBeats();
            ulong endSample = midiMoment.GetMIDIClock().GetSampleTimeOfBeat(startSample, beatLength);
            
            return (float)(endSample - startSample) / sampleRate;
        }

        public int GetNoteCount()
        {
            return Events.Length;
        }

        public double GetLengthInBeats()
        {
            double lastNote = 0.0;
            foreach (var midiEvent in Events)
            {
                lastNote = Math.Max(midiEvent.NoteLength + midiEvent.NoteStart,lastNote);
            }

            return lastNote;
        }
        
        /// <summary>
        /// Returns a list of all notes contained within the sequence
        /// </summary>
        public SortedSet<short> GetNoteRange()
        {
            SortedSet<short> notes = new SortedSet<short>();
            short prevAbsoluteNote = 0;
            foreach (var midiEvent in Events)
            {
                prevAbsoluteNote = (short)(midiEvent.ScaleDegree + prevAbsoluteNote);
                notes.Add(prevAbsoluteNote);
            }
            return notes;
        }

        public short GetAbsoluteNote(int eventIndex)
        {
            short note = 0;
            for (int i = 0; i <= eventIndex; i++)
            {
                note += Events[eventIndex].ScaleDegree;
            }

            return note;
        }
    }

    [CreateAssetMenu(fileName = "MotifDefinition", menuName = "BaAudio/MotifDefinition")] 
    public class BaMotifDefinition : ScriptableObject
    {
        [SerializeField] private List<BaMIDISequence> startSequences;
        private int _lastPlayed = -1;

        public BaMotifDefinition()
        {
            startSequences = new List<BaMIDISequence>();
        }

        // returns a copy of a random start sequence
        public BaMIDISequence GetStartSequence()
        {
            int index = Random.Range(0, startSequences.Count);
            if (index == _lastPlayed)
                index = (index + 1) % startSequences.Count;
            _lastPlayed = index;
            return new BaMIDISequence(startSequences[index]);
        }
        
        public BaMIDISequence GetStartSequence(int index)
        {
            return new BaMIDISequence(startSequences[index]);
        }

        public List<BaMIDISequence> GetStartSequencesList()
        {
            return startSequences;
        }
    }
}
