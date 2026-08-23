using Unity.Cinemachine;
using UnityEngine;

namespace Code.Presentation.Camera
{
    public sealed class LockCameraY : CinemachineExtension
    {
        private float _lockedY;
        private bool _initialized;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize) return;
            if (!_initialized)
            {
                _lockedY = state.RawPosition.y;
                _initialized = true;
            }
            var pos = state.RawPosition;
            pos.y = _lockedY;
            state.RawPosition = pos;
        }
    }
}
