using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "LightningEidolonAbilityDefinition", menuName = "Abilities/Definition/Lightning Eidolon")]
public sealed class LightningEidolonAbilityDefinition : AbilityDefinition {

	[Header("Lightning Eidolon Settings")]
	[SerializeField] private LightningEidolonArea m_eidolonPrefab;
	[SerializeField, Min(1)] private int m_damagePerTick = 5;

	internal int DamagePerTick => Mathf.Max(1, m_damagePerTick);

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		IUnitAction summonAction = new SummonAction(
			caster, 
			this, 
			target.GridCell,
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);
		
		return new CastAction(
			summonAction, 
			AnimationData, 
			abilityVFXController, 
			this,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		abilityEffects = default;
		return false;
	}

	private sealed class SummonAction : IUnitAction {

		private readonly LightningEidolonAbilityDefinition m_definition;
		private readonly GridObject m_cell;
		private readonly AbilityVFXController m_abilityVFXController;
		private readonly AbilitySFXController m_abilitySFXController;

		public Unit Actor { get; }
		public int APCost => m_definition.APCost;

		public SummonAction(
			Unit actor, 
			LightningEidolonAbilityDefinition definition, 
			GridObject cell,
			AbilityVFXController abilityVFXController = null,
			AbilitySFXController abilitySFXController = null) {
			
			Actor = actor;
			m_definition = definition;
			m_abilityVFXController = abilityVFXController;
			m_abilitySFXController = abilitySFXController;
			m_cell = cell;
		
		}

		public bool TryPrepare() {

			LightningEidolonArea prefab = m_definition.m_eidolonPrefab;
			if (prefab == null || !prefab.enabled || !prefab.gameObject.activeSelf)
				return false;

			AbilityTargetRules rules = m_definition.TargetRules;
			if (rules == null || rules.Relation != AbilityTargetRelation.Enemy)
				return false;

			return AbilityTargetValidator.IsGridCellValid(
				m_definition, 
				Actor, 
				m_cell
			);

		}

		public IEnumerator Execute() {

			if (!TryPrepare())
				yield break;

			GridSystem grid = Actor.GridSystem;
			if (!grid.TryGetWorldPosition(m_cell.gridPosition, out Vector3 center))
				yield break;

			float radiusWorld = m_definition.ImpactRadius;
			if (m_definition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance)
				radiusWorld *= grid.GetCellSize();

			UnitVFXAnchors anchors = Actor.GetComponent<UnitVFXAnchors>();
			AbilityVFXContext casterContext =
				anchors != null ? anchors.CreateContext() : default;

			if (m_abilityVFXController != null) {

				AbilityVFXContext releaseConntext = casterContext.WithImpact(
					center,
					Vector3.up,
					radiusWorld
				);

				m_abilityVFXController.PlayRelease(
					m_definition.VFXProfile,
					releaseConntext
				);

			}

			LightningEidolonArea prefab = m_definition.m_eidolonPrefab;
			LightningEidolonArea area = Instantiate(
				prefab, 
				center, 
				prefab.transform.rotation
			);

			bool initialized = false;
			
			try {
				initialized = area.TrySummon(m_definition, Actor, m_cell, radiusWorld);
			
			} finally {
				if (!initialized)
					Destroy(area.gameObject);
			
			}

			if (initialized) {
				m_abilitySFXController?.PlayImpact(
					m_definition.SFXProfile,
					center,
					area != null ? area.transform : null
				);
			}

		}

	}

}
