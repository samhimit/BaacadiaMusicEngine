using System;
using System.Collections;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Debugging
{
    public class BaMetronomeDebug : MonoBehaviour
    {
        [SerializeField] private AK.Wwise.Event metronomeEvent;
        [SerializeField] private BaClockIndex metronomeIndex = BaClockIndex.Default;
        [SerializeField] private ulong subdivision = 1;
        private float _timeBetween = 1.0f;
        private ulong _lastPost = 0;
        
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            //_timeBetween = 0.8f * BaMIDIScheduler.Ins.GetMIDIClock(metronomeIndex).GetTempo() / (60.0f * subdivision);
            //StartCoroutine(Metronome());
        }

        IEnumerator Metronome()
        {
            while (true)
            {
                
                yield return new WaitForSeconds(_timeBetween);
            }
        }

        void Update()
        {
            ulong time = BaMIDIScheduler.Ins.GetMIDIClock(metronomeIndex).CalculateNextFraction(subdivision);
            if (time - _lastPost > 5)
            {
                Debug.LogFormat("{0} ticks since last", (time-_lastPost));
                _lastPost = time;
                BaMIDIScheduler.Ins.PostOnNextBeat(gameObject, metronomeEvent,midiMoment: new BaMIDIMoment(subdivision, metronomeIndex));
                
            }
        }
    }
}
