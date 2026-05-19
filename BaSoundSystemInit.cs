using UnityEngine;
namespace Baacadia.GameLogic.Runtime.Audio
{
    //Simple Initializer class that lives on SoundSystem GameObject
    public class BaSoundSystemInit : MonoBehaviour
    {
        private void Awake()
        {
            ListenerProbeInit();
        }


        private void ListenerProbeInit()
        {
            //Find camera and distancelistenerprobe componenet
            Camera camera = Camera.main;

            if (camera == null)
            {
                Debug.Log("Camera not found in scene. Could not init listener probe.");
                return;
            }

            AkListenerDistanceProbe listener = camera.GetComponent<AkListenerDistanceProbe>();
            if (listener == null)
            {
                Debug.Log("Camera does not have listener component script.Could not init listener probe.");
                return;
            }

            //Find the player
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.Log("No player object in scene.Could not init listener probe.");
                return;
            }

            AkGameObj akObj = player.GetComponent<AkGameObj>();
            if (akObj == null)
            {
                Debug.Log("Player is not a akGameObj. Could not init listener probe.");
            }

            listener.distanceProbe = akObj;
        }
    }
}

