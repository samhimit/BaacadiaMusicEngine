using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaBasicPhysicsObject : MonoBehaviour
    {
        //public AK.Wwise.Bank gameplayBank;

        //Events
        [Header("Wwise Events")]
        public AK.Wwise.Event playRollEvent;
        public AK.Wwise.Event stopRollEvent;
        public AK.Wwise.Event playImpactEvent;

        //RTPC
        [Header("Wwise RTPC")]
        public AK.Wwise.RTPC rollSpeedRTPC;
        public AK.Wwise.RTPC impactSpeedRTPC;

        [Header("Settings")]
        [SerializeField] float minRollVelocity = 0.2f;
        [SerializeField] float impactVelocityThreshold = 0.5f;
        [SerializeField] float impactCooldown = 0.1f;

        [Tooltip("layer to ignore for impact sound")]
        [SerializeField] string ignoreLayer = "none";

        private Rigidbody rb;
        private bool isRolling = false;
        private float lastImpactTime = -1f;

        void Start()
        {
            //For soundbank load error
            //gameplayBank.Load();

            rb = GetComponent<Rigidbody>();
  
        }
        /*
        void Update()
        {
            float speed = rb.linearVelocity.magnitude;
            float normalizedSpeed = Mathf.Clamp01(speed / 10f);

            rollSpeedRTPC.SetValue(gameObject, normalizedSpeed);

            if (normalizedSpeed > minRollVelocity && !isRolling)
            {
                isRolling = true;
                playRollEvent.Post(gameObject);
            }
            else if (normalizedSpeed <= minRollVelocity && isRolling)
            {
                //Stop looping SFX when velocity is under threshhold
                isRolling = false;
                stopRollEvent.Post(gameObject);
            }
        }
        */

        private void OnCollisionEnter(Collision collision)
        {
            float impactSpeed = collision.relativeVelocity.magnitude;
            float impactSpeedNormalized = Mathf.Clamp01(impactSpeed / 10f);
            

            if (impactSpeedNormalized > impactVelocityThreshold && Time.time - lastImpactTime > impactCooldown && collision.gameObject.layer != LayerMask.NameToLayer(ignoreLayer))
            {
                impactSpeedRTPC.SetValue(gameObject, impactSpeedNormalized);
                playImpactEvent.Post(gameObject);
                lastImpactTime = Time.time;
            }
        }
    }
}
