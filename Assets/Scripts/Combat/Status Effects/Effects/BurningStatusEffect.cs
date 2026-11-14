using UnityEngine;

[CreateAssetMenu(
    fileName = "BurningStatusEffect", 
    menuName = "Combat/Status Effects/Burning")]
public class BurningStatusEffect : StatusEffectDefinition {

    [SerializeField] private int m_damagePerStack = 2;

	public override void OnTurnStart(StatusEffectInstance effect) {
		
		int damage = m_damagePerStack;

		if (effect.Owner == null)
			return;

		UnitHealth health = effect.Owner.UnitHealth;
		if (health == null) 
			return;

		health.TakeDamage(damage);

	}

}
