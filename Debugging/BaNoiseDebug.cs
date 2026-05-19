using System;
using Baacadia.GameLogic.Runtime.Effects;
using UnityEngine;

// DEFUNCT

namespace Baacadia.GameLogic.Runtime.Audio.Debugging
{
    public class BaNoiseDebug : MonoBehaviour
    {
        [SerializeField] private SphereCollider _sphere;
        [SerializeField] private SphereCollider _innerSphere;
        [SerializeField] private Podium noiseQuellManager;

        private float _quellPercentage = 1.0f;

        private void OnEnable()
        {
            if (noiseQuellManager != null)
            {
                noiseQuellManager.onQuellComplete += DisableNoiseTracking;
                noiseQuellManager.onQuellProgress += UpdateQuellPercentage;
            }
        }

        private void OnDisable()
        {
            if (noiseQuellManager != null)
            {
                noiseQuellManager.onQuellComplete -= DisableNoiseTracking;
                noiseQuellManager.onQuellProgress -= UpdateQuellPercentage;
            }
        }

        private void DisableNoiseTracking()
        {
            NoiseEffectManager.RemoveNoiseValue(gameObject);
            this.enabled = false;
        }

        private void UpdateQuellPercentage(float newPercent)
        {
            _quellPercentage = 1.0f - newPercent;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerControllerKCC>())
            {
                UpdateNoise(other.transform.position);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<PlayerControllerKCC>())
            {
                NoiseEffectManager.RemoveNoiseValue(gameObject);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.GetComponent<PlayerControllerKCC>())
            {
                UpdateNoise(other.transform.position);
            }
        }

        private void UpdateNoise(Vector3 otherPosition)
        {
            float dist = Vector3.Distance(_sphere.transform.position, otherPosition);
            float trueRadius = (_sphere.radius * _sphere.transform.lossyScale.x);
            float trueInnerRadius = (_innerSphere.radius * _innerSphere.transform.lossyScale.x);
            float scale = Math.Clamp(100.0f - (100.0f * (dist-trueInnerRadius) / trueRadius),0.0f,100.0f);
            NoiseEffectManager.UpdateNoiseValue(gameObject,scale * _quellPercentage);
        }
    }
}
