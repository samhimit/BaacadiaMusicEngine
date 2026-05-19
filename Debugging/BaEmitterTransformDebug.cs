using System.Collections;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.Mimicry;
using UnityEngine;
using UnityEngine.Serialization;

namespace Baacadia.GameLogic.Runtime.Audio.Debugging
{
    public class BaEmitterTransformDebug : MonoBehaviour
    {
        [SerializeField] private float emitTime = 10.0f;
        [SerializeField] private BaAudibleSoundType soundType = BaAudibleSoundType.Assemble;
        
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            StartCoroutine(PlaySound());
        }

        private IEnumerator PlaySound()
        {
            while (true)
            {
                yield return new WaitForSeconds(emitTime);
                var definition = BaMimicrySystem.Ins.GetMotifDefinition(soundType);
                var seq = definition.GetStartSequence(0);
                var akEvent = BaMimicrySystem.Ins.GetAkEvent(soundType);

                var transform = new BaMIDIFragmentTransformation();
                transform.chance = 1.00f;
                transform.noteChance = 0.75f;
                transform.Transform(ref seq, new BaMIDISequence());
                
                BaMIDIScheduler.Ins.PostMidiSequence(gameObject,akEvent,seq);
            }
        }
    }
}
