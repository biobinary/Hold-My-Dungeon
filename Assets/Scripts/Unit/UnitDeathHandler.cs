using System;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

[DisallowMultipleComponent]
public class UnitDeathHandler : MonoBehaviour<CombatManager> {

	[Header("Dependencies")]
	[SerializeField] private Unit m_unit;
	[SerializeField] private UnitHurtbox m_unitHurtbox;
	[SerializeField] private UnitDeathAnimator m_deathAnimator;

	[Header("Gameplay Components To Suspend")]
	[SerializeField] private List<Collider> m_gameplayColliders = new();
	[SerializeField] private List<Behaviour> m_gameplayBehaviours = new();

	private CombatManager m_combatManager;

	private bool m_hasStarted;
	private UnitLifeState m_lastHandledState = UnitLifeState.Normal;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	private void OnEnable() {

		bool isUnitValid = (
			m_unit != null && 
			m_unit.UnitHealth != null
		);

		bool isServicesValid = ( m_combatManager != null );

		if (!isUnitValid || !isServicesValid) {
			Debug.LogError("UnitDeathHandler requires a Unit with assigned health and injected combat/selection services.", this);
			enabled = false;
			return;
		}

		m_unit.OnLifeStateChanged += HandleLifeStateChanged;

		if (m_hasStarted)
			HandleLifeStateChanged(m_unit.LifeState);

	}

	private void Start() {
		
		m_hasStarted = true;

		if (m_unit != null)
			HandleLifeStateChanged(m_unit.LifeState);
	
	}

	private void OnDisable() {
		
		if (!ReferenceEquals(m_unit, null))
			m_unit.OnLifeStateChanged -= HandleLifeStateChanged;

	}

	private void HandleLifeStateChanged(UnitLifeState state) {
		
		if (m_unit == null || state != m_unit.LifeState ||
			state == UnitLifeState.Normal || state == m_lastHandledState)
			return;

		m_lastHandledState = state;

		RunCleanup(StopMotor);
		RunCleanup(() => m_unit.UnitAbilityAnimator?.CancelPrepare());
		RunCleanup(() => m_unit.UnitAbilityAnimator?.InterruptCast());
		RunCleanup(SuspendConfiguredComponents);
		RunCleanup(() => m_combatManager.UnregisterParticipant(m_unit));

		// Cleanup callbacks may have advanced Knockdown to Dead synchronously.
		if (m_unit.LifeState != state)
			return;

		bool isKnockdown = state == UnitLifeState.Knockdown;
		if (m_deathAnimator != null)
			RunCleanup(() => m_deathAnimator.Play(isKnockdown));

		if (m_unitHurtbox != null)
			RunCleanup(() => m_unitHurtbox.SetEnabled(isKnockdown));

		// Action cleanup and ticket release remain owned by the action/executor.
		// TODO (Game over): when all Players on the active level are knocked down,
		// call FinalizeDeath() on them and handle game over in the level flow.

	}

	private void StopMotor() {
		
		UnitMotor motor = m_unit.UnitMotor;
		if (motor == null)
			return;

		motor.Stop();
		SuspendBehaviour(motor);

	}

	private void SuspendConfiguredComponents() {
		
		if (m_gameplayColliders != null) {
		
			foreach (Collider collider in m_gameplayColliders) {
			
				if (collider == null)
					continue;

				collider.enabled = false;

			}

		}

		if (m_gameplayBehaviours != null) {
		
			foreach (Behaviour behaviour in m_gameplayBehaviours)
				SuspendBehaviour(behaviour);
		
		}

	}

	private void SuspendBehaviour(Behaviour behaviour) {
		
		if (behaviour == null)
			return;

		if (behaviour is Unit || behaviour is UnitHealth ||
			behaviour is UnitDeathHandler || behaviour is Animator ||
			behaviour is ActionExecutor) {
			Debug.LogWarning("UnitDeathHandler cannot suspend a core unit component, visual Animator or shared ActionExecutor.", this);
			return;
		}

		behaviour.enabled = false;
	
	}

	private void RunCleanup(Action cleanup) {
		
		try {
			cleanup();

		} catch (Exception exception) {
			// A listener failure must not prevent the remaining death cleanup.
			Debug.LogException(exception, this);

		}

	}

}
