using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

//Base Class for Animation Notify Scripts

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaAnimNotify : MonoBehaviour
    {
        protected Animator rootAnimator;

        private Dictionary<string, Transform> joints = new Dictionary<string, Transform>();

        public void Start()
        {
            if (this.gameObject.GetComponent<Animator>())
            {
                rootAnimator = this.gameObject.GetComponent<Animator>();
            }
            else
            {
                Debug.Log("No Animator Component for the Animation Notify Script");
            }
        }


        public virtual void Play(AnimationEvent animEvent)
        {
            GameObject rootObj = rootAnimator.gameObject;

            Transform joint = FindJointRecursive(rootObj.transform, animEvent.stringParameter);

            BaPlayAkEventOnAnimation scriptableObject = animEvent.objectReferenceParameter as BaPlayAkEventOnAnimation;
            
            //Play ScriptableObj Event
            if (scriptableObject != null) scriptableObject.Play(joint.gameObject, rootAnimator);
        }

        public Transform FindJointRecursive(Transform root, string jointName)
        {
            //Look Up table
            if (joints.TryGetValue(jointName, out var recursive))
            {
                return recursive;
            }

            if (root.name == jointName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = FindJointRecursive(child, jointName);
                if (found != null)
                {
                    //The first time you find the specific joint, add the AKRoomAware component if it doesn't already exist

                    //Spawn a small child and add the rigid body
                    if (!found.gameObject.GetComponent<BaRoomAwareObjHelper>())
                    {
                        BaRoomAwareObjHelper roomAware = found.gameObject.AddComponent<BaRoomAwareObjHelper>();
                        roomAware.createRoomAwareObj();
                    }

                    //if (found.gameObject.GetComponent<AkRoomAwareObject>() == null)
                    //{
                    //    found.gameObject.AddComponent<AkRoomAwareObject>();
                    //}

                    ////Also add a rigidbody
                    //if(found.gameObject.GetComponent<Rigidbody>()  == null)
                    //{
                    //    found.gameObject.AddComponent<Rigidbody>();
                    //}

                    joints[jointName] = found;
                     return found;
                }
            }

            return null;
        }
    }
}
