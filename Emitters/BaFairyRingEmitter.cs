using System;
using Baacadia.GameLogic.Runtime;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaFairyRingEmitter : MonoBehaviour
    {
        [SerializeField] private FairyRing fairyRing;
        [SerializeField] private AK.Wwise.Event addedEvent;
        [SerializeField] private AK.Wwise.Event lostEvent;

        private void OnEnable()
        {
            fairyRing.onSheepEntered += OnSheepCountAdded;
            fairyRing.onSheepExited += OnSheepCountLost;
        }

        private void OnDisable()
        {
            fairyRing.onSheepEntered -= OnSheepCountAdded;
            fairyRing.onSheepExited -= OnSheepCountLost;
        }

        private void OnSheepCountAdded(bool bLastSheep)
        {
            addedEvent.Post(gameObject);
        }
        
        private void OnSheepCountLost(bool bWasFull)
        {
            lostEvent.Post(gameObject);
        }
    }
}
