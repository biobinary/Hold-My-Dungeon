using UnityEngine;
using Sisus.Init;

[Service]
public sealed class CameraFocusController {

    private PlayerCameraController m_cameraController;

    public void RegisterCamera(PlayerCameraController cameraController) {

        if (cameraController == null)
            return;

        if (!cameraController.isActiveAndEnabled)
            return;

        if (cameraController == m_cameraController)
            return;

        m_cameraController = cameraController;

    }

    public void UnregisterCamera(PlayerCameraController cameraController) {

		if (cameraController == null)
			return;

		if (!cameraController.isActiveAndEnabled)
			return;

		if (cameraController == m_cameraController)
			return;


        m_cameraController = null;

	}

    public void SetFollowTarget(Transform followTarget) {

        if (m_cameraController == null || !m_cameraController.isActiveAndEnabled)
            return;

        m_cameraController.SetFollowTarget(followTarget);

    }

}
