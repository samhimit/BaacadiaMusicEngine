using Baacadia.GameLogic.Runtime.Audio.MIDI;
using GameLogic.Runtime.Audio.Emitters.AnimationNotify;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    [CreateAssetMenu(fileName = "PlayFootStepEvent_AN", menuName = "AnimationNotify/PlayFootStepEvent_AN")]
    public class BaPlayFootStepEventOnAnimation : BaPlayAkEventOnAnimation
    {

        [Header("Settings")]
        public float rayDist = 0.05f;

        public bool requireSpeed = true;
        public bool triggerSurfaceReactions = false;

        [Header("Materials Data")]
        public BaMaterialAkSwitch switches;
        public BaMaterialMap materials;

        public override void Play(GameObject gameObject, Animator animator)
        {
            //TEMP FOR SOTG CHECK SPEED BEFORE POSTING
            if (!requireSpeed || animator.GetFloat("Speed") > 0.1f)
            {
                footStepHelper(gameObject.transform);
            }
            else
            {
                //Debug.Log("missing footstep due to speed");
            }
        }

        void footStepHelper(Transform t)
        {
            //If the dist between bottom of foot and raycast is less than max => ground collision
            if (Physics.Raycast(t.position + new Vector3(0.0f,2.1f,0.0f), Vector3.down, out RaycastHit hit, rayDist, materials.groundLayer))
            {
                BaRoomAwareObjHelper roomAwareObjHelper = t.gameObject.GetComponent<BaRoomAwareObjHelper>();
                GameObject akComponent = roomAwareObjHelper != null ? roomAwareObjHelper.BaRoomAwareObj : t.gameObject;
                AK.Wwise.Switch currentSwitch = switches.enumToSwitch[MaterialType.surfaceType_default]; // I mean the default *should* exist

                //Check for material of ground
                Renderer surfaceRenderer = hit.collider.gameObject.GetComponent<Renderer>();
                if (surfaceRenderer != null)
                {   
                    //Grab the specific material
                    Material temp = surfaceRenderer.sharedMaterial;

                    if (materials.materialToEnum.TryGetValue(temp, out var currentType))
                    {
                        //Check for switch
                        if (switches.enumToSwitch.TryGetValue(currentType, out var foundSwitch))
                        {
                            //Switch the surface type
                            currentSwitch = foundSwitch;
                        }
                    }

                    //Debug.Log("Current Material: " + temp);
                }
                else
                {
                    BaSurfaceHelper surfaceHelper = hit.collider.gameObject.GetComponent<BaSurfaceHelper>();
                    if (surfaceHelper != null)
                    {
                        //Check for switch
                        if (switches.enumToSwitch.TryGetValue(surfaceHelper.materialType, out var foundSwitch))
                        {
                            //Switch the surface type
                            currentSwitch = foundSwitch;
                        }

                        if (triggerSurfaceReactions)
                        {
                            surfaceHelper.SurfaceReaction(); // trigger surface reaction
                        }
                    }
                }
                
                
                //Debug.Log("Footstep Switch: " + currentSwitch);
                currentSwitch.SetValue(akComponent);

                //BaRoomAwareObjHelper roomAwareObjHelper = t.gameObject.GetComponent<BaRoomAwareObjHelper>();

                if (usePostOnNextBeat)
                {
                    BaMIDIScheduler.Ins.PostOnNextBeat(akComponent, akEvent, midiMoment: new BaMIDIMoment(fraction: noteFraction));
                }
                else
                {
                    akEvent.Post(akComponent);
                }   
            }
            else
            {
                //Debug.Log("missing footsteps due to raycast");
            }
        }
    }
}

