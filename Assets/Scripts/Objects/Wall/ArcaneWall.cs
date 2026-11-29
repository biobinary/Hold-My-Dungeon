using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArcaneWall : EnvironmentActor {

	[Header("References")]
	[SerializeField] private Transform m_shiftingStonesContainer;
	[SerializeField] private ShiftingStone m_shiftingStonePrefab;

	[Header("Arcane Wall Settings")]
	[SerializeField] private LayerMask m_obstacleMask;
	[SerializeField, Range(0.0f, 1.0f)] private float m_buriedProbabilities = 0.25f;
	[SerializeField, Range(0.0f, 1.0f)] private float m_shiftedProbabilities = 0.35f;
	[SerializeField, Min(1)] private int m_maxStones = 4;

	private bool m_isNewlyCreated = false;

	private readonly Dictionary<Vector2Int, ShiftingStone> m_shiftingStones = new();
	private GridMap m_stonesGridMap;

	protected override void OnAwake() {
		m_isNewlyCreated = true;
	}

	public override IEnumerator ExecuteTurn() {
		
		yield return null;

		if (m_gridSystem == null || !m_gridSystem.HasActiveGrid)
			yield break;

		if(!m_isNewlyCreated) {
			
			bool isBuried = Random.value <= m_buriedProbabilities;
			
			if (isBuried) {
				yield return BuryStones();
				yield break;
			}

		}

		bool isShifted = (Random.value <= m_shiftedProbabilities || m_isNewlyCreated);
		if(isShifted)
			yield return ShiftStones();

		if (m_shiftingStones.Count > 0)
			m_isNewlyCreated = false;

	}

	private IEnumerator BuryStones() {
		
		List<Vector2Int> stonePositions = new(m_shiftingStones.Keys);

		foreach (Vector2Int position in stonePositions) {
		
			if (!m_shiftingStones.TryGetValue(position, out ShiftingStone stone))
				continue;

			if (stone == null) {
				m_shiftingStones.Remove(position);
				continue;
			}

			m_cameraFocusController.SetFollowTarget(stone.transform);
			yield return stone.PlayBury();

			if (stone != null && !stone.HasCompletedBury)
				yield break;

			m_shiftingStones.Remove(position);
			if (stone == null)
				continue;

			Destroy(stone.gameObject);
			yield return null;
		
		}

		Destroy(gameObject);

	}

	private IEnumerator ShiftStones() {

		if (m_gridSystem == null || !m_gridSystem.HasActiveGrid)
			yield break;

		if (m_shiftingStonePrefab == null || m_shiftingStonesContainer == null) {
			
			Debug.LogError(
				"Arcane Wall requires a stone prefab and container.", 
				this
			);

			yield break;

		}

		List<Vector2Int> availableStones = new(m_shiftingStones.Keys);
		for (int i = availableStones.Count - 1; i >= 0; i--) {
			
			Vector2Int position = availableStones[i];
			if (m_shiftingStones[position] != null)
				continue;

			m_shiftingStones.Remove(position);
			availableStones.RemoveAt(i);

		}

		GridMap gridMap = m_gridSystem.GridMap;
		if (m_shiftingStones.Count == 0)
			m_stonesGridMap = null;

		if (m_stonesGridMap != null && !ReferenceEquals(m_stonesGridMap, gridMap)) {
			
			Debug.LogWarning(
				"Arcane Wall cannot shift stones on a different grid.", 
				this
			);

			yield break;

		}

		Vector2Int selectedPivot;
		ShiftingStone pivotStone;

		if (availableStones.Count > 0) {
			selectedPivot = TakeRandomStone(availableStones);
			pivotStone = m_shiftingStones[selectedPivot];

		} else {

			if (!TryGetRandomPivotPosition(out selectedPivot))
				yield break;

			if(!m_gridSystem.TryGetWorldPosition(selectedPivot, out Vector3 center))
				yield break;

			pivotStone = Instantiate(
				m_shiftingStonePrefab,
				center,
				Quaternion.identity,
				m_shiftingStonesContainer
			);

			m_shiftingStones[selectedPivot] = pivotStone;
			m_stonesGridMap = gridMap;

		}

		m_cameraFocusController.SetFollowTarget(pivotStone.transform);
		yield return pivotStone.PlayRise();

		if (!IsCurrentGrid(gridMap))
			yield break;

		int maxStones = Mathf.Max(1, m_maxStones);
		if (maxStones == 1)
			yield break;

		Queue<Vector2Int> pivots = new();
		pivots.Enqueue(selectedPivot);

		int stoneNeedToShift = Random.Range(1, maxStones);
		int currentShiftedStone = 0;
		Vector2Int[] directions = {
			Vector2Int.up,
			Vector2Int.down,
			Vector2Int.left,
			Vector2Int.right
		};

		while (pivots.Count > 0 && currentShiftedStone < stoneNeedToShift) {

			if (!IsCurrentGrid(gridMap))
				yield break;

			Vector2Int currentPivot = pivots.Dequeue();

			int remaining = stoneNeedToShift - currentShiftedStone;
			int firstBranch = Random.Range(
				1,
				Mathf.Min(4, remaining) + 1
			);

			for (int i = directions.Length - 1; i > 0; i--) {
				int j = Random.Range(0, i + 1);

				(directions[i], directions[j]) = (directions[j], directions[i]);
			
			}

			int createdBranches = 0;

			foreach (Vector2Int direction in directions) {

				if (!IsCurrentGrid(gridMap))
					yield break;

				if (createdBranches >= firstBranch)
					break;

				Vector2Int nextPivot = currentPivot + direction;

				if (!IsGridPositionEmpty(nextPivot))
					continue;

				if (!m_gridSystem.TryGetWorldPosition(nextPivot, out Vector3 center))
					continue;

				ShiftingStone stone = null;
				Vector2Int previousPosition = default;

				while (availableStones.Count > 0) {
					
					previousPosition = TakeRandomStone(availableStones);
					if (m_shiftingStones.TryGetValue(previousPosition, out stone) && stone != null)
						break;

					m_shiftingStones.Remove(previousPosition);
					stone = null;

				}

				if (stone != null) {

					m_cameraFocusController.SetFollowTarget(stone.transform);
					yield return stone.PlayBury();

					if (!IsCurrentGrid(gridMap)) {
						yield return stone.PlayRise();
						yield break;
					}

					if (!IsGridPositionEmpty(nextPivot) ||
						!m_gridSystem.TryGetWorldPosition(nextPivot, out center)) {
						yield return stone.PlayRise();
						availableStones.Add(previousPosition);
						continue;
					}

					m_shiftingStones.Remove(previousPosition);
					stone.transform.position = center;
				
				} else {
				
					if (m_shiftingStones.Count >= maxStones)
						yield break;

					stone = Instantiate(
						m_shiftingStonePrefab,
						center,
						Quaternion.identity,
						m_shiftingStonesContainer
					);

				}

				m_shiftingStones[nextPivot] = stone;
				pivots.Enqueue(nextPivot);
				createdBranches++;
				currentShiftedStone++;

				m_cameraFocusController.SetFollowTarget(stone.transform);
				yield return stone.PlayRise();

			}

		}

	}

	private static Vector2Int TakeRandomStone(List<Vector2Int> stones) {
		int index = Random.Range(0, stones.Count);
		Vector2Int selected = stones[index];
		int lastIndex = stones.Count - 1;
		stones[index] = stones[lastIndex];
		stones.RemoveAt(lastIndex);
		return selected;
	}

	private bool IsCurrentGrid(GridMap expectedGrid) {
		if (m_gridSystem == null || !m_gridSystem.HasActiveGrid)
			return false;

		return ReferenceEquals(m_gridSystem.GridMap, expectedGrid);
	}

	private bool TryGetRandomPivotPosition(out Vector2Int cell) {

		cell = default;

		bool hasUnitPair = TryGetClosestUnitPair(
			out Vector2Int playerPosition,
			out Vector2Int enemyPosition
		);

		int width = m_gridSystem.GetWidth();
		int height = m_gridSystem.GetHeight();
		int bestPriority = 0;
		int candidateCount = 0;

		for (int x = 0; x < width; x++) {
			for (int z = 0; z < height; z++) {

				Vector2Int position = new Vector2Int(x, z);
				int priority = hasUnitPair
					? GetPivotPriority(position, playerPosition, enemyPosition)
					: 0;

				if (priority < bestPriority)
					continue;

				if (!IsGridPositionEmpty(position))
					continue;

				if (priority > bestPriority) {
					bestPriority = priority;
					candidateCount = 0;
				}

				candidateCount++;
				if (Random.Range(0, candidateCount) == 0)
					cell = position;

			}
		}

		return candidateCount > 0;

	}

	private bool TryGetClosestUnitPair(
		out Vector2Int playerPosition, out Vector2Int enemyPosition) {

		playerPosition = default;
		enemyPosition = default;

		List<Unit> units = new();
		m_gridSystem.GridMap.CopyUnits(units);

		List<Vector2Int> playerPositions = new();
		List<Vector2Int> enemyPositions = new();

		foreach (Unit unit in units) {

			if (unit == null || !unit.isActiveAndEnabled)
				continue;

			if (!unit.IsAlive || unit.IsKnockdown)
				continue;

			if (unit.UnitFaction == UnitFaction.Player)
				playerPositions.Add(unit.GridPosition);

			else if (unit.UnitFaction == UnitFaction.Enemy)
				enemyPositions.Add(unit.GridPosition);

		}

		if (playerPositions.Count == 0 || enemyPositions.Count == 0)
			return false;

		float closestDistanceSquared = float.PositiveInfinity;
		
		foreach (Vector2Int playerCell in playerPositions) {
		
			foreach (Vector2Int enemyCell in enemyPositions) {
			
				Vector2 offset = enemyCell - playerCell;
				float distanceSquared = offset.sqrMagnitude;
				
				if (distanceSquared >= closestDistanceSquared)
					continue;

				closestDistanceSquared = distanceSquared;
				playerPosition = playerCell;
				enemyPosition = enemyCell;

			}

		}

		return true;

	}

	private static int GetPivotPriority(
		Vector2Int position, Vector2Int playerPosition, Vector2Int enemyPosition) {

		const int fallbackPriority = 0;
		const int nearbyPriority = 1;
		const int corridorPriority = 2;

		const float minimumDistance = 2.0f;
		const float maximumDistance = 4.0f;
		const float corridorHalfWidth = 1.0f;

		Vector2 fromPlayer = position - playerPosition;
		Vector2 fromEnemy = position - enemyPosition;
		float distanceSquared = Mathf.Min(fromPlayer.sqrMagnitude, fromEnemy.sqrMagnitude);
		
		if (distanceSquared < minimumDistance * minimumDistance)
			return fallbackPriority;

		if (distanceSquared > maximumDistance * maximumDistance)
			return fallbackPriority;

		Vector2 playerToEnemy = enemyPosition - playerPosition;
		float segmentLengthSquared = playerToEnemy.sqrMagnitude;
		float projection = Vector2.Dot(fromPlayer, playerToEnemy);
		
		if (projection <= 0.0f || projection >= segmentLengthSquared)
			return nearbyPriority;

		Vector2 nearestOffset = playerToEnemy * (projection / segmentLengthSquared);
		float distanceFromCorridorSquared = (fromPlayer - nearestOffset).sqrMagnitude;
		if (distanceFromCorridorSquared <= corridorHalfWidth * corridorHalfWidth)
			return corridorPriority;

		return nearbyPriority;


	}

	private bool IsGridPositionEmpty(Vector2Int position) {

		if (m_gridSystem == null || m_shiftingStones.ContainsKey(position))
			return false;

		if (!m_gridSystem.TryGetGridObject(
			position, out GridObject gridObject))
			return false;

		if (gridObject.HasBlocker || gridObject.HasOtherUnit(null))
			return false;

		GridMap gridMap = m_gridSystem.GridMap;

		Vector3 origin = gridMap.GridToWorld(0, 0);
		Vector3 right = gridMap.GridToWorld(1, 0) - origin;
		Vector3 forward = gridMap.GridToWorld(0, 1) - origin;

		Quaternion orientation = Quaternion.LookRotation(
			forward, Vector3.up
		);

		Vector3 halfExtents = new Vector3(
			right.magnitude * 0.49f,
			m_gridSystem.GetCellSize() * 0.5f,
			forward.magnitude * 0.49f
		);

		Vector3 center = gridMap.GridToWorld(
			position.x, position.y
		) + Vector3.up * halfExtents.y;

		if (Physics.CheckBox(
			center,
			halfExtents,
			orientation,
			m_obstacleMask,
			QueryTriggerInteraction.Ignore))
			return false;

		return true;
	
	}

}
