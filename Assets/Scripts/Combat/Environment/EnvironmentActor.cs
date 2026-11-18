using Sisus.Init;
using System.Collections;

public interface IEnvironmentActor {
	IEnumerator ExecuteTurn();
}

public abstract class EnvironmentActor : 
	MonoBehaviour<GridSystem, CameraFocusController>, IEnvironmentActor {

	protected GridSystem m_gridSystem;
	protected CameraFocusController m_cameraFocusController;

	protected override void Init(
		GridSystem gridSystem, 
		CameraFocusController cameraFocusController) {
		
		m_gridSystem = gridSystem;
		m_cameraFocusController = cameraFocusController;

	}

	public abstract IEnumerator ExecuteTurn();

}
