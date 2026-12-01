using Sisus.Init;
using UnityEngine;

[Service]
public sealed class AbilitySFXController {

	private readonly AudioManager m_audioManager;

	public AbilitySFXController(AudioManager audioManager) {
		m_audioManager = audioManager;
	}

	public void Play(AbilitySFXProfile profile, AbilitySFXPhase phase, Transform anchor) {

		if (anchor != null)
			Play(profile, phase, anchor.position, anchor);

	}

	public void Play(
		AbilitySFXProfile profile,
		AbilitySFXPhase phase,
		Vector3 position,
		Transform anchor = null) {

		if (profile == null || m_audioManager == null)
			return;

		AbilitySFXProfile.PhaseSettings settings = profile.GetSettings(phase);
		if (!settings.IsConfigured)
			return;

		if (settings.PlaybackMode == AbilitySFXPlaybackMode.FollowTransform && anchor != null) {
			m_audioManager.PlayAttached(settings.SoundID, anchor);
			return;
		}

		m_audioManager.PlayAt(settings.SoundID, position);

	}

	public void PlayImpact(AbilitySFXProfile profile, Transform anchor) {
		Play(profile, AbilitySFXPhase.Impact, anchor);
	}

	public void PlayImpact(AbilitySFXProfile profile, Vector3 position, Transform anchor = null) {
		Play(profile, AbilitySFXPhase.Impact, position, anchor);
	}

}
