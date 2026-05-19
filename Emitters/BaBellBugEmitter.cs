using System;
using System.Collections;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using DG.Tweening;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaBellBugEmitter : MonoBehaviour
    {
        [SerializeField] private float importance = 100.0f;

        private int _playingID = -1;
        private bool bIsPlaying = false;
        private Tween _outOfRangeCallback;
        private BaAudibleSoundType _soundType;
        private bool bFirstSound;
        
        private void Start()
        {
            AkUnitySoundEngine.SetRTPCValue("RTPC_recordableImportance", importance, gameObject);
            OnEmitterStart(BaAudibleSoundType.BellBug);
        }

        private void PlaybackSound(BaScheduledMIDISequence scheduledMotif = default)
        {
            if (bIsPlaying)
            {
                _playingID =
                    bFirstSound ? BaMimicrySystem.Ins.PostRecordableSoundMotif(gameObject,
                        _soundType, new BaMIDIMoment(fraction:2),0.0) : BaMimicrySystem.Ins.PostRecordableSoundMotif(gameObject,
                        _soundType, new BaMIDIMoment(fraction:2));
                if (_playingID != BaScheduledMIDISequence.INVALID_ID)
                {
                    bFirstSound = false;
                    BaScheduledMIDISequence scheduledMIDISequence = BaMIDIScheduler.Ins.GetMIDISequence(_playingID);
                    scheduledMIDISequence.OnSequenceFinished += PlaybackSound;
                }
                else
                {
                    _outOfRangeCallback = DOVirtual.DelayedCall(2.0f, () => PlaybackSound());
                }
            }
        }
        
        public void OnEmitterStart(BaAudibleSoundType soundType)
        {
            _soundType = soundType;
            bIsPlaying = true;
            bFirstSound = true;
            PlaybackSound();
        }

        public void OnEmitterStop(BaAudibleSoundType soundType)
        {
            if (bIsPlaying)
            {
                bIsPlaying = false;
                BaMIDIScheduler.Ins.StopMIDISequence(_playingID);
                _outOfRangeCallback.Kill();
            }
        }

        private void OnDestroy()
        {
            OnEmitterStop(_soundType);
        }
    }
}
