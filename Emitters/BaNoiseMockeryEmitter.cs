using System;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.Emitters;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaNoiseMockeryEmitter : BaEmitter
    {
        [SerializeField] private AK.Wwise.Event noiseSynthEvent;
        private int _lastPlayedSequence = -1;

        private void Awake()
        {
            bEnableOnStart = false;
        }

        protected override void StartPlayback()
        {
            BaMimicrySystem.OnMotifScheduled += OnHeardMotif;
        }

        protected override void StopPlayback()
        {
            BaMIDIScheduler.Ins.StopMIDISequence(gameObject,noiseSynthEvent);
            BaMimicrySystem.OnMotifScheduled -= OnHeardMotif;
        }

        private void OnHeardMotif(BaScheduledMIDISequence scheduledMotif)
        {
            if (!scheduledMotif.AkComponent.CompareTag("Player")) return;

            if (!bEmitterEnabled) return;

            BaScheduledMIDISequence noiseSequence = new BaScheduledMIDISequence(scheduledMotif);
            
            noiseSequence.AkComponent = gameObject;
            noiseSequence.AkEvent = noiseSynthEvent;
            noiseSequence.MotifType = BaAudibleSoundType.Noise;
            //noiseSequence.StartSample = noiseSequence.MIDIMoment.GetMIDIClock()
             //   .GetSampleTimeOfBeat(noiseSequence.StartSample, 2.0);
             noiseSequence.BeatOffset += 2.0;
            _lastPlayedSequence = BaMIDIScheduler.Ins.PostMidiSequence(noiseSequence);
        }
        
        
    }
}
