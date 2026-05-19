using System;
using System.Collections;
using System.Collections.Generic;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaRecordablePadEmitter : MonoBehaviour
    {
        [SerializeField] private BaRecordableSoundEmitter _soundEmitter;
        
        [SerializeField] private AK.Wwise.Event loopRecordablePadSound = null;

        [SerializeField] private AK.Wwise.Event singRecordablePadSound = null;
        [SerializeField] private AK.Wwise.Event fruitRecordablePadSound = null;
        [SerializeField] private AK.Wwise.Event lilypadRecordablePadSound = null;
        [SerializeField] private AK.Wwise.Event sporeRecordablePadSound = null;
        [SerializeField] private AK.Wwise.Event assembleRecordablePadSound = null;
        [SerializeField] private float lfoPeriod = 20.0f;
        
        private int _gridIndex = -1;
        private BaMIDIClock _midiClock;
        
        private bool bIsPlaying = false;
        private Tween _outOfRangeCallback;
        private int _playingID = -1;
        private short _currentlyPlaying = 0;
        private AK.Wwise.Event _curEvent;
        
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
        
        private void PlaybackSound(BaScheduledMIDISequence scheduledMotif = default)
        {
            if (bIsPlaying)
            {
                List<short> chordTones = new List<short>(BaChordManager.Ins.GetCurrentChordTones(1));
                float lfo = Mathf.Sin(((Time.time * (3)) / lfoPeriod) * 2 * Mathf.PI);
                chordTones.Remove(_currentlyPlaying);

                _currentlyPlaying = (chordTones[Random.Range(0, chordTones.Count - 1)]);
                double length = 4.0 - 2.0 * (int)lfo;

                byte vel = (byte)(87 + 20 + 20 * lfo);

                var loopSequence = new BaMIDISequence((short)(_currentlyPlaying-7), length,vel);
                var midiMoment = new BaMIDIMoment(gridIndex: _gridIndex);
                
                _playingID = BaMIDIScheduler.Ins.PostMidiSequence(_soundEmitter.gameObject,_curEvent,loopSequence,midiMoment);
                if (_playingID != BaScheduledMIDISequence.INVALID_ID)
                {
                    BaScheduledMIDISequence scheduledMIDISequence = BaMIDIScheduler.Ins.GetMIDISequence(_playingID);
                    scheduledMIDISequence.OnSequenceFinished += PlaybackSound;
                }
                else
                {
                    _outOfRangeCallback = DOVirtual.DelayedCall(2.0f, () => PlaybackSound());
                }
            }
        }

        private void OnEmitterStop(SoundType soundType)
        {
            if(bIsPlaying)
            {
                bIsPlaying = false;
                BaMIDIScheduler.Ins.StopMIDISequence(_playingID,_midiClock.CalculateNextBeat());
                _midiClock.StopGrid(_gridIndex);
                _outOfRangeCallback.Kill();
            }
        }

        private void OnEmitterStart(SoundType soundType)
        {
            _midiClock = BaMIDIScheduler.Ins.GetMIDIClock();
            _gridIndex = _midiClock.StartGridOnNextBeat(4);

            _curEvent = soundType switch
            {
                SoundType.Assemble => assembleRecordablePadSound,
                SoundType.Collectible01 => sporeRecordablePadSound,
                SoundType.Collectible02 => lilypadRecordablePadSound,
                SoundType.Collectible03 => fruitRecordablePadSound,
                SoundType.Sing => singRecordablePadSound,
                _ => loopRecordablePadSound
            };

            bIsPlaying = true;
            PlaybackSound();
        }

        private void OnDestroy()
        {
            OnEmitterStop(SoundType.Empty);
        }
    }
}
