using UnityEngine;
using UnityEngine.Serialization;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    [CreateAssetMenu(fileName = "ScaleDefinition", menuName = "BaAudio/ScaleDefinition")] 
    public class BaScaleDefinition : ScriptableObject
    {
        [FormerlySerializedAs("name")] public string scaleName;
        public int[] stepIntervals;
    }
    
    public readonly struct BaScale
    {
        public enum QuantizeType
        {
            Closest,
            Floor,
            Ceiling
        }
        
        
        public static int ScaleLength = 120;
        
        private readonly int[] _notes;
        private readonly int _root;
        private readonly int _rootIndex;
        private readonly BaScaleDefinition _definition;

        public BaScale(BaScaleDefinition baScaleDefinition, int startingNote)
        {
            _notes = new int[ScaleLength];
            _notes[0] = startingNote % 12;
            _root = _notes[0] + BaMIDIConstants.C4;
            _rootIndex = 0;
            _definition = baScaleDefinition;
            
            int scaleIndex = 0;
            int noteIndex = 1; // already plugging in the base note
            while (noteIndex < ScaleLength)
            {
                _notes[noteIndex] = _notes[noteIndex-1] + baScaleDefinition.stepIntervals[scaleIndex++ % (baScaleDefinition.stepIntervals.Length)];
                if (_notes[noteIndex] == _root)
                    _rootIndex = noteIndex;
                noteIndex++;
            }
        }

        public int NextNote(int inputNote, int scaleSteps = 1)
        {
            int nextNoteIndex = 0;
            while (nextNoteIndex < _notes.Length)
            {
                if (_notes[nextNoteIndex] >= inputNote)
                    break;
                nextNoteIndex++;
            }
            // nextNoteIndex is now the index of the note right after the one we found
            
            // now we want to handle stepping back onto the note we input
            if (scaleSteps > 0 && _notes[nextNoteIndex] != inputNote)
            {
                nextNoteIndex--;
            }
            
            return _notes[Mathf.Clamp(nextNoteIndex + scaleSteps,0,_notes.Length-1)];
        }

        public int QuantizeNote(int inputNote, QuantizeType quantizeType = QuantizeType.Closest)
        {
            int aboveNote = NextNote(inputNote, 1);
            int belowNote = NextNote(inputNote, -1);
            switch (quantizeType)
            {
                case QuantizeType.Ceiling:
                    return aboveNote;
                case QuantizeType.Floor:
                    return belowNote;
                case QuantizeType.Closest:
                    return aboveNote - inputNote < inputNote - belowNote ? aboveNote : belowNote;
            }
            return inputNote;
        }

        public int GetRootNote()
        {
            return _root;
        }

        public int[] GetScaleIntervalSteps()
        {
            return _definition.stepIntervals;
        }
        
        public static short GetOffsetInScaleDegreesFromRoot(byte rootNote, byte note, int[] scale)
        {
            short scaleDegrees = 0;
            short dir = (short)(rootNote < note ? 1 : -1);
            
            // finish when greater than or equal (there's a chance the note isn't in the scale and we scream if that happens :,))
            if (dir > 0)
            {
                while (note > rootNote)
                {
                    rootNote += (byte)scale[scaleDegrees % scale.Length];
                    scaleDegrees++;
                }
            }
            else
            {
                while (rootNote > note)
                {
                    int index = (scaleDegrees + (scale.Length - 1)) % scale.Length;
                    rootNote -= (byte)scale[index];
                    scaleDegrees++;
                }
            }

            return (short)(scaleDegrees * dir);
        }

        public static int Modulo(int x, int mod)
        {
            int ret = x % mod;
            if (ret < 0) ret += mod;
            return ret;
        }
    }
}
