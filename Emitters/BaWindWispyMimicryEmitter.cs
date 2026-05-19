using System;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaWindWispyMimicryEmitter : MonoBehaviour
    {
        [SerializeField] private AK.Wwise.Event windEvent;
        [SerializeField] private float lfoPeriod = 60.0f;
        private GameObject _player;

        private void OnEnable()
        {
            BaMimicrySystem.OnMotifScheduled += OnHeardMotif;
            
        }

        private void OnDisable()
        {
            BaMimicrySystem.OnMotifScheduled -= OnHeardMotif;
        }
        
        private void OnHeardMotif(BaScheduledMIDISequence scheduledMotif)
        {
            if (_player == null)
            {
                _player = GameObject.FindGameObjectWithTag("Player");
            }
            
            if ((_player.gameObject.transform.position - scheduledMotif.AkComponent.transform.position).sqrMagnitude >
                75 * 75)
                return;
            
            
            BaScheduledMIDISequence windSequence = new BaScheduledMIDISequence(scheduledMotif);
            float lfo = Mathf.Sin(((lfoPeriod * 0.7f + Time.time) / lfoPeriod) * 2 * Mathf.PI);
            
            windSequence.AkComponent = gameObject;
            windSequence.AkEvent = windEvent;
            windSequence.BeatOffset += Math.Max((int)(scheduledMotif.MIDISequence.GetLengthInBeats() + 0.5) + (int)(2 * lfo),0.0);
            windSequence.MotifType = BaAudibleSoundType.Empty;
            
            BaMIDITimeStretchTransformation compStretchTransformation = new BaMIDITimeStretchTransformation
            {
                chance = 1.0f,
                speed = Mathf.Pow(2,(int)(lfo + 1))
            };
            compStretchTransformation.Transform(ref windSequence.MIDISequence, new BaMIDISequence());
            BaMIDIPitchShiftTransformation pitchShiftTransformation = new BaMIDIPitchShiftTransformation
            {
                chance = 1.0f,
                offset = -7
            };
            pitchShiftTransformation.Transform(ref windSequence.MIDISequence, new BaMIDISequence());
            
            BaMIDIScheduler.Ins.PostMidiSequence(windSequence);
        }
    }
}
