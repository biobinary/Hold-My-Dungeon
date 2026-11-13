using UnityEngine;

[DisallowMultipleComponent]
public class ProjectileVisual : MonoBehaviour {

	private AbilityVFXController m_vfxController;
	private AbilityVFXProfile m_vfxProfile;
	private AbilityVFXContext m_vfxContext;

	private bool m_impactVFXPlayed;

	public void ConfigureImpactVFX(
		AbilityVFXController controller, 
		AbilityVFXProfile profile, 
		AbilityVFXContext context) {
		
		m_vfxController = controller;
		m_vfxProfile = profile;
		m_vfxContext = context;

		m_impactVFXPlayed = false;

	}

	public void PlayImpactVFX(Vector3 position, Vector3 normal) {
		
		if (m_impactVFXPlayed)
			return;

		m_impactVFXPlayed = true;

		if (m_vfxController == null ||
			m_vfxProfile == null) {
			return;
		}

		AbilityVFXContext impactContext =
			m_vfxContext.WithImpact(
				position,
				normal
			);

		m_vfxController.PlayImpact(
			m_vfxProfile,
			impactContext
		);

	}

}
