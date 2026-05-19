using Baacadia.GameLogic.Runtime.Audio.MIDI;
using UnityEngine;

//Scriptable Object Wrapper for arbitrary AKevent

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    [CreateAssetMenu(fileName = "PlayAkEventOnAnimation", menuName = "AnimationNotify/PlayAkEventOnAnimation")]
    public class BaPlayAkEventOnAnimation : ScriptableObject
    {
        public AK.Wwise.Event akEvent;
        public float triggerChance = 1.0f;

        [Header("MIDI Scheduler Parameters")]
        public bool usePostOnNextBeat = false;
        public ulong noteFraction = 4;

        // TEMP FOR SOTG REQUIRE ANIMATOR PASS THROUGH
        public virtual void Play(GameObject gameObject, Animator animator)
        {
            if (Random.Range(0.0f, 1.0f) > triggerChance)
                return;

            BaRoomAwareObjHelper roomAwareObjHelper = gameObject.GetComponent<BaRoomAwareObjHelper>();
            GameObject akComponent = roomAwareObjHelper != null ? roomAwareObjHelper.BaRoomAwareObj : gameObject;
            
            if (usePostOnNextBeat)
            {
                BaMIDIScheduler.Ins.PostOnNextBeat(akComponent, akEvent, midiMoment: new BaMIDIMoment(fraction: noteFraction));
            }
            else
            {
                akEvent.Post(akComponent);
            } 
        }

    }
}

