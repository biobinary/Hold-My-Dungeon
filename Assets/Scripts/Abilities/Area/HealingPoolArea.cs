using UnityEngine;

public sealed class HealingPoolArea : PersistentArea {

	[Header("Healing Pool Settings")]
	[SerializeField, Min(0)] private int m_healAmount = 10;

	[Header("Healing VFX")]
	[SerializeField] private GameObject m_healigVFX;

	protected override bool AffectsKnockedDownUnits => true;

	protected override void OnUnitStay(Unit unit) {
		unit.UnitHealth.Heal(m_healAmount);
		PlayHealingVFX(unit);
	}

	protected override void OnUnitPhaseStart(Unit unit, int phase) {
		unit.UnitHealth.Heal(m_healAmount); 
		PlayHealingVFX(unit);
	}

	private void PlayHealingVFX(Unit unit) {

		if (m_healigVFX == null)
			return;

		UnitVFXAnchors anchors = unit.GetComponent<UnitVFXAnchors>();

		if (anchors == null)
			return;

		AbilityVFXContext resolvedUnitContext = anchors.CreateContext();

		VFXSpawnRequest spawnRequest = new VFXSpawnRequest(
			m_healigVFX,
			resolvedUnitContext.Actor.position,
			Quaternion.identity,
			Vector3.one,
			null
		);

		VFXRuntime.Play(spawnRequest);

	}

}
