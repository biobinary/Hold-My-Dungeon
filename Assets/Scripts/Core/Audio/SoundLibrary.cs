using UnityEngine;

[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Audio/Sound Library")]
public class SoundLibrary : ScriptableObject {

	[System.Serializable]
	public class SoundEntry {
		public string id;
		public AudioClip[] clips;
		[Range(0f, 1f)] public float volume = 1f;
		[Range(-3f, 3f)] public float pitchMin = 1f;
		[Range(-3f, 3f)] public float pitchMax = 1f;
		public bool spatial = false;
		[Range(1f, 500f)] public float maxDistance = 20f;
	}

	public SoundEntry[] sounds;

	public SoundEntry Get(string id) {

		if (sounds == null)
			return null;

		if (string.IsNullOrWhiteSpace(id))
			return null;

		for (int index = sounds.Length - 1; index >= 0; index--) {
			var entry = sounds[index];
			if (entry == null)
				continue;

			if (entry.id == id)
				return entry;
		}

		return null;

	}

}
