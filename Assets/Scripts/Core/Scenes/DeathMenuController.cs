using System.Collections;
using Sisus.Init;
using Unity.Cinemachine;
using UnityEngine;

public sealed class DeathMenuController : MonoBehaviour<SceneLoader, AudioManager> {

	[Header("References")]
	[Header("Cutscene")]
	[SerializeField] private CutsceneDialogue m_introCutscene;
	[SerializeField] private TimelineCutscene m_resurectCutscene;

	[Header("General")]
	[SerializeField] private DeathMenuPresenter m_deathMenuPresenter;
	[SerializeField] private CinemachineCamera m_mainCamera;

	[Header("Music")]
	[SerializeField] private string m_deathMusicId;

	private SceneLoader m_sceneLoader;
	private AudioManager m_audioManager;
	private Coroutine m_sceneWaitRoutine;
	private bool m_introCompleted;
	private bool m_resurrectionStarted;

	protected override void Init(SceneLoader sceneLoader, AudioManager audioManager) {
		m_sceneLoader = sceneLoader;
		m_audioManager = audioManager;
	}

	private void OnEnable() {

		if (m_introCutscene == null || m_deathMenuPresenter == null) {

			Debug.LogError(
				"Assign the death intro cutscene and death menu presenter.",
				this
			);

			return;

		}

		m_deathMenuPresenter.ResurrectRequested += HandleResurectRequest;

		if (m_mainCamera != null)
			m_mainCamera.Priority = 0;

		m_sceneWaitRoutine = StartCoroutine(PlayIntroWhenSceneOpens());

	}

	private void OnDisable() {

		if (m_sceneWaitRoutine != null) {
			StopCoroutine(m_sceneWaitRoutine);
			m_sceneWaitRoutine = null;
		}

		if (m_introCutscene != null)
			m_introCutscene.Cancel();

		if(m_deathMenuPresenter != null)
			m_deathMenuPresenter.ResurrectRequested -= HandleResurectRequest;

		if (m_resurrectionStarted) {
			m_resurrectionStarted = false;
			if (m_resurectCutscene != null)
				m_resurectCutscene.CancelCutscene();
		}

	}

	private IEnumerator PlayIntroWhenSceneOpens() {

		var waitUntilOpen = new WaitUntil(IsSceneReady);

		do {

			yield return waitUntilOpen;
			yield return null;

		} while (!IsSceneReady());

		m_sceneWaitRoutine = null;
		if (m_audioManager != null)
			m_audioManager.PlayMusic(m_deathMusicId);

		if (m_introCompleted) {
			HandleIntroCompleted();
		
		} else if (m_introCutscene != null) {
		
			m_introCutscene.TryPlay(
				HandleIntroCompleted,
				onCancelled: null,
				stopDirectorOnCompletion: true
			);
		
		}

		if (m_mainCamera != null)
			m_mainCamera.Priority = 99;

	}

	private bool IsSceneReady() {

		if (m_sceneLoader == null || m_sceneLoader.IsLoading)
			return false;

		return m_sceneLoader.IsSceneOpen;

	}

	private void HandleIntroCompleted() {

		m_introCompleted = true;

		if (!isActiveAndEnabled || !IsSceneReady())
			return;

		if (m_deathMenuPresenter != null)
			m_deathMenuPresenter.FadeIn();

	}

	private void HandleResurectRequest() {

		if (!isActiveAndEnabled || !m_introCompleted || m_resurrectionStarted)
			return;

		if (!IsSceneReady())
			return;

		if (m_resurectCutscene == null) {
			
			Debug.LogError(
				"Assign the resurrect cutscene.", 
				this
			);

			return;

		}

		m_resurrectionStarted = true;
		if (!m_resurectCutscene.TryPlay(HandleResurrectCompleted)) {
			m_resurrectionStarted = false;
			return;
		}

		if (m_resurrectionStarted)
			m_deathMenuPresenter.FadeOut();

	}

	private void HandleResurrectCompleted() {
		
		if (!isActiveAndEnabled || 
			!m_resurrectionStarted || 
			!IsSceneReady())
			return;

		if (m_audioManager != null)
			m_audioManager.StopMusic();

		m_sceneLoader.LoadScene("BattleArena");

	}

}
