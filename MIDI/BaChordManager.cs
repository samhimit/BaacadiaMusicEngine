using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    public static class BaMIDIConstants
    {
        public const byte C4 = 60;
    }

    public class BaChordChange
    {
        public readonly ulong StartSample;
        public readonly BaScale Scale;
        public ulong EndSample = UInt64.MaxValue;

        public BaChordChange(ulong startSample, BaScale scale)
        {
            StartSample = startSample;
            Scale = scale;
        }
    }
    
    
    public class BaChordManager : MonoBehaviour
    {
        public static BaChordManager Ins { get; private set; }
        [SerializeField] private BaScaleDefinition PentatonicDefintion;
        public List<short>[] PentatonicScaleDegrees;
        
        [SerializeField] private BaChordSequence chordSequence;
        [SerializeField] private short rootNote = BaMIDIConstants.C4 + 5;

        private List<BaChordChange> _chordChanges;
        private Coroutine _chordWanderRoutine;
        public event Action<bool> OnChordSequenceStateChanged;
        
        private void Awake()
        {
            if (Ins == null)
            {
                Ins = this;

                PentatonicScaleDegrees = new List<short>[3];
                // would be nice if this was not hardcoded
                PentatonicScaleDegrees[0] = new List<short>(){0,1,2,4,5}; // F pentatonic FGACD
                PentatonicScaleDegrees[1] = new List<short>(){1,2,3,5,6}; // G pentatonic GABDE
                PentatonicScaleDegrees[2] = new List<short>(){1,2,4,5,6}; // C pentatonic GACDE

                _chordChanges = new List<BaChordChange>();
                AddChordChange(0, new BaScale(chordSequence.chords[0].scaleDefinition, rootNote));
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            _chordWanderRoutine = StartCoroutine(ChordWanderCoroutine());
        }

        private void AddChordChange(ulong sample, BaScale scale)
        {
            if (_chordChanges.Count > 0)
                _chordChanges[^1].EndSample = sample;
            
            _chordChanges.Add(new BaChordChange(sample,scale));
        }

        public BaScale GetScaleAtSample(ulong sample)
        {
            ulong oldestSample = BaMIDIScheduler.Ins.GetOldestScheduledSample();

            _chordChanges.RemoveAll(change => change.EndSample < oldestSample);
            
            foreach (var chord in _chordChanges)
            {
                if (chord.EndSample > sample && chord.StartSample <= sample)
                {
                    return chord.Scale;
                }
            }
            
            // uh oh
            Debug.LogError("Could not find a scale for sample, somethings gone very wrong: using default scale");
            return new BaScale(chordSequence.chords[0].scaleDefinition, rootNote);
        }

        public List<short> GetCurrentChordTones(int index)
        {
            return PentatonicScaleDegrees[index];
        }
        
        // TODO: MAKE THIS NOT RANDOMLY TIME BASED BUT BASED OFF GAMES EVENTS OR A MIDI CLOCK
        IEnumerator ChordWanderCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(60.0f);
                MoveToNextPentatonicChord();
            }
        }

        public void MoveToNextPentatonicChord(int i = 1)
        {
            int distance = 5 * i;
            int nextRoot = _chordChanges[^1].Scale.GetRootNote();
            if (distance > 6 || distance < -6)
            {
                distance = BaScale.Modulo(distance,12);
            }

            nextRoot += distance;

            if (nextRoot > rootNote + 12)
                nextRoot -= 12;

            AddChordChange(BaMIDIScheduler.Ins.GetMIDIClock().GetFirstBeatOutsideScheduled(),new BaScale(chordSequence.chords[0].scaleDefinition, nextRoot));
        }

        public void SetChordWandering(bool bActive)
        {
            if (bActive)
            {
                if (_chordWanderRoutine == null)
                {
                    _chordWanderRoutine = StartCoroutine(ChordWanderCoroutine());
                }
            }
            else
            {
                if (_chordWanderRoutine != null)
                {
                    StopCoroutine(_chordWanderRoutine);
                    _chordWanderRoutine = null;
                }
            }
        }

        public void StartChordSequence()
        {
            StopCoroutine(_chordWanderRoutine);
            OnChordSequenceStateChanged?.Invoke(true);
            StartCoroutine(ChordSequence());
        }

        IEnumerator ChordSequence()
        {
            MoveToNextPentatonicChord(-4);
            yield return new WaitForSeconds(10.0f);
            MoveToNextPentatonicChord(-4);
            yield return new WaitForSeconds(10.0f);
            OnChordSequenceStateChanged?.Invoke(false);
            _chordWanderRoutine = StartCoroutine(ChordWanderCoroutine());
        }
    }
}
