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

	private MovementPlan m_preparedPlan;

	public MoveAction(
		GridSystem gridSystem, 
		Unit actor, 
		UnitMotor motor, 
		Vector3 destination) {

		m_gridSystem = gridSystem ?? throw new ArgumentNullException(nameof(gridSystem));
		m_actor = actor;
		m_motor = motor;
		m_destination = destination;

	}

	private bool IsUnitMotorValid() {

		if (m_actor == null || !m_actor.isActiveAndEnabled)
			return false;

		if (!m_actor.IsAlive || m_actor.IsKnockdown)
			return false;

		if (m_motor == null || !m_motor.isActiveAndEnabled || m_motor.Controller == null)
			return false;

		return true;

	}

	public bool TryPrepare() {

		m_preparedPlan = null;

		if (!IsUnitMotorValid())
			return false;

		if (!m_gridSystem.TryGetGridPosition(m_destination, out Vector2Int destination))
			return false;

		UnitMotor motor = m_actor.UnitMotor;
		MovementPlanner planner = m_gridSystem.Planner;
		
		return planner.TryCreatePathPlan(
			m_actor, 
			motor.Controller, 
			destination, 
			out m_preparedPlan, 
			out TraversalQueryResult result
		);

	}

	public IEnumerator Execute() {

		if (!IsUnitMotorValid())
			yield break;

		MovementPlan plan = m_preparedPlan
			?? throw new InvalidOperationException("Prepare the move before executing it.");
		
		m_preparedPlan = null;

		IEnumerator arrival = null;
		try {

			m_motor.Move(plan.Waypoints);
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
