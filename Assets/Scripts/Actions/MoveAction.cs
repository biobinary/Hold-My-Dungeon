using System;
using System.Collections;
using UnityEngine;

public class MoveAction : IUnitAction {

	public Unit Actor => m_actor;
	public int APCost => m_preparedPlan != null
		? m_preparedPlan.APCost
		: throw new InvalidOperationException("Prepare the move before reading its AP cost.");

	private readonly GridSystem m_gridSystem;
	private readonly Unit m_actor;
	private readonly UnitMotor m_motor;
	private readonly Vector3 m_destination;
	private readonly MovementQuery m_movementQuery;
	private readonly MovementPlanner m_movementPlanner;
	private MovementPlan m_preparedPlan;

	public MoveAction(
		GridSystem gridSystem,
		Unit actor,
		UnitMotor motor,
		Vector3 destination)
		: this(gridSystem, actor, motor, destination, new MovementQuery(gridSystem)) {
	}

	public MoveAction(
		GridSystem gridSystem,
		Unit actor,
		UnitMotor motor,
		Vector3 destination,
		MovementQuery movementQuery) {

		m_gridSystem = gridSystem ?? throw new ArgumentNullException(nameof(gridSystem));
		m_actor = actor;
		m_motor = motor;
		m_destination = destination;
		m_movementQuery = movementQuery ?? throw new ArgumentNullException(nameof(movementQuery));
		
		if (!ReferenceEquals(m_movementQuery.GridSystem, m_gridSystem))
			throw new ArgumentException("MovementQuery must use the action's GridSystem.", nameof(movementQuery));

		m_movementPlanner = new MovementPlanner(m_movementQuery);

	}

	private bool IsUnitMotorValid() {

		if (m_actor == null || !m_actor.isActiveAndEnabled)
			return false;

		if (!m_actor.IsAlive || m_actor.IsKnockdown)
			return false;

		if (m_motor == null || !m_motor.isActiveAndEnabled)
			return false;

		return true;

	}

	public bool TryPrepare() {

		m_preparedPlan = null;

		if (!IsUnitMotorValid())
			return false;

		if (!m_gridSystem.TryGetGridPosition(m_destination, out Vector2Int destination))
			return false;

		return m_movementPlanner.TryCreatePlan(m_actor, destination, out m_preparedPlan, out _);

	}

	public IEnumerator Execute() {

		if (!IsUnitMotorValid())
			yield break;

		MovementPlan plan = m_preparedPlan
			?? throw new InvalidOperationException("Prepare the move before executing it.");
		
		m_preparedPlan = null;

		IEnumerator arrival = null;
		try {

			// TODO (Motor): follow all waypoints once the planner can produce actual routes.
			m_motor.Move(plan.DestinationPosition);
			arrival = m_motor.WaitUntilArrived();

			while (IsUnitMotorValid() && arrival.MoveNext())
				yield return arrival.Current;

		} finally {

			if (m_motor != null)
				m_motor.Stop();

			(arrival as IDisposable)?.Dispose();

		}

	}

}
