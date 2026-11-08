using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GridPathfinder {

	private const float DiagonalCost = 1.41421356f;

	private static readonly Vector2Int[] s_directions = {
		Vector2Int.right,
		Vector2Int.up,
		Vector2Int.left,
		Vector2Int.down,
		new Vector2Int(1, 1),
		new Vector2Int(-1, 1),
		new Vector2Int(-1, -1),
		new Vector2Int(1, -1)
	};

	private readonly List<int> m_open = new();
	private float[] m_costs = Array.Empty<float>();
	private int[] m_parents = Array.Empty<int>();
	private bool[] m_closed = Array.Empty<bool>();
	private bool[] m_isOpen = Array.Empty<bool>();

	private readonly TraversalQuery m_query;

	public GridPathfinder(TraversalQuery traversalQuery) {
		m_query = traversalQuery;
	}

	public bool TryFindPath(
		Unit actor,
		CharacterController body, 
		Vector2Int destination, 
		List<Vector2Int> results) {

		if (results == null)
			throw new ArgumentNullException(nameof(results));

		results.Clear();

		if (actor == null || body == null)
			return false;

		if (!actor.isActiveAndEnabled || !actor.IsAlive || actor.IsKnockdown)
			return false;

		GridSystem grid = m_query.GridSystem;
		if (!grid.HasActiveGrid ||
			!ReferenceEquals(actor.GridSystem, grid) || 
			!actor.IsOnGrid ||
			!m_query.IsConfigurationSupported(actor, body))
			return false;

		GridMap map = grid.GridMap;
		Vector2Int origin = actor.GridPosition;
		if (!map.TryGetGridObject(origin, out GridObject source) ||
			!source.ContainsUnit(actor) || !map.IsValidGridPosition(destination) ||
			!m_query.CanOccupyCell(actor, body, destination))
			return false;

		int width = map.Width;
		int count = width * map.Height;
		
		ResetSearch(count);

		int originIndex = ToIndex(origin, width);
		int destinationIndex = ToIndex(destination, width);
		
		m_costs[originIndex] = 0f;
		m_open.Add(originIndex);
		m_isOpen[originIndex] = true;

		while (m_open.Count > 0) {

			int openIndex = FindBestOpenIndex(destination, width);
			int currentIndex = m_open[openIndex];
			m_open.RemoveAt(openIndex);
			m_isOpen[currentIndex] = false;

			if (currentIndex == destinationIndex) {

				if (!ReferenceEquals(map, grid.GridMap))
					return false;

				return TryReconstruct(originIndex, destinationIndex, width, results);

			}

			m_closed[currentIndex] = true;
			Vector2Int current = ToPosition(currentIndex, width);

			foreach (Vector2Int direction in s_directions) {

				Vector2Int next = current + direction;
				if (!map.IsValidGridPosition(next))
					continue;

				int nextIndex = ToIndex(next, width);
				if (m_closed[nextIndex] ||
					!m_query.CanTraverseStep(actor, body, current, next))
					continue;

				float stepCost = direction.x != 0 && direction.y != 0
					? DiagonalCost
					: 1f;

				float cost = m_costs[currentIndex] + stepCost;
				if (cost >= m_costs[nextIndex])
					continue;

				m_costs[nextIndex] = cost;
				m_parents[nextIndex] = currentIndex;

				if (!m_isOpen[nextIndex]) {
					m_open.Add(nextIndex);
					m_isOpen[nextIndex] = true;
				}
			}
		}

		return false;
	}

	private void ResetSearch(int count) {

		m_open.Clear();

		if (m_costs.Length != count) {
			m_costs = new float[count];
			m_parents = new int[count];
			m_closed = new bool[count];
			m_isOpen = new bool[count];
		}

		for (int i = 0; i < count; i++) {
			m_costs[i] = float.PositiveInfinity;
			m_parents[i] = -1;
			m_closed[i] = false;
			m_isOpen[i] = false;
		}
	}

	private int FindBestOpenIndex(Vector2Int destination, int width) {

		int bestIndex = 0;
		float bestScore = float.PositiveInfinity;
		float bestDistance = float.PositiveInfinity;

		for (int i = 0; i < m_open.Count; i++) {

			int index = m_open[i];
			float distance = Vector2Int.Distance(ToPosition(index, width), destination);
			float score = m_costs[index] + distance;

			if (score < bestScore || (score == bestScore && distance < bestDistance)) {
				bestIndex = i;
				bestScore = score;
				bestDistance = distance;
			}
		}

		return bestIndex;

	}

	private bool TryReconstruct(
		int originIndex,
		int destinationIndex,
		int width,
		List<Vector2Int> results) {

		int current = destinationIndex;

		for (int remaining = m_parents.Length; remaining > 0; remaining--) {

			if (current < 0 || current >= m_parents.Length)
				break;

			results.Add(ToPosition(current, width));

			if (current == originIndex) {
				results.Reverse();
				return true;
			}

			current = m_parents[current];
		}

		results.Clear();
		return false;

	}

	private static int ToIndex(Vector2Int position, int width) {
		return position.x + position.y * width;
	}

	private static Vector2Int ToPosition(int index, int width) {
		return new Vector2Int(index % width, index / width);
	}

}
