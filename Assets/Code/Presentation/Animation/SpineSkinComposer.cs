using System.Collections.Generic;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace Code.Presentation.Animation
{
    [RequireComponent(typeof(SkeletonAnimation))]
    public sealed class SpineSkinComposer : MonoBehaviour
    {
        [SerializeField] private List<string> _categories = new List<string>();
        [SerializeField] private List<string> _selectedSkins = new List<string>();

        private SkeletonAnimation _skeleton;

        private void Awake()
        {
            _skeleton = GetComponent<SkeletonAnimation>();
            Apply();
        }

        [Button("Apply Skins")]
        public void Apply()
        {
            if (_skeleton == null)
                _skeleton = GetComponent<SkeletonAnimation>();
            if (_skeleton == null) return;
            if (!_skeleton.valid)
                _skeleton.Initialize(false);

            var data = _skeleton.Skeleton.Data;
            var mixed = new Skin("runtime-mix");
            if (data.DefaultSkin != null)
                mixed.AddSkin(data.DefaultSkin);

            for (int i = 0; i < _selectedSkins.Count; i++)
            {
                var skinName = _selectedSkins[i];
                if (string.IsNullOrEmpty(skinName)) continue;
                var skin = data.FindSkin(skinName);
                if (skin != null)
                    mixed.AddSkin(skin);
            }

            _skeleton.Skeleton.SetSkin(mixed);
            _skeleton.Skeleton.SetSlotsToSetupPose();
        }
    }
}
