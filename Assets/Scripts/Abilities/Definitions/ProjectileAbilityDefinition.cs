using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileAbilityDefinition", menuName = "Abilities/Definition/Projectile")]
public class ProjectileAbilityDefinition : AbilityDefinition {

	[Header("Projectile Properties")]
	[SerializeField] private Projectile m_projectilePrefab;
	[SerializeField] private ProjectileConfiguration m_projectileConfiguration;

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		AbilityVFXController abilityVFXController = null) {
		
		IUnitAction projectileAction = new ProjectileAction(
			caster,
			this,
			target,
			m_projectilePrefab,
			m_projectileConfiguration,
			abilityVFXController
		);
		
		return new CastAction(
			projectileAction, 
			AnimationData, 
			abilityVFXController, 
			this
		);

	}

}
