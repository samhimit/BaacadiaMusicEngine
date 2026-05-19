using DG.Tweening;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace GameLogic.Runtime.Audio.Emitters
{
    public class BaSplineMovementEmitter : MonoBehaviour
    {
        [SerializeField] private SplineContainer splineContainer;
        [SerializeField] private float length = 1.0f;
        [SerializeField] private AK.Wwise.Event akEvent;

        public void PlayEventOnSpline()
        {
            akEvent.Post(gameObject);
            DOTween.To(() => 1f, t =>
            {
                splineContainer.Evaluate(t, out float3 pos, out float3 tangent, out float3 upVector);
                AkUnitySoundEngine.SetObjectPosition(gameObject, pos, Vector3.forward, Vector3.up);
            }, 0f, length).OnComplete(() => akEvent.Stop(gameObject, 500));
        }
    }
}
