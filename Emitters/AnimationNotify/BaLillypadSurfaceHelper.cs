using DG.Tweening;
using UnityEngine;

namespace GameLogic.Runtime.Audio.Emitters.AnimationNotify
{
    public class BaLillypadSurfaceHelper : BaSurfaceHelper
    {
        [SerializeField] private BaLillypadEmitter lillypadEmitter;
        [SerializeField] private Lillypad lillypad;
        [SerializeField] private float cooldown = 0.5f;
        private bool _onCooldown = false;
        private Tween _cooldown;
        public override void SurfaceReaction()
        {
            if (!_onCooldown)
            {
                lillypadEmitter.TriggerLillypad(lillypad);
                _onCooldown = true;
                _cooldown.Kill();
                _cooldown = DOVirtual.DelayedCall(cooldown, () => _onCooldown = false);
            }
        }
    }
}
