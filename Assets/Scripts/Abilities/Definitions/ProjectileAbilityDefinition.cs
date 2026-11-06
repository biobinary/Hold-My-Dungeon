using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileAbilityDefinition", menuName = "Abilities/Definition/Projectile")]
public class ProjectileAbilityDefinition : AbilityDefinition {

	[SerializeField] private Projectile m_projectilePrefab;
	[SerializeField] private ProjectileConfiguration m_projectileConfiguration;

	public override IUnitAction CreateAction(Unit caster, AbilityTarget target) {
		
		IUnitAction projectileAction = new ProjectileAction(
			caster,
			APCost,
			target,
			m_projectilePrefab,
			m_projectileConfiguration
		);
		
		return new CastAction(projectileAction, AnimationData);

	}

}
