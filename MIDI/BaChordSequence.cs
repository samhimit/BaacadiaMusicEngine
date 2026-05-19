using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using UnityEngine;
using UnityEngine.Serialization;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    [System.Serializable]
    public class BaChordDefinition
    {
        public List<short> chordNotes;
        public BaScaleDefinition scaleDefinition;

        public BaChordDefinition()
        {
            chordNotes = new List<short>();
        }
    }
    
    
    
    public class BaChordSequence : ScriptableObject
    {
        public List<BaChordDefinition> chords;

        public BaChordSequence()
        {
            chords = new List<BaChordDefinition>();
        }

        public void FillInfo(MidiFile inputFile)
        {
            var objectsManager = inputFile.GetTrackChunks().First().ManageNotes();
            NoteDetectionSettings settings = new NoteDetectionSettings();
            var notes = inputFile.GetNotes();
            var channelNotes = notes.Where(note => note.Channel == 1 || note.Channel == 0);
            // I don't care it's still editor time baby
            var noteList = channelNotes.ToList();
            TempoMap tempoMap = inputFile.GetTempoMap();
            Dictionary<int, List<short>> ChordNotes = new Dictionary<int, List<short>>();
            foreach (var note in noteList)
            {
                TimeSignature timeSignature =
                    tempoMap.GetTimeSignatureAtTime(note.TimeAs<BarBeatFractionTimeSpan>(tempoMap));
                BarBeatFractionTimeSpan timeStartBarBeat =
                    TimeConverter.ConvertTo<BarBeatFractionTimeSpan>(note.Time, tempoMap);
                double start = timeStartBarBeat.Bars * timeSignature.Numerator + timeStartBarBeat.Beats;
                
                int index = (int)(start + 0.5);

                if (!ChordNotes.ContainsKey(index))
                {
                    ChordNotes[index] = new List<short>();
                }

                short chordNote = BaScale.GetOffsetInScaleDegreesFromRoot(BaMIDIConstants.C4 + 5, note.NoteNumber,
                    new[] { 2, 2, 2, 1, 2, 2, 1 });
                
                ChordNotes[index].Add(chordNote);
            }
            
            List<int> keyList = ChordNotes.Keys.ToList();
            keyList.Sort();

            int countToAdd = keyList.Count - chords.Count;
            for (int i = 0; i < countToAdd; ++i)
            {
                chords.Add(new BaChordDefinition());
            }

            int j = 0;
            foreach (var key in keyList)
            {
                List<short> notesPerChord = ChordNotes[key];
                foreach (var chordNote in notesPerChord)
                {
                    if (!chords[j].chordNotes.Contains(chordNote))
                    {
                        chords[j].chordNotes.Add(chordNote);
                    }
                }

                ++j;
            }
            
        }
    }
}
