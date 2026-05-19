using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace Baacadia.GameLogic.Runtime.Audio.Debugging
{
    public class BaEmitterDebug : MonoBehaviour
    {
        [SerializeField] private float emitTimeMax = 10.0f;
        [SerializeField] private float emitTimeMin = 5.0f;
        [SerializeField] private SoundType soundType = SoundType.Assemble;
        [SerializeField] private BaRecordableSoundEmitter soundEmitter;
        
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            StartCoroutine(PlaySound());
        }

        private IEnumerator PlaySound()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(emitTimeMin, emitTimeMax));
                soundEmitter.StartEmittingSound(soundType);
                yield return new WaitForSeconds(1.0f); // TODO: make this unhardcoded again
                soundEmitter.StopEmittingSound();
            }
        }
    }
}
