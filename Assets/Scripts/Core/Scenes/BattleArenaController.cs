using System;
using System.Collections;
using System.Collections.Generic;
using Sisus.Init;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class BattleArenaController : MonoBehaviour<
	SceneLoader, CombatManager, GlobalState, AudioManager> {

	[Header("References")]
	[SerializeField] private CutsceneDialogue m_introCutscene;
	[SerializeField] private GameObject m_gameplayCamera;
	[SerializeField] private CinemachineBrain m_cinemachineBrain;
	[SerializeField] private PlayerParty m_playerParty;
	[SerializeField] private EnemySpawner m_enemySpawner;
	[SerializeField] private WaveProgression m_waveProgression;
	[SerializeField] private GameObject m_gameplayUI;

	[Header("Music")]
	[SerializeField] private string m_arenaMusicId;
	[SerializeField] private string m_combatMusicId;

	[Header("Enemy Spawn")]
	[SerializeField] private Vector2 m_enemySpawnTimeInterval = new Vector2(15.0f, 30.0f);
	[SerializeField] private AnimationCurve m_spawnTimePenalty = new AnimationCurve();

	[Header("Defeat")]
	[SerializeField, Min(0f)] private float m_deathSceneDelay = 3f;

	public event Action OnIntroCutsceneCompleted;

	private readonly List<InputAction> m_suspendedGameplayActions = new();

	private SceneLoader m_sceneLoader;
	private CombatManager m_combatManager;
	private GlobalState m_globalState;
	private AudioManager m_audioManager;

	private Coroutine m_sceneWaitRoutine;
	private Coroutine m_enemySpawnCountdownRoutine;
	private Coroutine m_deathSceneLoadRoutine;

	private int m_currentWave = 1;
	private bool m_waveSequenceEnded;

	private bool m_introCutscenePlaying;
	private bool m_introCutsceneCompleted;
	private bool m_restoreGameplayCamera;

	protected override void Init(
		SceneLoader sceneLoader, 
		CombatManager combatManager, 
		GlobalState globalState,
		AudioManager audioManager) {
		
		m_sceneLoader = sceneLoader;
		m_combatManager = combatManager;
		m_globalState = globalState;
		m_audioManager = audioManager;

	}

	private void OnEnable() {

		if (m_globalState != null)
			m_globalState.CurrentWave.Set(m_currentWave);

		if (m_combatManager != null) {
			m_combatManager.CombatStarted += HandleCombatMusicStarted;
			m_combatManager.CombatEnded += HandleCombatEnded;
		}

		if (m_waveProgression != null) {
			m_waveProgression.OnCompleted += HandleProgressionCompleted;
			m_waveProgression.OnCancelled += HandleProgressionCancelled;
		}

		if (m_playerParty != null) {
			foreach (Unit unit in m_playerParty.Units) {
				if (unit != null)
					unit.OnLifeStateChanged += HandlePartyLifeStateChanged;
			}
		}

		CheckPartyDefeat();
		
		if (m_waveSequenceEnded)
			return;

		if (!m_introCutsceneCompleted) {
			
			SuspendGameplayCamera();

			if (m_gameplayUI != null)
				m_gameplayUI.SetActive(false);

			m_sceneWaitRoutine = StartCoroutine(PlayIntroWhenSceneOpens());

			return;

		}

		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);

		StartEnemySpawnLoop();

	}

	private void OnDisable() {
		
		if (m_combatManager != null) {
			m_combatManager.CombatStarted -= StopEnemySpawnCountdown;
			m_combatManager.CombatStarted -= HandleCombatMusicStarted;
			m_combatManager.CombatEnded -= HandleCombatEnded;
		}

		if (m_waveProgression != null) {
			m_waveProgression.OnCompleted -= HandleProgressionCompleted;
			m_waveProgression.OnCancelled -= HandleProgressionCancelled;
			m_waveProgression.Cancel();
		}

		if (m_playerParty != null) {
			foreach (Unit unit in m_playerParty.Units) {
				if (!ReferenceEquals(unit, null))
					unit.OnLifeStateChanged -= HandlePartyLifeStateChanged;
			}
		}
		
		StopEnemySpawnCountdown();
		
		if (m_sceneWaitRoutine != null) {
			StopCoroutine(m_sceneWaitRoutine);
			m_sceneWaitRoutine = null;
		}

		if (m_deathSceneLoadRoutine != null) {
			StopCoroutine(m_deathSceneLoadRoutine);
			m_deathSceneLoadRoutine = null;
		}

		RestoreGameplayInput();

		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);

		SetPartyHealthbarsHiddenForCutscene(hidden: false);

		if (m_introCutscenePlaying) {
			m_introCutscenePlaying = false;
			if (m_introCutscene != null)
				m_introCutscene.Cancel();
		}

		RestoreGameplayCamera();

	}

	private IEnumerator PlayIntroWhenSceneOpens() {
		
		var waitUntilOpen = new WaitUntil(IsSceneReady);
		
		do {
			yield return waitUntilOpen;
			yield return null;
		
		} while (!IsSceneReady());

		m_sceneWaitRoutine = null;

		if (m_introCutscene == null) {
			
			RestoreGameplayCamera();
			
			Debug.LogError(
				"Assign the Battle Arena intro cutscene dialogue.", 
				this
			);
			
			yield break;

		}

		m_introCutscenePlaying = true;
		PlayMusic(m_arenaMusicId);
		bool introStarted = false;
		
		try {
			
			SuspendGameplayInput();
			SetPartyHealthbarsHiddenForCutscene(hidden: true);
			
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

	private void SetPartyHealthbarsHiddenForCutscene(bool hidden) {

		if (m_playerParty == null)
			return;

		foreach (Unit unit in m_playerParty.Units) {
			
			if (unit == null)
				continue;

			UnitHealthbar healthbar = unit.GetComponentInChildren<UnitHealthbar>(
				includeInactive: true
			);

			if (healthbar != null)
				healthbar.SetHiddenForCutscene(hidden);

		}

	}

	private bool IsSceneReady() {
	
		if (m_sceneLoader == null)
			return false;

		return m_sceneLoader.IsSceneOpen && !m_sceneLoader.IsLoading;

	}

	private void SuspendGameplayCamera() {

		if (m_gameplayCamera == null || !m_gameplayCamera.activeSelf)
			return;

		m_restoreGameplayCamera = true;
		m_gameplayCamera.SetActive(false);

	}

	private bool RestoreGameplayCamera() {

		if (!m_restoreGameplayCamera)
			return false;

		m_restoreGameplayCamera = false;
		if (m_gameplayCamera == null)
			return false;

		m_gameplayCamera.SetActive(true);
		return m_gameplayCamera.activeInHierarchy;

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

	private void StartEnemySpawnLoop() {
		
		if (!isActiveAndEnabled || m_combatManager == null)
			return;

		m_combatManager.CombatStarted -= StopEnemySpawnCountdown;
		m_combatManager.CombatStarted += StopEnemySpawnCountdown;

		PrepareCurrentWave();

	}

	private void PlayMusic(string id) {
		if (m_audioManager != null)
			m_audioManager.PlayMusic(id);
	}

	private void HandleCombatMusicStarted() {
		if (!m_waveSequenceEnded)
			PlayMusic(m_combatMusicId);
	}

	private void HandleCombatEnded() {

		if (m_waveSequenceEnded)
			return;

		if (!m_combatManager.PlayerWonLastCombat) {
			HandleDefeat();
			return;
		}

		if (!m_introCutsceneCompleted)
			return;

		PlayMusic(m_arenaMusicId);
		m_currentWave++;
		m_globalState.CurrentWave.Set(m_currentWave);
		PrepareCurrentWave();

	}

	private void PrepareCurrentWave() {

		if (!CanPrepareWave())
			return;

		if (m_waveProgression == null) {
			StartEnemySpawnCountdown();
			return;
		}

		m_waveProgression.PrepareWave(m_currentWave);
		if (m_waveProgression.HasPendingUpgrade)
			SuspendGameplayInput();

	}

	private void HandleProgressionCompleted(int wave) {

		if (wave != m_currentWave)
			return;

		RestoreGameplayInput();
		StartEnemySpawnCountdown();

	}

	private void HandleProgressionCancelled(int wave) {

		if (wave == m_currentWave)
			RestoreGameplayInput();

	}

	private void HandlePartyLifeStateChanged(UnitLifeState state) {
		
		if (state != UnitLifeState.Normal)
			CheckPartyDefeat();

	}

	private void CheckPartyDefeat() {

		if (m_waveSequenceEnded || m_playerParty == null)
			return;

		bool hasPlayableUnit = false;
		
		foreach (Unit unit in m_playerParty.Units) {
		
			if (!IsPlayableUnit(unit))
				continue;

			if (unit.LifeState == UnitLifeState.Normal)
				return;

			hasPlayableUnit = true;

		}

		if (hasPlayableUnit)
			HandleDefeat();

	}

	private static bool IsPlayableUnit(Unit unit) {
		return (
			unit != null && 
			unit.isActiveAndEnabled && 
			unit.UnitFaction == UnitFaction.Player
		);
	}

	private void HandleDefeat() {

		if (m_waveSequenceEnded)
			return;

		m_waveSequenceEnded = true;
		if (m_audioManager != null)
			m_audioManager.StopMusic();

		if (m_waveProgression != null)
			m_waveProgression.Cancel();

		StopEnemySpawnCountdown();

		if (m_playerParty != null) {
			foreach (Unit unit in m_playerParty.Units) {
				if (IsPlayableUnit(unit) && unit.IsKnockdown)
					unit.FinalizeDeath();
			}
		}

		m_deathSceneLoadRoutine = StartCoroutine(LoadDeathSceneAfterDelay());

	}

	private IEnumerator LoadDeathSceneAfterDelay() {

		yield return new WaitForSeconds(Mathf.Max(0f, m_deathSceneDelay));

		m_deathSceneLoadRoutine = null;
		m_sceneLoader.LoadScene("DeathScene");

	}

	private void StartEnemySpawnCountdown() {
		
		if (m_enemySpawnCountdownRoutine != null || !CanSpawnEnemies())
			return;

		m_enemySpawnCountdownRoutine = StartCoroutine(
			RunEnemySpawnCountdown()
		);

	}

	private void StopEnemySpawnCountdown() {
		
		if (m_enemySpawnCountdownRoutine != null) {
			StopCoroutine(m_enemySpawnCountdownRoutine);
			m_enemySpawnCountdownRoutine = null;
		}

		m_globalState.EnemySpawnCountdown.Reset();

	}

	private IEnumerator RunEnemySpawnCountdown() {

		float spawnTime = UnityEngine.Random.Range(
			m_enemySpawnTimeInterval.x,
			m_enemySpawnTimeInterval.y
		);

		spawnTime -= m_spawnTimePenalty.Evaluate(m_currentWave);
		spawnTime = Mathf.Max(1.0f, spawnTime);

		yield return m_globalState.EnemySpawnCountdown.Run(
			(int)Mathf.Round(spawnTime),
			seconds => Debug.Log(
				$"Enemy spawn countdown: {seconds}", 
				this
			)
		);

		m_enemySpawnCountdownRoutine = null;
	
		if (CanSpawnEnemies())
			m_enemySpawner.SpawnAndBeginCombat(m_currentWave);
	
	}

	private bool CanSpawnEnemies() {
		
		if (!CanPrepareWave())
			return false;

		return (
			m_waveProgression == null || 
			m_waveProgression.IsWaveCompleted(m_currentWave)
		);
	
	}

	private bool CanPrepareWave() {

		if (m_waveSequenceEnded)
			return false;
		
		if (!isActiveAndEnabled || !m_introCutsceneCompleted || !IsSceneReady())
			return false;
		
		if (m_combatManager == null || m_enemySpawner == null)
			return false;

		return !m_combatManager.IsInCombat;

	}

	private void HandleIntroCutsceneCompleted() {
		
		m_introCutscenePlaying = false;
		m_introCutsceneCompleted = true;

		if (RestoreGameplayCamera() && m_cinemachineBrain != null)
			m_cinemachineBrain.ResetState();
		
		RestoreGameplayInput();
		m_playerParty.SelectRandomPlayerUnit();
		SetPartyHealthbarsHiddenForCutscene(hidden: false);

		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);
		
		StartEnemySpawnLoop();

		OnIntroCutsceneCompleted?.Invoke();

	}

	private void HandleIntroCutsceneCancelled() {
		
		m_introCutscenePlaying = false;
		RestoreGameplayCamera();
		SetPartyHealthbarsHiddenForCutscene(hidden: false);
		
		RestoreGameplayInput();
		
		if (m_gameplayUI != null)
			m_gameplayUI.SetActive(true);

	}

}
