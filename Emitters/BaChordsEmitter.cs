using System.Collections;
using System.Collections.Generic;
using Baacadia.GameLogic.Runtime;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;
using UnityEngine.Serialization;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaChordsEmitter : MonoBehaviour
    {
        [SerializeField] private BaRecordableSoundEmitter _soundEmitter;
        [SerializeField] private BaAudibleSoundType chordsSoundType;
        [SerializeField] private BaChordSequence chordSequence;
        [SerializeField] private float lfoPeriod = 60.0f;
        [SerializeField] private int notesPerChord = 4;
        private int noteCount = 0;
        private int chordIndex = 0;
        
        private Coroutine loopingSoundCoroutine = null;
        
        private void OnEnable()
        {
            if (_soundEmitter != null)
            {
                _soundEmitter.OnEmitterStop += OnEmitterStop;
                _soundEmitter.OnEmitterPlay += OnEmitterStart;
            }
        }

        private void OnDisable()
        {
            if (_soundEmitter != null)
            {
                _soundEmitter.OnEmitterStop -= OnEmitterStop;
                _soundEmitter.OnEmitterPlay -= OnEmitterStart;
            }
        }
        
        private IEnumerator LoopSoundCoroutine()
        {
            while (true)
            {
                if (noteCount >= notesPerChord)
                {
                    chordIndex = (chordIndex + 1) % chordSequence.chords.Count;
                    noteCount = 0;
                }

                var chordDef = chordSequence.chords[chordIndex];
                
                
                float lfo = Mathf.Sin((Time.time / lfoPeriod) * 2 * Mathf.PI);
                int octave = Random.Range(-1, 1);

                short scaleDegree = (short)(chordDef.chordNotes[Random.Range(0, chordDef.chordNotes.Count - 1)] + octave * 7) ;
                double length = 4.0 * (Random.Range(1, 3) - octave);

                var akEvent = BaMimicrySystem.Ins.GetAkEvent(chordsSoundType);
                BaMIDIScheduler.Ins.PostMidiSequence(gameObject, akEvent, new BaMIDISequence(scaleDegree, length));
                noteCount++;
                yield return new WaitForSeconds(Random.Range(0.0f, 2.0f) * lfo + 4.0f);
            }
        }

        private void OnEmitterStop(SoundType s)
        {
            if (loopingSoundCoroutine != null)
            {
                StopCoroutine(loopingSoundCoroutine);
                loopingSoundCoroutine = null;
            }
        }

        private void OnEmitterStart(SoundType s)
        {
            loopingSoundCoroutine = StartCoroutine(LoopSoundCoroutine());
        }
    }
}
