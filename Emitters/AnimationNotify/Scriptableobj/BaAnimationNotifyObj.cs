using UnityEngine;
using System.Collections.Generic;


namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    // FLAG FOR DELETE
    
    [CreateAssetMenu(fileName = "BaAnimationNotifyObj", menuName = "AnimationNotify/BaAnimationNotifyObj")]
    public class BaAnimationNotifyObj : ScriptableObject
    {
        [SerializeField] protected BaPlayAkEventOnAnimation animEvent;
        [SerializeField] protected string jointName;

        private Animator rootAnimator;
        private Dictionary<string, Transform> joints = new Dictionary<string, Transform>();

        public virtual void Play(GameObject rootObj)
        {

            Transform joint = FindJointRecursive(rootObj.transform);
            rootAnimator = rootObj.GetComponent<Animator>();

            if(rootAnimator == null)
            {
                Debug.Log("No root animator found for animation notify event.");
                return;
            }

            if (joint == null)
            {
                Debug.Log(rootObj);
                Debug.Log("Joint name does not exist");
                return;
            }
            //Debug.Log("Play Animation Notify on " +  jointName);

            //Play ScriptableObj Event
            animEvent.Play(joint.gameObject, rootAnimator);
        } 

        public Transform FindJointRecursive(Transform root)
        {
            //Look Up table
            if (joints.ContainsKey(jointName))
            {
                return joints[jointName];
            }

            if (root.name == jointName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = FindJointRecursive(child);
                if (found != null)
                {
                    joints[jointName] = found;
                    return found;
                }
            }

            return null;
        }
    }
}
