using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LightningEidolonArea : PersistentArea {

    [Header("References")]
    [SerializeField] private AreaRingIndicator m_areaRingIndicator;
	[SerializeField] private Animator m_eidolonAnimator;
	[SerializeField] private GameObject m_eidolonGameObject;

	[Header("Settings")]
	[SerializeField, Min(0f)] private float m_attackDamageDelay = 0.25f;
	[SerializeField] private Dictionary<UnitFaction, Color> m_areaIndicatorColor = new();

	[Header("VFX")]
	[SerializeField] private GameObject m_electricAttackEffect;
    [SerializeField] private GameObject m_electricImpactEffect;
	[SerializeField] private GameObject m_teleportEffect;

	private readonly int m_attackTriggerParam = 
		Animator.StringToHash("Attack");

	private int m_damagePerTick;
	
	private GridSystem m_occupancyGrid;
	private GridObject m_blockedCell;

	internal bool TrySummon(
		LightningEidolonAbilityDefinition ability, 
		Unit caster, 
		GridObject cell, 
		float radiusWorld) {

		if (m_blockedCell != null)
			return false;

		GridSystem grid = caster.GridSystem;
		if (!grid.TryBlockCell(cell, this))
			return false;

		m_occupancyGrid = grid;
		m_blockedCell = cell;
		m_damagePerTick = ability.DamagePerTick;

		bool initialized = false;
		
		try {
			if (!TryInitialize(ability, caster, radiusWorld))
				return false;

			ApplyAreaRingColor(caster.UnitFaction);

			initialized = true;
			return true;

		} finally {
			if (!initialized)
				ReleaseCell();

		}

	}

	protected override void OnDisable() {
		ReleaseCell();
		base.OnDisable();
	}

	private void ReleaseCell() {

		if (m_blockedCell == null)
			return;

		m_occupancyGrid.ReleaseCellBlock(m_blockedCell, this);
		m_blockedCell = null;
		m_occupancyGrid = null;

	}

	protected override void ApplyScaleFactor(float scaleFactor, float radiusWorld) {
		if (m_areaRingIndicator != null)
			m_areaRingIndicator.SetRadius(radiusWorld);
	}

	private void ApplyAreaRingColor(UnitFaction faction) {

		if (m_areaRingIndicator == null || m_areaRingIndicator.Radius <= 0f)
			return;

		if (m_areaIndicatorColor == null || !m_areaIndicatorColor.TryGetValue(faction, out Color color))
			return;

		m_areaRingIndicator.SetTargetColor(color);

	}

	protected override void ApplyEffect(PersistentAreaTrigger trigger, IReadOnlyList<Unit> units) {
		PlayAttack(units);
	}

	private void PlayAttackAnimation() {

		if (m_eidolonAnimator == null || !m_eidolonAnimator.isActiveAndEnabled)
			return;

		if (m_eidolonAnimator.runtimeAnimatorController == null || 
			m_eidolonAnimator.layerCount == 0)
			return;

		if (m_eidolonAnimator.IsInTransition(0))
			return;

		if (!m_eidolonAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"))
			return;

		m_eidolonAnimator.SetTrigger(m_attackTriggerParam);

	}

	private void PlayAttack(IReadOnlyList<Unit> units) {
		
		PlayAttackAnimation();

		if (m_attackDamageDelay <= 0f) {
			ApplyAttackDamage(units);
			return;
		}

		StartCoroutine(
			ApplyAttackDamageAfterDelay(new List<Unit>(units))
		);

	}

	private IEnumerator ApplyAttackDamageAfterDelay(IReadOnlyList<Unit> targets) {

		foreach (Unit target in targets) {
			
			if(target != null)
				PlayElectricAttack(target);

		}

		yield return new WaitForSeconds(m_attackDamageDelay);
		
		ApplyAttackDamage(targets);

	}

	private void ApplyAttackDamage(IReadOnlyList<Unit> targets) {
		
		foreach (Unit unit in targets) {

			if (!CanAffectTarget(unit))
				continue;

			DamageContext damage = new(
				Caster,
				unit,
				DamageType.None,
				m_damagePerTick,
				isProjectile: false
			);

			DamageResolver.Resolve(damage);

			if (unit != null)
				PlayElectricImpact(unit);

		}

	}

	private void PlayElectricAttack(Unit unit) {
		
		if (m_electricAttackEffect == null || VFXRuntime == null)
			return;

		Vector3 position = unit.TryGetComponent(out UnitVFXAnchors anchors)
			? anchors.Caster.position
			: unit.transform.position;

		VFXRuntime.Play(new VFXSpawnRequest(
			m_electricAttackEffect,
			position,
			Quaternion.identity,
			Vector3.one
		));

	}

	private void PlayElectricImpact(Unit unit) {
		
		if (m_electricImpactEffect == null || VFXRuntime == null)
			return;

		Vector3 position = unit.TryGetComponent(out UnitVFXAnchors anchors)
			? anchors.CasterBody.position
			: unit.transform.position;

		VFXRuntime.Play(new VFXSpawnRequest(
			m_electricImpactEffect,
			position,
			Quaternion.identity,
			Vector3.one
		));
	
	}

	protected override Tween CreateExpireTween(float duration) {

		if (duration <= 0f)
			return null;

		Vector3 targetScale = transform.localScale;
		targetScale.y = 0f;

		return transform
			.DOScale(targetScale, duration)
			.SetEase(Ease.Linear).
			OnComplete(() => {
				m_eidolonGameObject.SetActive(false);
				PlayTeleportEffect();
			});

	}

	private void PlayTeleportEffect() {

		if (m_teleportEffect == null || VFXRuntime == null)
			return;

		VFXRuntime.Play(new VFXSpawnRequest(
			m_teleportEffect,
			transform.position,
			Quaternion.identity,
			Vector3.one
		));

	}

}
