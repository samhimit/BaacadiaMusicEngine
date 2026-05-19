using Baacadia.GameLogic.Runtime.Audio.MIDI;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaMusicChangeVolume : MonoBehaviour
    {
        [SerializeField] private float targetTempo = 60.0f;
        [SerializeField] private int chordChange = 1;
        [SerializeField] private double tempoTransitionTime = 8.0;
        [SerializeField] private bool pauseChordChanges = true;
        [SerializeField] private int sequenceIndex = 1;
        private static int _sequenceLocation = 0;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                BaMIDIScheduler.Ins.GetMIDIClock().AddTempoChange(targetTempo,tempoTransitionTime);
                BaChordManager.Ins.SetChordWandering(!pauseChordChanges);
                if (chordChange != 0)
                {
                    BaChordManager.Ins.MoveToNextPentatonicChord(sequenceIndex > _sequenceLocation
                        ? -chordChange
                        : chordChange);
                }

                _sequenceLocation = sequenceIndex;
            }
        }
    }
}
