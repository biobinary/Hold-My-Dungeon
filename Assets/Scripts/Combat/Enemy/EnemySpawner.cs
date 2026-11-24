using System.Collections;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

public sealed class EnemySpawner : MonoBehaviour<
	CombatManager, GridSystem> {

	[Header("References")]
	[SerializeField] private PlayerParty m_playerParty;

	[Header("Enemy Prefabs")]
	[SerializeField] private List<GameObject> m_enemyPrefabs = new();

	private CombatManager m_combatManager;
	private GridSystem m_gridSystem;

	private Coroutine m_spawnRoutine;
	
	private List<Unit> m_pendingEnemies;

	protected override void Init(CombatManager combatManager, GridSystem gridSystem) {
		m_combatManager = combatManager;
		m_gridSystem = gridSystem;
	}

	public void SpawnAndBeginCombat() {
		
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

		m_spawnRoutine = StartCoroutine(SpawnAndBeginCombatRoutine());

	}

	private void OnDisable() {
		
		if (m_spawnRoutine != null)
			StopCoroutine(m_spawnRoutine);

		ClearPendingSpawn();

	}

	private IEnumerator SpawnAndBeginCombatRoutine() {
		
		yield return null;

		try {

			if (m_combatManager.IsInCombat || !TrySpawnEnemies())
				yield break;

			yield return null;
			
			while (m_combatManager.IsActionInProgress && !m_combatManager.IsInCombat)
				yield return null;

			if (m_combatManager.IsInCombat)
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

	private bool TrySpawnEnemies() {
		
		if (!m_gridSystem.HasActiveGrid || m_enemyPrefabs.Count == 0) {
			
			Debug.LogWarning(
				"EnemySpawner requires an active grid and at least one enemy prefab.", 
				this
			);
			
			return false;

		}

		List<Vector2Int> availableCells = GetShuffledEmptyCells();
		if (availableCells.Count < m_enemyPrefabs.Count) {
			
			Debug.LogWarning(
				"There are not enough empty grid cells for the enemy group.", 
				this
			);
			
			return false;
		
		}

		Physics.SyncTransforms();
		m_pendingEnemies = new List<Unit>(m_enemyPrefabs.Count);

		foreach (GameObject prefab in m_enemyPrefabs) {
			
			if (prefab == null || !prefab.TryGetComponent(out Unit template)) {
				
				Debug.LogWarning(
					"Each Enemy Prefabs entry must reference a unit prefab.", 
					this
				);

				return false;

			}
			
			if (!prefab.activeSelf || !template.enabled || template.UnitFaction != UnitFaction.Enemy) {
				
				Debug.LogWarning(
					$"{prefab.name} must be active and have the Enemy faction.", 
					this
				);

				return false;

			}
			
			if (!TryPlaceEnemy(template, availableCells)) {
				
				Debug.LogWarning(
					$"No valid spawn cell is available for {prefab.name}.", 
					this
				);

				return false;

			}

		}

		return true;
	}

	private List<Vector2Int> GetShuffledEmptyCells() {
		
		List<Vector2Int> cells = new List<Vector2Int>();
		
		int width = m_gridSystem.GetWidth();
		int height = m_gridSystem.GetHeight();

		for (int x = 0; x < width; x++) {
			
			for (int y = 0; y < height; y++) {
			
				Vector2Int position = new Vector2Int(x, y);
				if (m_gridSystem.TryGetGridObject(position, out GridObject cell) && 
					!cell.HasOtherUnit(null))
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

		for (int index = availableCells.Count - 1; index >= 0; index--) {
		
			Vector2Int cell = availableCells[index];
			if (!m_gridSystem.TryGetWorldPosition(cell, out Vector3 position))
				continue;

			if (enemy == null) {
				enemy = template.Instantiate(m_gridSystem, position, template.transform.rotation, transform);
				m_pendingEnemies.Add(enemy);

			} else {
				enemy.transform.position = position;

			}

			if (!m_gridSystem.Query.CanOccupyCell(enemy, enemy.UnitMotor?.Controller, cell))
				continue;

			availableCells.RemoveAt(index);
			Physics.SyncTransforms();
			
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
		
		List<Unit> enemies = m_pendingEnemies;
		
		m_pendingEnemies = null;
		m_spawnRoutine = null;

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

}
