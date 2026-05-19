using System.Collections;
using Baacadia.GameLogic.Runtime;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;
using UnityEngine.Serialization;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaLillypadEmitter : MonoBehaviour
    {
        [SerializeField] private BaRecordableSoundEmitter _soundEmitter;
        [SerializeField] private float importance = 100.0f;
        [SerializeField] private float delayBetweenSounds = 3.0f;
        [SerializeField] private float lfoPeriod = 30.0f;
        [SerializeField] private Lillypad[] _emitterLocations;
        
        private Coroutine loopingSoundCoroutine = null;

        private int _playingID = -1;
        
        private void OnEnable()
        {
            if (_soundEmitter != null)
            {
                _soundEmitter.OnEmitterStop += OnEmitterStop;
                _soundEmitter.OnEmitterPlay += OnEmitterStart;
            }

            AkUnitySoundEngine.SetRTPCValue("RTPC_recordableImportance", importance, _soundEmitter.gameObject);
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
                if (_soundEmitter.CurrentSoundType != SoundType.Empty)
                {
                    Lillypad lillypad = _emitterLocations[Random.Range(0, _emitterLocations.Length)];
                    
                    TriggerLillypad(lillypad);

                    float lfo = (Mathf.Sin((Time.time / lfoPeriod) * 2 * Mathf.PI) + Mathf.Sin((1.7f * Time.time / lfoPeriod) * 2 * Mathf.PI)) / 2.0f;
                    yield return new WaitForSeconds(Random.Range(0.5f + lfo * 0.25f, delayBetweenSounds + (delayBetweenSounds * lfo / 2) + 0.25f));
                }
                else
                {
                    yield break;
                }
            }
        }

        public void TriggerLillypad(Lillypad pad)
        {
            var midiMoment = new BaMIDIMoment(fraction:2);
            _playingID =
                BaMimicrySystem.Ins.PostRecordableSoundMotif(pad.gameObject,
                    _soundEmitter.CurrentSoundType,midiMoment,0.0);

            if (_playingID != BaScheduledMIDISequence.INVALID_ID)
            {
                BaScheduledMIDISequence sequence = BaMIDIScheduler.Ins.GetMIDISequence(_playingID);
                pad.RegisterBounce(ref sequence.OnNotesPosted);
            }
        }

        private void OnEmitterStop(SoundType soundType)
        {
            if (loopingSoundCoroutine != null)
            {
                StopCoroutine(loopingSoundCoroutine);
                loopingSoundCoroutine = null;
            }
            
            BaMIDIScheduler.Ins.StopMIDISequence(_playingID);
        }

        private void OnEmitterStart(SoundType soundType)
        {
            loopingSoundCoroutine = StartCoroutine(LoopSoundCoroutine());
        }
    }
}
