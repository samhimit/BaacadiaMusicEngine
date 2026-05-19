using System.Collections;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaLoopingEmitter : MonoBehaviour
    {
        [SerializeField] private BaAudibleSoundType soundType;
        [SerializeField] private float delayBetweenSounds = 6.0f;
        [SerializeField] private float lfoPeriod = 60.0f;
        
        private Coroutine loopingSoundCoroutine = null;
        private int singIndex = 0;

        private int _playingID = -1;
    
    
        void Start()
        {
            loopingSoundCoroutine = StartCoroutine(LoopSoundCoroutine());
        }

        private IEnumerator LoopSoundCoroutine()
        {
            while (true)
            {
                var singMotif = BaMimicrySystem.Ins.GetMotifDefinition(BaAudibleSoundType.Sing).GetStartSequence(1);
                short startingDegree = (short)(singMotif.Events[singIndex].ScaleDegree);

                singIndex = (singIndex + 1) % singMotif.Events.Length;
                //_playingID = BaMIDIScheduler.Ins.PostMidiSequence(gameObject,playbackStartSound,new BaMIDISequence((short)(startingDegree-7),2.0));
                _playingID = BaMimicrySystem.Ins.PostRecordableSoundMotif(gameObject, soundType, new BaMIDISequence(-7,2.0), new BaMIDIMoment() , 0.0);

                float lfo = Mathf.Sin((Time.time / lfoPeriod) * 2 * Mathf.PI);
                
                yield return new WaitForSeconds(delayBetweenSounds + lfo * delayBetweenSounds * 0.5f);
            }
        }
    }
}
