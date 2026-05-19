using System;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaPlayerWalkingTempoController : MonoBehaviour
    {
        [SerializeField] private PlayerControllerKCC _playerController;
        [SerializeField] private float tempoOffset = 10;
        [SerializeField] private double transitionTime = 4.0;
        private float lastTempo = 0.0f;
        private BaMIDIClock _midiClock;
        private void OnEnable()
        {
            _playerController.OnPlayerSpeedUpdate += UpdateTempo;
            
        }

        private void OnDisable()
        {
            _playerController.OnPlayerSpeedUpdate -= UpdateTempo;
        }

        private void Start()
        {
            _midiClock = BaMIDIScheduler.Ins.GetMIDIClock();
        }

        private void UpdateTempo(float f)
        {
            if (Math.Abs(lastTempo - f) > 0.01f)
            {
                if (f > 0.0f)
                {
                    _midiClock.AddTempoChange(_midiClock.GetStartingTempo()+tempoOffset,transitionTime);
                }
                else
                {
                    _midiClock.AddTempoChange(_midiClock.GetStartingTempo(),transitionTime);
                }
            }

            lastTempo = f;
        }
    }
}
