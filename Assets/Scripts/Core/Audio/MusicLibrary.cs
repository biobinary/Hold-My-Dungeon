using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MusicLibrary", menuName = "Audio/Music Library")]
public sealed class MusicLibrary : ScriptableObject {

	[Serializable]
	public sealed class Track {
		public string id;
		public AudioClip clip;
		[Range(0f, 1f)] public float volume = 1f;
		public bool loop = true;
	}

	[SerializeField] private List<Track> m_tracks = new();

	public Track Get(string id) {
		
		if (string.IsNullOrWhiteSpace(id))
			return null;

		foreach (Track track in m_tracks) {
			if (track != null && string.Equals(track.id, id, StringComparison.Ordinal))
				return track;
		}

		return null;

	}

#if UNITY_EDITOR
	private void OnValidate() {
		
		var ids = new HashSet<string>(StringComparer.Ordinal);
		foreach (Track track in m_tracks) {
		
			if (track == null || string.IsNullOrWhiteSpace(track.id))
				continue;

			if (!ids.Add(track.id))
				Debug.LogWarning($"Duplicate music ID '{track.id}'. Playback uses the first matching entry.", this);

		}

	}
#endif
}
