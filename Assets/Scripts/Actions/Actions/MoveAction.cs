using System;
using System.Collections;
using UnityEngine;

public class MoveAction : IUnitAction {

	private const float MinimumHorizontalProgress = 0.05f;
	private const double StallTimeoutSeconds = 2.0;
	private const double MinimumTravelTimeoutSeconds = 10.0;
	private const double ExpectedTravelTimeMultiplier = 4.0;
	private const double TravelTimeGraceSeconds = 5.0;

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
		Vector3 destination) {
		
		m_gridSystem = gridSystem ?? throw new ArgumentNullException(nameof(gridSystem));
		m_actor = actor;
		m_motor = actor.UnitMotor;
		m_destination = destination;

	}

	private bool IsUnitMotorValid() {

		if (m_actor == null || !m_actor.isActiveAndEnabled)
			return false;

		if (!m_actor.IsAlive || m_actor.IsKnockdown)
			return false;

		if (m_motor == null || !m_motor.isActiveAndEnabled || m_motor.Controller == null)
			return false;

		return m_motor.Controller.enabled;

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

		if (!m_gridSystem.TryReserveMovement(plan))
			yield break;

		IEnumerator arrival = null;
		
		try {

			m_motor.Move(plan.Waypoints);
			arrival = m_motor.WaitUntilArrived();

			double startedAt = Time.timeAsDouble;
			double travelDeadline = startedAt + GetTravelTimeLimit(plan);
			double lastProgressAt = startedAt;
			
			Vector3 lastProgressPosition = m_motor.Controller.transform.position;

			while (IsUnitMotorValid() && m_gridSystem.OwnsMovementReservation(plan) && arrival.MoveNext()) {
			
				double now = Time.timeAsDouble;
				
				Vector3 position = m_motor.Controller.transform.position;
				Vector3 displacement = position - lastProgressPosition;
				
				displacement.y = 0f;
				
				if (displacement.sqrMagnitude >= MinimumHorizontalProgress * MinimumHorizontalProgress) {
					lastProgressPosition = position;
					lastProgressAt = now;
				}

				if (now - lastProgressAt >= StallTimeoutSeconds) {
				
					Debug.LogWarning(
						$"Move for {m_actor.name} stalled before reaching cell {plan.Destination}.", 
						m_actor
					);
					
					yield break;

				}

				if (now >= travelDeadline) {
					
					Debug.LogWarning(
						$"Move for {m_actor.name} exceeded the travel time limit for cell {plan.Destination}.", 
						m_actor
					);
					
					yield break;

				}

				yield return arrival.Current;

			}

		} finally {

			try {
				if (m_motor != null)
					m_motor.Stop();

				(arrival as IDisposable)?.Dispose();

				if (m_actor != null && m_gridSystem.OwnsMovementReservation(plan))
					m_actor.SyncGridPosition();

			} finally {
				m_gridSystem.ReleaseMovementReservation(plan);
			}

		}

	}

	private double GetTravelTimeLimit(MovementPlan plan) {
		
		float maxSpeed = m_motor.MaxSpeed;
		
		if (!(maxSpeed > 0f) || float.IsInfinity(maxSpeed))
			return MinimumTravelTimeoutSeconds;

		double expectedTravelTime = plan.WorldDistance / (double)maxSpeed;
		
		return Math.Max(
			MinimumTravelTimeoutSeconds,
			expectedTravelTime * ExpectedTravelTimeMultiplier + TravelTimeGraceSeconds);

	}

}
