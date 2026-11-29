using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Phase Shift", menuName = "Combat/Status Effects/Phase Shift")]
public sealed class PhaseShiftStatusEffect : StatusEffectDefinition {

	[Header("Phase Shift Settings")]
	[SerializeField, Min(1)] private int m_radius = 2;

	[Header("VFX")]
	[SerializeField] private GameObject m_arrivalVFXPrefab;

	private static readonly System.Random s_random = new();

	public override bool IsCombatOnly => true;

	public override bool CanApplyTo(Unit target) {

		if (target == null || m_radius < 1 || !target.IsOnGrid)
			return false;

		if (target.UnitFaction is not (UnitFaction.Player or UnitFaction.Enemy))
			return false;

		UnitMotor motor = target.UnitMotor;
		if (motor == null || !motor.isActiveAndEnabled)
			return false;

		return motor.Controller != null && motor.Controller.enabled;

	}

	public override void OnExpired(StatusEffectInstance effect) {

		Unit owner = effect.Owner;
		if (!CanApplyTo(owner))
			return;

		GridSystem grid = owner.GridSystem;
		Vector2Int origin = owner.GridPosition;
		if (!grid.IsValidGridPosition(origin))
			return;

		int minX = origin.x - Mathf.Min(origin.x, m_radius);
		int maxX = origin.x + Mathf.Min(grid.GetWidth() - 1 - origin.x, m_radius);
		int minY = origin.y - Mathf.Min(origin.y, m_radius);
		int maxY = origin.y + Mathf.Min(grid.GetHeight() - 1 - origin.y, m_radius);
		long radiusSquared = (long)m_radius * m_radius;
		
		List<Vector2Int> candidates = new();

		for (int x = minX; x <= maxX; x++) {
			for (int y = minY; y <= maxY; y++) {
				Vector2Int cell = new(x, y);
				if (cell == origin)
					continue;

				long dx = x - origin.x;
				long dy = y - origin.y;
				if (dx * dx + dy * dy <= radiusSquared)
					candidates.Add(cell);
			}
		}

		for (int remaining = candidates.Count; remaining > 0; remaining--) {
			
			int index = s_random.Next(remaining);
			Vector2Int candidate = candidates[index];
			candidates[index] = candidates[remaining - 1];

			if (!grid.TryRelocateUnit(owner, candidate))
				continue;

			PlayArrivalVFX(owner);
			return;

		}

	}

	private void PlayArrivalVFX(Unit owner) {

		if (m_arrivalVFXPrefab == null || owner == null)
			return;

		UnitStatusEffects statusEffects = owner.UnitStatusEffects;
		if (statusEffects != null && statusEffects.TryGetComponent(out UnitStatusEffectVFX visual))
			visual.PlayOneShot(m_arrivalVFXPrefab);

	}

}
