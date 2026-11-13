using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileAbilityDefinition", menuName = "Abilities/Definition/Projectile")]
public class ProjectileAbilityDefinition : AbilityDefinition {

	[Header("Projectile Properties")]
	[SerializeField] private Projectile m_projectilePrefab;
	[SerializeField] private ProjectileConfiguration m_projectileConfiguration;
	[SerializeField] private int m_baseDamage = 10;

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
			abilityVFXController,
			m_baseDamage
		);
		
		return new CastAction(
			projectileAction, 
			AnimationData, 
			abilityVFXController, 
			this
		);

	}

}
