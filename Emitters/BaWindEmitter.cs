using System;
using System.Collections;
using System.Collections.Generic;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Baacadia
{
    public class BaWindEmitter : MonoBehaviour
    {
        [SerializeField] private AK.Wwise.Event windEvent;
        [SerializeField] private float lfoPeriod = 60.0f;
        [SerializeField] private int chordIndex = 0;

        private void Start()
        {
            StartCoroutine(WindRoutine());
        }

        IEnumerator WindRoutine()
        {
            while (true)
            {
                List<short> chordTones = BaChordManager.Ins.GetCurrentChordTones(chordIndex);

                float lfo = Mathf.Sin(((Time.time * (chordIndex +1)) / lfoPeriod) * 2 * Mathf.PI);
                int octave = Random.Range(-1, 1);
                short scaleDegree = (short)(chordTones[Random.Range(0, chordTones.Count - 1)] + octave * 7);
                double length = 4.0 * (Random.Range(1, 4) + -octave);
                byte velocity = (byte)(100 + 27 * lfo);

                BaMIDIScheduler.Ins.PostMidiSequence(gameObject, windEvent, new BaMIDISequence(scaleDegree, length, velocity));
                
                yield return new WaitForSeconds(Random.Range(0.0f, 2.0f) * lfo + 4.0f);
            }
        }
    }
}
