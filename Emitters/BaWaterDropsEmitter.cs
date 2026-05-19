using System;
using System.Collections.Generic;
using AK.Wwise;
using Baacadia.GameLogic.Runtime;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaWaterDropsEmitter : MonoBehaviour
    {
        [SerializeField] private AK.Wwise.Event waterDropsEvent;
        [SerializeField] private AK.Wwise.Event waterSplashEvent;
        [SerializeField] private AK.Wwise.RTPC velocity;
        private Collider _col;
        private List<GameObject> _dropSounds = new List<GameObject>();

        private void Start()
        {
            _col = GetComponent<Collider>();
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger && other.includeLayers != 1 << LayerMask.NameToLayer("Water")) return;
            if (!other.isTrigger && !(other.CompareTag("Player") || other.CompareTag("Sheep"))) return;

            float vel = 1.0f;
            KccBase kcc = other.gameObject.GetComponent<KccBase>();
            SheepControllerAIKCC sheepKcc = other.gameObject.GetComponent<SheepControllerAIKCC>();
            if (kcc != null)
            {
                if (kcc.Velocity.y < 0)
                {
                    vel = Mathf.Clamp01(Mathf.Abs(kcc.Velocity.y) / 6.0f ) * 4.0f + 1.0f;
                }
            }
            else if (sheepKcc != null)
            {
                if (sheepKcc._groundYVelocity < 0)
                {
                    vel = Mathf.Clamp01(Mathf.Abs(sheepKcc._groundYVelocity) / 6.0f ) * 4.0f + 1.0f;
                }
            }
            
            Vector3 pos = _col.ClosestPoint(other.transform.position);
            GameObject o = new GameObject("WaterSplash", typeof(AkGameObj));
            o.transform.parent = gameObject.transform;
            o.transform.position = pos;
            velocity.SetValue(o,vel);
            waterSplashEvent.Post(o,(uint)AkCallbackType.AK_EndOfEvent, DropsCallback);
            _dropSounds.Add(o);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.isTrigger && other.includeLayers != 1 << LayerMask.NameToLayer("Water")) return;
            if (!other.isTrigger && !(other.CompareTag("Player") || other.CompareTag("Sheep"))) return;
            
            Vector3 pos = _col.ClosestPoint(other.transform.position);
            GameObject o = new GameObject("WaterDrips", typeof(AkGameObj));
            o.transform.parent = gameObject.transform;
            o.transform.position = pos;
            waterDropsEvent.Post(o,(uint)AkCallbackType.AK_EndOfEvent, DropsCallback);
            _dropSounds.Add(o);
        }
        
        private void DropsCallback(object in_cookie, AkCallbackType in_type, AkCallbackInfo in_info)
        {
            if (in_type == AkCallbackType.AK_EndOfEvent)
            {
                _dropSounds.RemoveAll((o) =>
                {
                    bool b = AkUnitySoundEngine.GetAkGameObjectID(o) == in_info.gameObjID;
                    if (b)
                    {
                        Destroy(o);
                    }

                    return b;
                });
            }
        }
    }
}
