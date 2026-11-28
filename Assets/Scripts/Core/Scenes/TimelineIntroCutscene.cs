using System;
using UnityEngine;
using UnityEngine.Playables;

public class TimelineIntroCutscene : MonoBehaviour {

	[Header("References")]
	[SerializeField] private PlayableDirector m_director;

	private PlayableDirector m_playingDirector;
	private Action m_onIntroductionCompleted;
	private bool m_introductionCompleted;

	public void PlayIntroduction(Action onCompleted) {
		
		if (m_introductionCompleted) {
			onCompleted?.Invoke();
			return;
		}

		if (m_playingDirector != null || !isActiveAndEnabled)
			return;

		if (m_director == null || !m_director.isActiveAndEnabled) {
			
			Debug.LogError(
				"Assign an active PlayableDirector for the introduction.", 
				this
			);

			return;

		}

		if (m_director.playableAsset == null || m_director.extrapolationMode != DirectorWrapMode.None) {
			
			Debug.LogError(
				"Assign an introduction Timeline and set its director's Wrap Mode to None.", 
				this
			);
			
			return;

		}

		m_playingDirector = m_director;
		
		m_onIntroductionCompleted = onCompleted;
		
		m_playingDirector.stopped += HandleDirectorStopped;
		m_playingDirector.time = 0d;
		m_playingDirector.Play();

	}

	private void OnDisable() {
		CancelIntroduction();
	}

	public void CancelIntroduction() {
		
		PlayableDirector director = m_playingDirector;
		ClearPlayback();

		if (director != null)
			director.Stop();

	}

	private void HandleDirectorStopped(PlayableDirector director) {
		
		if (director != m_playingDirector)
			return;

		Action onCompleted = m_onIntroductionCompleted;
		ClearPlayback();

		if (!isActiveAndEnabled || !director.isActiveAndEnabled)
			return;

		m_introductionCompleted = true;
		onCompleted?.Invoke();

	}

	private void ClearPlayback() {
		
		if (m_playingDirector != null)
			m_playingDirector.stopped -= HandleDirectorStopped;

		m_playingDirector = null;
		m_onIntroductionCompleted = null;

	}

}
