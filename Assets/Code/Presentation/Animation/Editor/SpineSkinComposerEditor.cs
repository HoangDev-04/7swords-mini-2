using System.Collections.Generic;
using System.Linq;
using Code.Presentation.Animation;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace Code.Presentation.Animation.Editor
{
    [CustomEditor(typeof(SpineSkinComposer))]
    public sealed class SpineSkinComposerEditor : UnityEditor.Editor
    {
        private SerializedProperty _categories;
        private SerializedProperty _selectedSkins;
        private Dictionary<string, List<string>> _groupedSkins;
        private string[] _categoryNames;

        private void OnEnable()
        {
            _categories = serializedObject.FindProperty("_categories");
            _selectedSkins = serializedObject.FindProperty("_selectedSkins");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var skeletonAnim = ((SpineSkinComposer)target).GetComponent<SkeletonAnimation>();
            if (skeletonAnim == null)
            {
                EditorGUILayout.HelpBox("Missing SkeletonAnimation component.", MessageType.Warning);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            RefreshSkinGroups(skeletonAnim);

            if (_groupedSkins == null || _groupedSkins.Count == 0)
            {
                EditorGUILayout.HelpBox("No skins found in SkeletonDataAsset.", MessageType.Info);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            SyncCategories();

            foreach (var category in _categoryNames)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(category, EditorStyles.boldLabel);

                var skinsInCategory = _groupedSkins[category];
                int index = FindCategoryIndex(category);

                if (index >= 0 && index < _selectedSkins.arraySize)
                {
                    var currentSkin = _selectedSkins.GetArrayElementAtIndex(index).stringValue;
                    var options = new List<string> { "(none)" };
                    options.AddRange(skinsInCategory);

                    int selectedIndex = options.IndexOf(currentSkin);
                    if (selectedIndex < 0) selectedIndex = 0;

                    selectedIndex = EditorGUILayout.Popup("Skin", selectedIndex, options.ToArray());
                    _selectedSkins.GetArrayElementAtIndex(index).stringValue =
                        selectedIndex == 0 ? "" : options[selectedIndex];
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Apply Skins"))
            {
                ((SpineSkinComposer)target).Apply();
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void RefreshSkinGroups(SkeletonAnimation skeletonAnim)
        {
            if (skeletonAnim.Skeleton == null) return;
            var data = skeletonAnim.Skeleton.Data;
            if (data == null) return;

            _groupedSkins = new Dictionary<string, List<string>>();
            foreach (var skin in data.Skins)
            {
                if (skin == data.DefaultSkin) continue;
                var name = skin.Name;
                var slashIdx = name.IndexOf('/');
                var category = slashIdx > 0 ? name.Substring(0, slashIdx) : "Other";
                if (!_groupedSkins.ContainsKey(category))
                    _groupedSkins[category] = new List<string>();
                _groupedSkins[category].Add(name);
            }

            _categoryNames = _groupedSkins.Keys.OrderBy(k => k).ToArray();
        }

        private void SyncCategories()
        {
            while (_categories.arraySize < _categoryNames.Length)
            {
                _categories.InsertArrayElementAtIndex(_categories.arraySize);
                _selectedSkins.InsertArrayElementAtIndex(_selectedSkins.arraySize);
            }

            while (_categories.arraySize > _categoryNames.Length)
            {
                _categories.DeleteArrayElementAtIndex(_categories.arraySize - 1);
                _selectedSkins.DeleteArrayElementAtIndex(_selectedSkins.arraySize - 1);
            }

            for (int i = 0; i < _categoryNames.Length; i++)
            {
                _categories.GetArrayElementAtIndex(i).stringValue = _categoryNames[i];
            }
        }

        private int FindCategoryIndex(string category)
        {
            for (int i = 0; i < _categories.arraySize; i++)
            {
                if (_categories.GetArrayElementAtIndex(i).stringValue == category)
                    return i;
            }
            return -1;
        }
    }
}
