using System.Collections;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

public sealed class EnemySpawner : MonoBehaviour<
	CombatManager, GridSystem, VFXRuntime, AudioManager> {

	[Header("References")]
	[SerializeField] private PlayerParty m_playerParty;

	[Header("Wave Configuration")]
	[SerializeField] private WaveConfiguration m_waveConfiguration;

	[Header("VFX")]
	[SerializeField] private GameObject m_spawnVFXPrefab;

	[Header("SFX")]
	[SerializeField] private string m_spawnSFXID = "Ability.Teleportation.Impact";

	private CombatManager m_combatManager;
	private GridSystem m_gridSystem;
	private VFXRuntime m_vfxRuntime;
	private AudioManager m_audioManager;

	private Coroutine m_spawnRoutine;
	
	private List<Unit> m_pendingEnemies;

	protected override void Init(
		CombatManager combatManager, 
		GridSystem gridSystem, 
		VFXRuntime VFXRuntime,
		AudioManager audioManager) {
		
		m_combatManager = combatManager;
		m_gridSystem = gridSystem;
		m_vfxRuntime = VFXRuntime;
		m_audioManager = audioManager;

	}

	public void SpawnAndBeginCombat(int wave) {
		
		if (!isActiveAndEnabled || m_spawnRoutine != null)
			return;
		
		if (m_playerParty == null || m_combatManager == null || m_gridSystem == null) {
			
			Debug.LogError(
				"EnemySpawner requires PlayerParty, CombatManager and GridSystem.", 
				this
			);
			
			return;

		}
		
		if (m_combatManager.IsInCombat)
			return;

		m_spawnRoutine = StartCoroutine(SpawnAndBeginCombatRoutine(wave));

	}

	private void OnDisable() {
		
		if (m_spawnRoutine != null)
			StopCoroutine(m_spawnRoutine);

		ClearPendingSpawn();

	}

	private IEnumerator SpawnAndBeginCombatRoutine(int wave) {
		
		yield return null;

		try {

			if (m_combatManager.IsInCombat || !TryGetEnemyTemplates(wave, out List<Unit> templates))
				yield break;

			GridMap map = m_gridSystem.GridMap;
			
			while (CanContinueSpawnOn(map) && !TrySpawnEnemies(templates)) {
			
				DiscardPendingEnemies();

				long revision = m_gridSystem.OccupancyRevision;
				bool actionInProgress = m_combatManager.IsActionInProgress;
				
				do {
					yield return null;
				
				} while (CanContinueSpawnOn(map) &&
					m_gridSystem.OccupancyRevision == revision &&
					m_combatManager.IsActionInProgress == actionInProgress);
			
			}

			if (!CanContinueSpawnOn(map) || m_pendingEnemies == null)
				yield break;

			PlaySpawnVFX(m_pendingEnemies);

			yield return null;
			
			while (m_combatManager.IsActionInProgress && CanContinueSpawnOn(map))
				yield return null;

			if (!CanContinueSpawnOn(map))
				yield break;
			
			if (!TryCollectParticipants(out List<Unit> participants))
				yield break;

			List<Unit> enemies = m_pendingEnemies;
			m_pendingEnemies = null;

			try {
				m_combatManager.BeginCombat(participants);

			} finally {

				if (!m_combatManager.IsInCombat)
					DestroyEnemies(enemies);

			}

		
		} finally {
			ClearPendingSpawn();

		}

	}

	private bool CanContinueSpawnOn(GridMap map) =>
		isActiveAndEnabled && !m_combatManager.IsInCombat &&
		m_gridSystem.HasActiveGrid && ReferenceEquals(m_gridSystem.GridMap, map);

	private bool TryGetEnemyTemplates(int wave, out List<Unit> templates) {

		templates = null;
		
		if (!m_gridSystem.HasActiveGrid || m_waveConfiguration == null) {
			
			Debug.LogWarning(
				"EnemySpawner requires an active grid and at least one wave configuration.", 
				this
			);
			
			return false;

		}

		WaveGenerator generator = new WaveGenerator(m_waveConfiguration);
		List<GameObject> enemies = generator.Generate(wave);

		templates = new List<Unit>(enemies.Count);

		foreach (GameObject prefab in enemies) {
			
			if (prefab == null || !prefab.TryGetComponent(out Unit template)) {
				
				Debug.LogWarning(
					"Each Enemy Prefabs entry must reference a unit prefab.", 
					this
				);

				return false;

			}
			
			if (!prefab.activeSelf || !template.enabled || 
				template.UnitFaction != UnitFaction.Enemy) {
				
				Debug.LogWarning(
					$"{prefab.name} must be active and have the Enemy faction.", 
					this
				);

				return false;

			}
			
			if (template.UnitMotor?.Controller == null ||
				template.UnitHealth == null || template.ActionPoints == null) {

				Debug.LogWarning(
					$"{prefab.name} requires a CharacterController, UnitHealth and ActionPoints.",
					this
				);

				return false;

			}

			templates.Add(template);

		}

		return true;
	}

	private bool TrySpawnEnemies(List<Unit> templates) {

		List<Vector2Int> availableCells = GetShuffledAvailableCells();
		if (availableCells.Count < templates.Count)
			return false;

		m_pendingEnemies = new List<Unit>(templates.Count);
		foreach (Unit template in templates) {
			if (!TryPlaceEnemy(template, availableCells))
				return false;
		}

		return true;

	}

	private List<Vector2Int> GetShuffledAvailableCells() {
		
		List<Vector2Int> cells = new List<Vector2Int>();
		
		int width = m_gridSystem.GetWidth();
		int height = m_gridSystem.GetHeight();

		for (int x = 0; x < width; x++) {
			
			for (int y = 0; y < height; y++) {
			
				Vector2Int position = new Vector2Int(x, y);
				if (m_gridSystem.IsCellAvailableTo(position, null))
					cells.Add(position);
			
			}

		}

		for (int index = cells.Count - 1; index > 0; index--) {
			int swapIndex = Random.Range(0, index + 1);
			(cells[index], cells[swapIndex]) = (cells[swapIndex], cells[index]);
		}

		return cells;

	}

	private bool TryPlaceEnemy(Unit template, List<Vector2Int> availableCells) {
		
		Unit enemy = null;
		TraversalQuery query = m_gridSystem.Query;

		for (int index = availableCells.Count - 1; index >= 0; index--) {
		
			Vector2Int cell = availableCells[index];
			
			if (!m_gridSystem.IsCellAvailableTo(cell, null))
				continue;

			if (!m_gridSystem.TryGetWorldPosition(cell, out Vector3 position))
				continue;

			if (enemy == null) {
				
				enemy = template.Instantiate(
					m_gridSystem, 
					position, 
					template.transform.rotation, 
					transform
				);
				
				m_pendingEnemies.Add(enemy);

			} else {
				enemy.transform.position = position;

			}

			Physics.SyncTransforms();
			if (!query.CanOccupyCell(enemy, enemy.UnitMotor?.Controller, cell))
				continue;

			if (!query.IsMovementPathClearWithSpawnAt(cell) || !enemy.TryRegisterGridPosition())
				continue;

			availableCells.RemoveAt(index);
			
			return true;

		}

		return false;

	}

	private bool TryCollectParticipants(out List<Unit> participants) {
		
		participants = new List<Unit>();

		foreach (Unit player in m_playerParty.Units) {
			if (CanParticipate(player, UnitFaction.Player))
				participants.Add(player);
		}
		
		if (participants.Count == 0) {
			
			Debug.LogWarning(
				"EnemySpawner found no eligible PlayerParty member on the active grid.", 
				this
			);
			
			return false;

		}

		Physics.SyncTransforms();
		
		foreach (Unit enemy in m_pendingEnemies) {
		
			if (!CanParticipate(enemy, UnitFaction.Enemy) ||
				!m_gridSystem.Query.CanOccupyCell(enemy, enemy.UnitMotor?.Controller, enemy.GridPosition)) {
				
				Debug.LogWarning(
					"A spawned enemy could not occupy its cell on the active grid.", 
					this
				);
				
				return false;

			}

			participants.Add(enemy);

		}

		return true;

	}

	private bool CanParticipate(Unit unit, UnitFaction faction) {
		
		if (unit == null || !unit.isActiveAndEnabled || unit.UnitFaction != faction)
			return false;
		
		if (!unit.IsAlive || unit.IsKnockdown || unit.ActionPoints == null)
			return false;

		return (
			unit.IsOnGrid && 
			ReferenceEquals(unit.GridSystem, m_gridSystem)
		);

	}

	private void ClearPendingSpawn() {
		m_spawnRoutine = null;
		DiscardPendingEnemies();
	}

	private void DiscardPendingEnemies() {

		List<Unit> enemies = m_pendingEnemies;
		m_pendingEnemies = null;

		if (enemies != null)
			DestroyEnemies(enemies);

	}

	private void DestroyEnemies(List<Unit> enemies) {
		
		foreach (Unit enemy in enemies) {
		
			if (enemy == null)
				continue;

			enemy.gameObject.SetActive(false);
			Destroy(enemy.gameObject);

		}

	}

	private void PlaySpawnVFX(List<Unit> enemies) {

		if (m_spawnVFXPrefab == null)
			return;

		foreach (Unit enemy in enemies) {

			if (enemy == null)
				continue;

			VFXSpawnRequest request = new VFXSpawnRequest(
				m_spawnVFXPrefab,
				enemy.transform.position,
				Quaternion.identity,
				Vector3.one
			);

			m_vfxRuntime.Play(
				request
			);

			m_audioManager.PlayAt(
				m_spawnSFXID,
				enemy.transform.position
			);

		}

	}

}
