using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

public sealed class CutsceneDialogue : MonoBehaviour {

	[Header("References")]
	[SerializeField] private PlayableDirector m_director;
	[SerializeField] private DialoguePresenter m_presenter;

	private readonly Queue<DialogueSequence> m_pendingDialogue = new();
	private PlayableDirector m_playingDirector;
	
	private Action m_onCompleted;
	private Action m_onCancelled;
	
	private bool m_stopDirectorOnCompletion;
	private bool m_showingDialogue;
	private bool m_completedDialogue;
	private bool m_reachedEndLastFrame;

	public bool TryPlay(Action onCompleted, Action onCancelled, bool stopDirectorOnCompletion = false) {
		
		if (!isActiveAndEnabled || m_playingDirector != null)
			return false;

		if (m_director == null || !m_director.isActiveAndEnabled) {
			
			Debug.LogError(
				"Assign an active PlayableDirector for the cutscene dialogue.", 
				this
			);

			return false;

		}

		if (m_director.playableAsset == null || m_director.extrapolationMode != DirectorWrapMode.Hold) {
			
			Debug.LogError(
				"Assign a Timeline asset and set the director's Wrap Mode to Hold.", 
				this
			);

			return false;

		}

		if (m_presenter == null || !m_presenter.IsReady) {
			
			Debug.LogError(
				"Assign a dialogue presenter with a bound dialogue UI.", 
				this
			);

			return false;

		}

		if (m_presenter.IsPlaying || m_director.state == PlayState.Playing)
			return false;

		m_playingDirector = m_director;
		
		m_onCompleted = onCompleted;
		m_onCancelled = onCancelled;
		m_stopDirectorOnCompletion = stopDirectorOnCompletion;

		m_playingDirector.stopped += HandleDirectorStopped;
		m_playingDirector.time = 0d;
		m_playingDirector.Play();
		
		return true;

	}

	public void PlayDialogue(DialogueSequence sequence) {
		
		if (m_playingDirector != null)
			m_pendingDialogue.Enqueue(sequence);

	}

	public void Cancel() {
		CancelPlayback(stopDirector: true);
	}

	private void OnDisable() {
		Cancel();
	}

	private void LateUpdate() {
		
		if (ReferenceEquals(m_playingDirector, null))
			return;

		if (m_playingDirector == null || !m_playingDirector.isActiveAndEnabled) {
			CancelPlayback(stopDirector: false);
			return;
		}

		if (!m_playingDirector.playableGraph.IsValid()) {
			CancelPlayback(stopDirector: false);
			return;
		}

		if (m_showingDialogue) {
		
			if (m_presenter == null || !m_presenter.IsReady || !m_presenter.IsPlaying)
				Cancel();

			return;

		}

		if (m_pendingDialogue.Count > 0) {
			m_reachedEndLastFrame = false;
			ShowNextDialogue();
			return;
		}

		if (m_playingDirector.time < m_playingDirector.duration) {
			m_reachedEndLastFrame = false;
			return;
		}

		if (!m_reachedEndLastFrame) {
			m_reachedEndLastFrame = true;
			return;
		}

		if (!m_completedDialogue) {
			
			Debug.LogWarning(
				"The cutscene reached its end without completing a dialogue sequence.", 
				this
			);

			Cancel();
			return;

		}

		PlayableDirector director = m_playingDirector;
		Action onCompleted = m_onCompleted;
		bool stopDirector = m_stopDirectorOnCompletion;
		ClearPlayback();

		if (stopDirector)
			director.Stop();

		onCompleted?.Invoke();
	}

	private void ShowNextDialogue() {
		
		DialogueSequence sequence = m_pendingDialogue.Dequeue();
		
		if (m_presenter == null || !m_presenter.TryPlay(sequence, HandleDialogueCompleted)) {
			
			Debug.LogError(
				"Could not open the dialogue sequence from the Timeline signal.", 
				this
			);

			Cancel();
			return;

		}

		m_showingDialogue = true;
		
		if (m_playingDirector.state == PlayState.Playing)
			m_playingDirector.Pause();

	}

	private void HandleDialogueCompleted() {
		
		m_showingDialogue = false;
		m_completedDialogue = true;

		if (m_playingDirector == null || m_pendingDialogue.Count > 0)
			return;

		if (m_playingDirector.time < m_playingDirector.duration)
			m_playingDirector.Resume();

	}

	private void HandleDirectorStopped(PlayableDirector director) {
		
		if (director == m_playingDirector)
			CancelPlayback(stopDirector: false);

	}

	private void CancelPlayback(bool stopDirector) {
		
		PlayableDirector director = m_playingDirector;
		if (ReferenceEquals(director, null))
			return;

		Action onCancelled = m_onCancelled;
		bool showingDialogue = m_showingDialogue;
		ClearPlayback();

		if (showingDialogue && m_presenter != null)
			m_presenter.Cancel();

		if (stopDirector && director != null)
			director.Stop();

		onCancelled?.Invoke();

	}

	private void ClearPlayback() {
		
		if (m_playingDirector != null)
			m_playingDirector.stopped -= HandleDirectorStopped;

		m_playingDirector = null;
		m_onCompleted = null;
		m_onCancelled = null;
		m_stopDirectorOnCompletion = false;
		
		m_pendingDialogue.Clear();
		
		m_showingDialogue = false;
		m_completedDialogue = false;
		m_reachedEndLastFrame = false;

	}

}
