using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    // FLAG THIS FOR DELETE
    
    public class BaAnimNotifyReciever : MonoBehaviour
    {
        public void PlayEvent(BaAnimationNotifyObj eventData)
        {

            if (eventData == null)
                return;

            eventData.Play(gameObject);
        }
    }
}

