using UnityEngine;

[CreateAssetMenu(fileName = "SpinAbilityDefinition", menuName = "Abilities/Definition/Spin")]
public class SpinAbilityDefinition : AbilityDefinition {

	[SerializeField] private float m_spinDuration = 1.0f;

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null) {
		
		return new SpinAction(
			caster, 
			APCost,
			m_spinDuration,
			this,
			target
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		abilityEffects = default;
		return true;
	}

}
