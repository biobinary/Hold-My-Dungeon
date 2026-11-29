using System.Collections.Generic;
using UnityEngine;

public sealed class HealingPoolArea : PersistentArea {

	[Header("Healing Pool Settings")]
	[SerializeField, Min(0)] private int m_healAmount = 10;

	[Header("Healing VFX")]
	[SerializeField] private GameObject m_healigVFX;

	protected override bool AffectsKnockedDownUnits => true;

	protected override void ApplyEffect(PersistentAreaTrigger trigger, IReadOnlyList<Unit> units) {

		foreach (Unit unit in units) {
		
			if (!CanAffectTarget(unit))
				continue;

			unit.UnitHealth.Heal(m_healAmount);
			PlayHealingVFX(unit);

		}

	}

	private void PlayHealingVFX(Unit unit) {

		if (m_healigVFX == null || VFXRuntime == null)
			return;

		Vector3 position = unit.TryGetComponent(out UnitVFXAnchors anchors)
			? anchors.Caster.position
			: unit.transform.position;

		VFXSpawnRequest spawnRequest = new VFXSpawnRequest(
			m_healigVFX,
			position,
			Quaternion.identity,
			Vector3.one,
			null
		);

		VFXRuntime.Play(spawnRequest);

	}

}
