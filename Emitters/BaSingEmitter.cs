using System;
using Baacadia.GameLogic.Runtime;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using DG.Tweening;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaSingEmitter : MonoBehaviour
    {
        [SerializeField] private BaRecordableSoundEmitter _soundEmitter;
        [SerializeField] private AK.Wwise.Switch _singVoiceSwitch;
        [SerializeField] private SingVoiceType voiceType = SingVoiceType.Chords;
        private bool bIsPlaying = false;
        private int _playingID;
        private Tween _outOfRangeCallback;
        private void OnEnable()
        {
            if (_soundEmitter != null)
            {
                _soundEmitter.OnEmitterStop += OnEmitterStop;
                _soundEmitter.OnEmitterPlay += OnEmitterStart;
            }

            if (_singVoiceSwitch != null)
            {
                _singVoiceSwitch.SetValue(gameObject);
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

        public void OnEmitterStart(SoundType s)
        {
            if (s == SoundType.Sing)
            {
                bIsPlaying = true;
                PlaybackSound();
            }
        }

        private void PlaybackSound(BaScheduledMIDISequence scheduledMotif = default)
        {
            if (bIsPlaying)
            {
                _playingID = BaSingManager.Ins.StartPlayingOnGameObject(gameObject, voiceType);
                if (_playingID != BaScheduledMIDISequence.INVALID_ID)
                {
                    BaScheduledMIDISequence scheduledMIDISequence = BaMIDIScheduler.Ins.GetMIDISequence(_playingID);
                    scheduledMIDISequence.OnSequenceFinished += PlaybackSound;
                }
                else
                {
                    DOVirtual.DelayedCall(2.0f, () => PlaybackSound());
                }
            }
        }

        public void OnEmitterStop(SoundType s)
        {
            if (bIsPlaying)
            {
                bIsPlaying = false;
                BaMIDIScheduler.Ins.StopMIDISequence(gameObject,BaMimicrySystem.Ins.GetAkEvent(BaAudibleSoundType.Sing));
                _outOfRangeCallback.Kill();
            }
        }

        private void OnDestroy()
        {
            OnEmitterStop(SoundType.Sing);
        }
    }
}
