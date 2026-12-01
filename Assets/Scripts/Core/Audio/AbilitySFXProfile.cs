using System;
using UnityEngine;

public enum AbilitySFXPhase {
	Prepare,
	Release,
	Impact,
	Cast
}

public enum AbilitySFXPlaybackMode {
	AtPosition,
	FollowTransform
}

[CreateAssetMenu(fileName = "AbilitySFXProfile", menuName = "Ability/SFX Profile")]
public sealed class AbilitySFXProfile : ScriptableObject {

	[Serializable]
	internal struct PhaseSettings {

		[SerializeField, Tooltip("ID in the Sound Library. Leave empty to skip this phase.")]
		private string m_soundID;
		[SerializeField] private AbilitySFXPlaybackMode m_playbackMode;

		internal string SoundID => m_soundID;
		internal AbilitySFXPlaybackMode PlaybackMode => m_playbackMode;
		internal bool IsConfigured => !string.IsNullOrWhiteSpace(m_soundID);

	}

	[SerializeField] private PhaseSettings m_prepare;
	[SerializeField] private PhaseSettings m_cast;
	[SerializeField] private PhaseSettings m_release;
	[SerializeField] private PhaseSettings m_impact;

	internal bool HasImpact => m_impact.IsConfigured;

	internal PhaseSettings GetSettings(AbilitySFXPhase phase) => phase switch {
		AbilitySFXPhase.Prepare => m_prepare,
		AbilitySFXPhase.Cast => m_cast,
		AbilitySFXPhase.Release => m_release,
		AbilitySFXPhase.Impact => m_impact,
		_ => default
	};

}
