using System;
using System.Collections;
using Sisus.Init;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class MainMenuController : MonoBehaviour<SceneLoader, AudioManager> {

	[Header("References")]
	[SerializeField] private MainMenuPresenter m_mainMenuPresenter;
	[SerializeField] private TimelineCutscene m_cutscene;
	[SerializeField] private CutsceneDialogue m_storyIntroduction;

	[Header("Scene Settings")]
	[SerializeField] private string m_nextSceneName;

	[Header("Music")]
	[SerializeField] private string m_menuMusicId;

	[Header("SFX")]
	[SerializeField] private string m_startSFX;

	public event Action OnStoryIntroductionCompleted;

	private SceneLoader m_sceneLoader;
	private AudioManager m_audioManager;
	private Coroutine m_sceneWaitRoutine;
	
	private IDisposable m_startInputSubscription;

	private bool m_openingCompleted;
	private bool m_storyStarted;

	protected override void Init(SceneLoader sceneLoader, AudioManager audioManager) {
		m_sceneLoader = sceneLoader;
		m_audioManager = audioManager;
	}

	private void OnEnable() {
		
		if (m_mainMenuPresenter == null || m_cutscene == null) {
			
			Debug.LogError(
				"Assign the main menu presenter and cutscene.", 
				this
			);

			return;

		}

		if (m_openingCompleted) {
			
			if (!m_storyStarted)
				ShowStartPrompt();

			return;

		}

		m_sceneWaitRoutine = StartCoroutine(
			PlayIntroductionWhenSceneOpens()
		);

	}

	private void OnDisable() {
		
		StopListeningForStartInput();

		if (m_sceneWaitRoutine != null) {
			StopCoroutine(m_sceneWaitRoutine);
			m_sceneWaitRoutine = null;
		}

		if (m_storyStarted && m_storyIntroduction != null)
			m_storyIntroduction.Cancel();

	}

	public void StartStoryIntroduction() {
		
		if (!CanStartStoryIntroduction())
			return;

		if (m_storyIntroduction == null) {
			
			Debug.LogError(
				"Assign the Story Introduction cutscene dialogue.", 
				this
			);

			return;

		}

		m_storyStarted = true;
		
		if (!m_storyIntroduction.TryPlay(
				HandleStoryIntroductionCompleted, 
				HandleStoryIntroductionCancelled)) {
			
			m_storyStarted = false;
			return;

		}

		if (m_storyStarted) {
			StopListeningForStartInput();
			m_mainMenuPresenter.Hide();
			m_audioManager.Play(m_startSFX);
		}

	}

	private void ShowStartPrompt() {

		if (m_mainMenuPresenter == null)
			return;

		m_mainMenuPresenter.FadeIn();
		m_startInputSubscription ??= InputSystem.onAnyButtonPress.Call(HandleStartButtonPressed);

	}

	private void StopListeningForStartInput() {
		m_startInputSubscription?.Dispose();
		m_startInputSubscription = null;
	}

	private void HandleStartButtonPressed(InputControl button) {

		if (button.device is not (Keyboard or Mouse or Gamepad))
			return;

		if (CanStartStoryIntroduction())
			StartStoryIntroduction();

	}

	private bool CanStartStoryIntroduction() {

		if (!isActiveAndEnabled || !m_openingCompleted || m_storyStarted)
			return false;

		if (!IsSceneReady() || m_mainMenuPresenter == null)
			return false;

		return m_mainMenuPresenter.IsFadeInComplete;

	}

	private IEnumerator PlayIntroductionWhenSceneOpens() {
		
		var waitUntilOpen = new WaitUntil(IsSceneReady);

		do {
		
			yield return waitUntilOpen;
			yield return null;
		
		} while (!IsSceneReady());

		m_sceneWaitRoutine = null;
		if (m_audioManager != null)
			m_audioManager.PlayMusic(m_menuMusicId);
		
		if (m_cutscene != null)
			m_cutscene.PlayCutscene(HandleIntroductionCompleted);

	}

	private bool IsSceneReady() {
		
		if (m_sceneLoader == null || m_sceneLoader.IsLoading)
			return false;

		return m_sceneLoader.IsSceneOpen;

	}

	private void HandleIntroductionCompleted() {
		
		if (!isActiveAndEnabled || !IsSceneReady())
			return;

		m_openingCompleted = true;
		
		ShowStartPrompt();

	}

	private void HandleStoryIntroductionCompleted() {

		if (!isActiveAndEnabled || !IsSceneReady())
			return;

		OnStoryIntroductionCompleted?.Invoke();
		
		if (m_audioManager != null)
			m_audioManager.StopMusic();
		
		m_sceneLoader.LoadScene(m_nextSceneName);

	}

	private void HandleStoryIntroductionCancelled() {
		
		m_storyStarted = false;
		
		if (!isActiveAndEnabled || !IsSceneReady())
			return;

		ShowStartPrompt();
	
	}

}
