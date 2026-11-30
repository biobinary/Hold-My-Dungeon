using System;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

[DisallowMultipleComponent]
public class UnitLifeStateHandler : MonoBehaviour<CombatManager> {

	[Header("Dependencies")]
	[SerializeField] private Unit m_unit;
	[SerializeField] private UnitHurtbox m_unitHurtbox;
	[SerializeField] private UnitLifeStateAnimator m_deathAnimator;

	[Header("Death Settings")]
	[SerializeField, Min(0f)] private float m_destroyDelay = 60f;

	[Header("Gameplay Components To Suspend")]
	[SerializeField] private List<Collider> m_gameplayColliders = new();
	[SerializeField] private List<Behaviour> m_gameplayBehaviours = new();

	private readonly List<Collider> m_suspendedColliders = new();
	private readonly List<Behaviour> m_suspendedBehaviours = new();

	private CombatManager m_combatManager;

	private bool m_hasStarted;
	private bool m_hurtboxWasEnabled;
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
		
			Debug.LogError(
				"UnitDeathHandler requires a Unit with assigned health and injected combat/selection services.", 
				this
			);
			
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
		
		if (m_unit == null || state != m_unit.LifeState || state == m_lastHandledState)
			return;

		m_lastHandledState = state;

		if (state == UnitLifeState.Dead)
			Destroy(m_unit.gameObject, m_destroyDelay);

		if (state == UnitLifeState.Normal) {
			RecoverFromKnockdown();
			return;
		}

		bool isKnockdown = state == UnitLifeState.Knockdown;
		if (isKnockdown)
			m_hurtboxWasEnabled = m_unitHurtbox != null && m_unitHurtbox.IsEnabled;

		RunLifeStateStep(StopMotor);
		RunLifeStateStep(() => m_unit.UnitAbilityAnimator?.CancelPrepare());
		RunLifeStateStep(() => m_unit.UnitAbilityAnimator?.InterruptCast());

		if (m_unit.LifeState != state)
			return;

		RunLifeStateStep(SuspendConfiguredComponents);
		RunLifeStateStep(() => {
			m_combatManager.UnregisterParticipant(m_unit);
		});

		if (m_unit.LifeState != state)
			return;

		if (m_deathAnimator != null)
			RunLifeStateStep(() => {
				m_deathAnimator.Play(isKnockdown);
			});

		if (m_unitHurtbox != null)
			RunLifeStateStep(() => {
				m_unitHurtbox.SetEnabled(isKnockdown);
			});

	}

	private void RecoverFromKnockdown() {

		if (m_unitHurtbox != null)
			RunLifeStateStep(() => {
				m_unitHurtbox.SetEnabled(m_hurtboxWasEnabled);
			});

		RunLifeStateStep(RestoreSuspendedComponents);

		if (m_deathAnimator != null)
			RunLifeStateStep(m_deathAnimator.Recover);

		RunLifeStateStep(() => {
			m_combatManager.RegisterParticipant(m_unit);
		});

	}

	private void RestoreSuspendedComponents() {

		foreach (Collider collider in m_suspendedColliders) {
			if (collider != null)
				collider.enabled = true;
		}
		
		m_suspendedColliders.Clear();

		foreach (Behaviour behaviour in m_suspendedBehaviours) {
			if (behaviour != null)
				behaviour.enabled = true;
		}
		
		m_suspendedBehaviours.Clear();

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
			
				if (collider == null || !collider.enabled)
					continue;

				if (m_unit.IsKnockdown)
					m_suspendedColliders.Add(collider);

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
			behaviour is UnitLifeStateHandler || behaviour is Animator ||
			behaviour is ActionExecutor) {
			Debug.LogWarning("UnitDeathHandler cannot suspend a core unit component, visual Animator or shared ActionExecutor.", this);
			return;
		}

		if (!behaviour.enabled)
			return;

		if (m_unit.IsKnockdown)
			m_suspendedBehaviours.Add(behaviour);

		behaviour.enabled = false;
	
	}

	private void RunLifeStateStep(Action lifetimeStep) {
		
		try {
			lifetimeStep();

		} catch (Exception exception) {
			Debug.LogException(exception, this);

		}

	}

}
