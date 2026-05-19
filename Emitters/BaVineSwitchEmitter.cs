using System;
using Baacadia.GameLogic.Runtime;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaVineSwitchEmitter : MonoBehaviour
    {
        [SerializeField] private VineBridgeSwitch bridgeSwitch;

        private void OnEnable()
        {
            bridgeSwitch.onVineMovingStateChanged += OnMoveStateChanged;
        }

        private void OnDisable()
        {
            bridgeSwitch.onVineMovingStateChanged -= OnMoveStateChanged;
        }

        private void OnMoveStateChanged(GameObject movingObject, bool moveState)
        {
            if (moveState)
            {
                foreach (var emitter in movingObject.GetComponentsInChildren<BaSplineMovementEmitter>())
                {
                    emitter.PlayEventOnSpline();
                }

                BaMimicrySystem.Ins.PostRecordableSoundMotif(gameObject, BaAudibleSoundType.VineResponse,
                    new BaMIDIMoment(fraction: 2), 0.0);
            }
        }
    }
}
