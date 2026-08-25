using Code.Application;
using Spine.Unity;
using UnityEngine;

namespace Code.Presentation.Animation
{
    public enum AnimState { Idle, Run, Jump, Die }

    public sealed class SpineAnimator : MonoBehaviour
    {
        public static AnimState ResolveState(bool grounded) => grounded ? AnimState.Run : AnimState.Jump;

        [SerializeField] private string _idleClip = Constants.ANIM_IDLE;
        [SerializeField] private string _runClip = Constants.ANIM_RUN;
        [SerializeField] private string _jumpClip = Constants.ANIM_JUMP;
        [SerializeField] private string _dieClip = Constants.ANIM_DIE;

        private SkeletonAnimation? _skeleton;
        private AnimState _current = AnimState.Idle;

        private void Awake() => _skeleton = GetComponent<SkeletonAnimation>();

        private void OnEnable()
        {
            _current = AnimState.Idle;
            if (_skeleton != null && _skeleton.AnimationState != null)
            {
                _skeleton.AnimationState.SetAnimation(0, _idleClip, true);
            }
        }

        public void SetState(AnimState state)
        {
            if (state == _current || _skeleton == null) return;
            _current = state;
            var clip = state switch
            {
                AnimState.Run => _runClip,
                AnimState.Jump => _jumpClip,
                AnimState.Die => _dieClip,
                _ => _idleClip
            };
            var loop = state is AnimState.Idle or AnimState.Run;
            _skeleton.AnimationState.SetAnimation(0, clip, loop);
        }
    }
}
