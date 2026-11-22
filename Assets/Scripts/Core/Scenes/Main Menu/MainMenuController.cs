using System.Collections;
using Sisus.Init;
using UnityEngine;

public class MainMenuController : MonoBehaviour<SceneLoader> {

	[Header("References")]
	[SerializeField] private MainMenuPresenter m_mainMenuPresenter;
	[SerializeField] private MainMenuCutscene m_cutscene;

	private SceneLoader m_sceneLoader;
	private Coroutine m_sceneWaitRoutine;

	protected override void Init(SceneLoader sceneLoader) {
		m_sceneLoader = sceneLoader;
	}

	private void OnEnable() {
		
		if (m_mainMenuPresenter == null || m_cutscene == null) {
			
			Debug.LogError(
				"Assign the main menu presenter and cutscene.", 
				this
			);

			return;

		}

		m_sceneWaitRoutine = StartCoroutine(
			PlayIntroductionWhenSceneOpens()
		);

	}

	private void OnDisable() {

		if (m_sceneWaitRoutine == null)
			return;

		StopCoroutine(m_sceneWaitRoutine);
		m_sceneWaitRoutine = null;

	}

	private IEnumerator PlayIntroductionWhenSceneOpens() {
		
		var waitUntilOpen = new WaitUntil(IsSceneReady);
		
		do {
			yield return waitUntilOpen;
			yield return null;

		} while (!IsSceneReady());

		m_sceneWaitRoutine = null;
		if (m_cutscene != null)
			m_cutscene.PlayIntroduction(HandleIntroductionCompleted);

	}

	private bool IsSceneReady() {
		
		if (m_sceneLoader == null || m_sceneLoader.IsLoading)
			return false;

		return m_sceneLoader.IsSceneOpen;

	}

	private void HandleIntroductionCompleted() {
		
		if (!isActiveAndEnabled || !IsSceneReady())
			return;

		if (m_mainMenuPresenter != null)
			m_mainMenuPresenter.FadeIn();

	}

}
