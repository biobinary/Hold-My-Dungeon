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

	private System.Collections.Generic.Dictionary<string, SoundEntry> _map;

	public SoundEntry Get(string id) {

		if (_map == null) {
			_map = new();
			if (sounds == null) {
				return null;
			}

			foreach (var s in sounds) {
				if (s == null || string.IsNullOrWhiteSpace(s.id)) {
					continue;
				}

				_map[s.id] = s;
			}
		}

		_map.TryGetValue(id, out var entry);
		return entry;

	}

}
