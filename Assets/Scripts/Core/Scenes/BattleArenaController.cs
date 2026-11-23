using System;
using System.Collections;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class BattleArenaController : MonoBehaviour<SceneLoader, PlayerParty> {

	[Header("References")]
	[SerializeField] private CutsceneDialogue m_introCutscene;
	[SerializeField] private GameObject m_gameplayUI;

	public event Action OnIntroCutsceneCompleted;

	private readonly List<InputAction> m_suspendedGameplayActions = new();

	private PlayerParty m_playerParty;
	private SceneLoader m_sceneLoader;
	
	private Coroutine m_sceneWaitRoutine;

	private bool m_introCutscenePlaying;
	private bool m_introCutsceneCompleted;

	protected override void Init(SceneLoader sceneLoader, PlayerParty playerParty) {
		m_sceneLoader = sceneLoader;
		m_playerParty = playerParty;
	}

	private void OnEnable() {

		if (!m_introCutsceneCompleted) {

			if (m_gameplayUI != null)
				m_gameplayUI.SetActive(false);

			m_sceneWaitRoutine = StartCoroutine(PlayIntroWhenSceneOpens());

			return;

		}

		m_gameplayUI.SetActive(true);

	}

	private void OnDisable() {
		
		if (m_sceneWaitRoutine != null) {
			StopCoroutine(m_sceneWaitRoutine);
			m_sceneWaitRoutine = null;
		}

		RestoreGameplayInput();

		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);

		if (!m_introCutscenePlaying)
			return;

		m_introCutscenePlaying = false;
		if (m_introCutscene != null)
			m_introCutscene.Cancel();

	}

	private IEnumerator PlayIntroWhenSceneOpens() {
		
		var waitUntilOpen = new WaitUntil(IsSceneReady);
		
		do {
			yield return waitUntilOpen;
			yield return null;
		
		} while (!IsSceneReady());

		m_sceneWaitRoutine = null;

		if (m_introCutscene == null) {
			
			Debug.LogError(
				"Assign the Battle Arena intro cutscene dialogue.", 
				this
			);
			
			yield break;

		}

		m_introCutscenePlaying = true;
		bool introStarted = false;
		
		try {
			
			SuspendGameplayInput();
			introStarted = m_introCutscene.TryPlay(
				HandleIntroCutsceneCompleted,
				HandleIntroCutsceneCancelled,
				stopDirectorOnCompletion: true
			);

		} finally {
			
			if (!introStarted)
				HandleIntroCutsceneCancelled();

		}
	
	}

	private bool IsSceneReady() {
	
		if (m_sceneLoader == null)
			return false;

		return m_sceneLoader.IsSceneOpen && !m_sceneLoader.IsLoading;

	}

	private void SuspendGameplayInput() {
		
		InputActionAsset actions = InputSystem.actions;
		if (actions == null)
			return;

		SuspendActionMap(actions.FindActionMap("Player"));
		SuspendActionMap(actions.FindActionMap("Camera"));

	}

	private void SuspendActionMap(InputActionMap actionMap) {
		
		if (actionMap == null)
			return;

		foreach (InputAction action in actionMap.actions) {
			if (action.enabled)
				m_suspendedGameplayActions.Add(action);
		}

		actionMap.Disable();

	}

	private void RestoreGameplayInput() {
		
		foreach (InputAction action in m_suspendedGameplayActions)
			action.Enable();

		m_suspendedGameplayActions.Clear();

	}

	private void HandleIntroCutsceneCompleted() {
		
		m_introCutscenePlaying = false;
		m_introCutsceneCompleted = true;
		
		RestoreGameplayInput();
		m_playerParty.SelectRandomPlayerUnit();

		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);
		
		OnIntroCutsceneCompleted?.Invoke();

	}

	private void HandleIntroCutsceneCancelled() {
		
		m_introCutscenePlaying = false;
		
		RestoreGameplayInput();
		
		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);

	}

}
