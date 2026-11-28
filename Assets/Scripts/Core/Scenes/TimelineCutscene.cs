using System;
using UnityEngine;
using UnityEngine.Playables;

public class TimelineCutscene : MonoBehaviour {

	[Header("References")]
	[SerializeField] private PlayableDirector m_director;

	private PlayableDirector m_playingDirector;
	private Action m_onCutsceneCompleted;
	private bool m_cutsceneCompleted;

	public void PlayCutscene(Action onCompleted) {
		TryPlay(onCompleted);
	}

	public bool TryPlay(Action onCompleted) {
		
		if (m_cutsceneCompleted) {
			onCompleted?.Invoke();
			return true;
		}

		if (m_playingDirector != null || !isActiveAndEnabled)
			return false;

		if (m_director == null || !m_director.isActiveAndEnabled) {
			
			Debug.LogError(
				"Assign an active PlayableDirector for the introduction.", 
				this
			);

			return false;

		}

		if (m_director.playableAsset == null || m_director.extrapolationMode != DirectorWrapMode.None) {
			
			Debug.LogError(
				"Assign an introduction Timeline and set its director's Wrap Mode to None.", 
				this
			);
			
			return false;

		}

		m_playingDirector = m_director;
		
		m_onCutsceneCompleted = onCompleted;
		
		m_playingDirector.stopped += HandleDirectorStopped;
		m_playingDirector.time = 0d;
		m_playingDirector.Play();
		return true;

	}

	private void OnDisable() {
		CancelCutscene();
	}

	public void CancelCutscene() {
		
		PlayableDirector director = m_playingDirector;
		ClearPlayback();

		if (director != null)
			director.Stop();

	}

	private void HandleDirectorStopped(PlayableDirector director) {
		
		if (director != m_playingDirector)
			return;

		Action onCompleted = m_onCutsceneCompleted;
		ClearPlayback();

		if (!isActiveAndEnabled || !director.isActiveAndEnabled)
			return;

		m_cutsceneCompleted = true;
		onCompleted?.Invoke();

	}

	private void ClearPlayback() {
		
		if (m_playingDirector != null)
			m_playingDirector.stopped -= HandleDirectorStopped;

		m_playingDirector = null;
		m_onCutsceneCompleted = null;

	}

}
