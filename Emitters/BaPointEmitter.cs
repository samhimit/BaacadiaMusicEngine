using System;
using Melanchall.DryWetMidi.Core;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaPointEmitter : BaEmitter
    {
        [SerializeField] private AK.Wwise.Event playbackEvent;
        [SerializeField] private int fadeoutTime = 500;
        [SerializeField] private float playbackRange = 15.0f;
        private uint _playingID;
        private SphereCollider _sphereCollider;

        private void Awake()
        {
            bEnableOnStart = false;
            _sphereCollider = gameObject.AddComponent<SphereCollider>();
            Vector3 worldScale = _sphereCollider.transform.lossyScale;
            float scaling = Mathf.Max(Mathf.Abs(worldScale.x), Mathf.Max(Mathf.Abs(worldScale.y), Mathf.Abs(worldScale.z)));
            _sphereCollider.radius = playbackRange / scaling;
            _sphereCollider.excludeLayers = ~(1 << LayerMask.NameToLayer("Player"));
            _sphereCollider.includeLayers = 1<<LayerMask.NameToLayer("Player");
            _sphereCollider.isTrigger = true;
        }

        protected override void StartPlayback()
        {
            base.StartPlayback();
            _playingID = playbackEvent.Post(gameObject);
        }

        protected override void StopPlayback()
        {
            base.StopPlayback();
            if (_playingID != AK.Wwise.BaseType.InvalidId)
            {
                AkUnitySoundEngine.StopPlayingID(_playingID, fadeoutTime);
            }

            _playingID = AK.Wwise.BaseType.InvalidId;
        }

        private void OnTriggerEnter(Collider other)
        {
            if(other.gameObject.CompareTag("Player"))
                SetEmitterEnabled(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if(other.gameObject.CompareTag("Player"))
                SetEmitterEnabled(false);
        }
    }
}
