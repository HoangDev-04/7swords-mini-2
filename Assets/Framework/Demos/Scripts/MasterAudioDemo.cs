using System.Collections;
using DarkTonic.MasterAudio;
using UnityEngine;

namespace Framework.Presentation.Demos
{
	/// <summary>
	/// Demo Master Audio: tạo sound groups lúc runtime (CreateSoundGroup + CreateGroupVariationFromClip)
	/// và phát qua PlaySoundAndForget. Cần MasterAudio.prefab trong scene.
	/// </summary>
	public class MasterAudioDemo : MonoBehaviour
	{
		public AudioClip clickClip;
		public AudioClip confirmClip;

		private IEnumerator Start()
		{
			Canvas canvas = DemoUiKit.EnsureCanvas("DemoUI");
			DemoUiKit.CreateButton(canvas.transform, "Play Click", new Vector2(-280f, 0f), PlayClick);
			DemoUiKit.CreateButton(canvas.transform, "Play Confirm", new Vector2(0f, 0f), PlayConfirm);
			DemoUiKit.CreateButton(canvas.transform, "Play Error (low pitch)", new Vector2(280f, 0f), PlayError);
			DemoUiKit.CreateText(canvas.transform, "Master Audio: runtime groups + PlaySoundAndForget", new Vector2(0f, 300f), new Vector2(800f, 40f));

			while (!MasterAudio.SoundsReady)
				yield return null;

			CreateGroup("SFX_Click", clickClip, 1f, 1f);
			CreateGroup("SFX_Confirm", confirmClip, 1f, 1.2f);
			CreateGroup("SFX_Error", clickClip, 0.7f, 0.5f);
		}

		private static void CreateGroup(string groupName, AudioClip clip, float volume, float pitch)
		{
			if (clip == null)
			{
				Debug.LogWarning($"[MasterAudioDemo] clip trống cho group '{groupName}'.");
				return;
			}

			var holder = new GameObject(groupName);
			var group = holder.AddComponent<DynamicSoundGroup>();
			group.name = groupName;
			MasterAudio.CreateSoundGroup(group, null);
			MasterAudio.CreateGroupVariationFromClip(groupName, clip, "var1", volume, pitch);
		}

		public void PlayClick() => MasterAudio.PlaySoundAndForget("SFX_Click");
		public void PlayConfirm() => MasterAudio.PlaySoundAndForget("SFX_Confirm");
		public void PlayError() => MasterAudio.PlaySoundAndForget("SFX_Error");
	}
}
