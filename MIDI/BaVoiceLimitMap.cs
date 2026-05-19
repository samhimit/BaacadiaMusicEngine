using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Event = AK.Wwise.Event;

namespace GameLogic.Runtime.Audio.MIDI
{
    [CreateAssetMenu(fileName = "VoiceLimitMap", menuName = "BaAudio/VoiceLimitMap")] 
    public class BaVoiceLimitMap : ScriptableObject
    {
        [SerializeField]private List<BaVoiceLimit> voiceLimitList = new List<BaVoiceLimit>();
        [SerializeField] public int defaultMaxVoicePerEvent = 4;
        [SerializeField] public float maxPlaybackDistance = 120.0f;
        private readonly Dictionary<uint, BaVoiceLimit> _voiceLimits = new Dictionary<uint,BaVoiceLimit>();

        public int GetVoiceLimit(AK.Wwise.Event akEvent)
        {
            if (_voiceLimits.Count == 0)
            {
                foreach (var limit in voiceLimitList)
                {
                    _voiceLimits.TryAdd(limit.akEvent.Id, limit);
                }
            }

            if (_voiceLimits.TryGetValue(akEvent.Id, out var voiceLimit))
            {
                if (voiceLimit.voiceLimit > 0)
                    return voiceLimit.voiceLimit;
            }

            return defaultMaxVoicePerEvent;
        }

        public float GetDistanceLimit(AK.Wwise.Event akEvent)
        {
            if (_voiceLimits.Count == 0)
            {
                foreach (var limit in voiceLimitList)
                {
                    _voiceLimits.TryAdd(limit.akEvent.Id, limit);
                }
            }

            if (_voiceLimits.TryGetValue(akEvent.Id, out var voiceLimit))
            {
                if (voiceLimit.maxPlaybackDistance > 0.0f)
                    return voiceLimit.maxPlaybackDistance;
            }

            return maxPlaybackDistance;
        }
    }

    [Serializable]
    public class BaVoiceLimit 
    {
        public AK.Wwise.Event akEvent;
        public int voiceLimit = -1;
        public float maxPlaybackDistance = -1.0f;
    }
}
