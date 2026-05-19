using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    //Temporary Test Script to Debug the Emitter start and stop playback

    public class BaEmitterTest : MonoBehaviour
    {
        public BaEmitter emitter;

        private bool emitterSwitch = true;

        // Update is called once per frame
        void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.F))
            {
                emitter.SetEmitterEnabled(emitterSwitch);
                Debug.Log("Changing emitter activation: " + emitterSwitch);

                emitterSwitch = !emitterSwitch;
            }
        }
    }
}
