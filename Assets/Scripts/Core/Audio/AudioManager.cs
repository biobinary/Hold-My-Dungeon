using System.Collections;
using UnityEngine;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public class AudioManager : MonoBehaviour {

	[Header("Config")]
	[SerializeField] private SoundLibrary m_library;
	[SerializeField] private MusicLibrary m_musicLibrary;
	[SerializeField] private int m_poolSize = 10;
	[SerializeField] private float m_musicFadeDuration = 1.5f;

	private AudioSource[] m_pool;
	private Transform[] m_followTargets;
	private int m_poolIndex;

	private AudioSource m_musicA, m_musicB;
	private bool m_usingA = true;
	private AudioClip m_currentMusicClip;
	private float m_trackVolume = 1f;
	private float m_currentGain;
	private float m_outgoingGain;
	private Coroutine m_musicFade;

	private AudioSource CurrentMusic => m_usingA ? m_musicA : m_musicB;
	private AudioSource OutgoingMusic => m_usingA ? m_musicB : m_musicA;

	private bool m_musicEnabled = true;
	private bool m_sfxEnabled = true;

	private float m_musicVolume = 0.3f;
	private float m_sfxVolume = 1.0f;

	public bool IsMusicEnabled => m_musicEnabled;
	public bool IsSFXEnabled => m_sfxEnabled;
	public float MusicVolume => m_musicVolume;
	public float SFXVolume => m_sfxVolume;

	void Awake() {
		BuildPool();
		BuildMusicSources();
	}

	void BuildPool() {

		m_pool = new AudioSource[m_poolSize];
		m_followTargets = new Transform[m_poolSize];

		for (int i = 0; i < m_poolSize; i++) {

			var go = new GameObject($"SFX_{i}");
			go.transform.SetParent(transform);

			m_pool[i] = go.AddComponent<AudioSource>();
			m_pool[i].playOnAwake = false;

		}

	}

	AudioSource GetSource(Transform followTarget = null) {
		var src = m_pool[m_poolIndex];
		m_followTargets[m_poolIndex] = followTarget;
		m_poolIndex = (m_poolIndex + 1) % m_pool.Length;
		return src;
	}

	public void Play(string id, bool forcedPlay = false) {

		if (!m_sfxEnabled && !forcedPlay)
			return;

		if (m_library == null) {
			Debug.LogWarning("[Audio] Sound library is not assigned");
			return;
		}

		var entry = m_library.Get(id);
		if (!IsValidEntry(entry)) {
			Debug.LogWarning($"[Audio] '{id}' not found");
			return;
		}

		var src = GetSource();
		Configure(src, entry, null);

		src.Play();

	}

	public void PlayAt(string id, Vector3 position) {

		if (!m_sfxEnabled)
			return;

		if (m_library == null) {
			Debug.LogWarning("[Audio] Sound library is not assigned");
			return;
		}

		var entry = m_library.Get(id);
		if (!IsValidEntry(entry)) {
			Debug.LogWarning($"[Audio] '{id}' not found");
			return;
		}

		var src = GetSource();
		src.transform.position = position;

		Configure(src, entry, position);

		src.Play();

	}

	public void PlayAttached(string id, Transform target) {

		if (!m_sfxEnabled || target == null)
			return;

		if (m_library == null) {
			Debug.LogWarning("[Audio] Sound library is not assigned");
			return;
		}

		var entry = m_library.Get(id);
		if (!IsValidEntry(entry))
			return;

		var src = GetSource(target);
		Vector3 position = target.position;
		src.transform.position = position;

		Configure(src, entry, position);

		src.Play();

	}

	private void LateUpdate() {

		for (int i = 0; i < m_followTargets.Length; i++) {

			Transform target = m_followTargets[i];
			if (ReferenceEquals(target, null))
				continue;

			AudioSource source = m_pool[i];
			if (target == null || !source.isPlaying) {
				m_followTargets[i] = null;
				continue;
			}

			source.transform.position = target.position;

		}

	}

	bool IsValidEntry(SoundLibrary.SoundEntry entry) {
		return entry != null && entry.clips != null && entry.clips.Length > 0;
	}

	void Configure(AudioSource src, SoundLibrary.SoundEntry entry, Vector3? position) {

		src.clip = entry.clips[Random.Range(0, entry.clips.Length)];
		src.volume = entry.volume * m_sfxVolume;
		src.pitch = Random.Range(entry.pitchMin, entry.pitchMax);

		if (entry.spatial && position.HasValue) {
			src.spatialBlend = 0.7f;
			src.rolloffMode = AudioRolloffMode.Logarithmic;
			src.maxDistance = entry.maxDistance;
			src.minDistance = 6f;

		} else {
			src.spatialBlend = 0f;

		}

	}

	void BuildMusicSources() {
		m_musicA = CreateMusicSource("MusicA");
		m_musicB = CreateMusicSource("MusicB");
	}

	AudioSource CreateMusicSource(string name) {

		var go = new GameObject(name);
		go.transform.SetParent(transform);

		var src = go.AddComponent<AudioSource>();
		src.loop = true;
		src.volume = 0f;
		src.playOnAwake = false;

		return src;

	}

	public void PlayMusic(string id, bool fade = true) {
		
		if (m_musicLibrary == null)
			return;

		MusicLibrary.Track track = m_musicLibrary.Get(id);
		if (track == null || track.clip == null)
			return;

		if (track.clip == m_currentMusicClip) {
			bool sameSettings = CurrentMusic.loop == track.loop && Mathf.Approximately(m_trackVolume, track.volume);
			if (sameSettings && (track.loop || !m_musicEnabled || CurrentMusic.isPlaying))
				return;
		}

		StartMusicTrack(track.clip, fade, track.volume, track.loop);

	}

	public void PlayMusic(AudioClip clip, bool fade = true, float volume = 0.3f) {
		
		if (clip == m_currentMusicClip)
			return;

		if (clip == null) {
			StopMusic(fade);
			return;
		}

		if (volume >= 0f)
			m_musicVolume = Mathf.Clamp01(volume);

		StartMusicTrack(clip, fade, 1f, true);

	}

	private void StartMusicTrack(AudioClip clip, bool fade, float trackVolume, bool loop) {
		
		m_currentMusicClip = clip;
		m_trackVolume = Mathf.Clamp01(trackVolume);
		m_usingA = !m_usingA;
		m_outgoingGain = m_currentGain;
		m_currentGain = 0f;

		AudioSource source = CurrentMusic;
		source.Stop();
		source.clip = clip;
		source.loop = loop;
		source.volume = 0f;
		source.Play();

		SetMusicFade(m_musicEnabled && fade);

	}

	public bool ToggleMusic(bool fade = true) {
		SetMusicEnabled(!m_musicEnabled, fade);
		return m_musicEnabled;
	}

	public void SetMusicEnabled(bool enabled, bool fade = true) {

		if (m_musicEnabled == enabled)
			return;

		m_musicEnabled = enabled;

		if (m_currentMusicClip == null)
			return;

		if (enabled) {
			CurrentMusic.UnPause();
			if (!CurrentMusic.isPlaying && CurrentMusic.loop)
				CurrentMusic.Play();
		}

		SetMusicFade(fade);

	}

	public bool ToggleSFX() {
		SetSFXEnabled(!m_sfxEnabled);
		return m_sfxEnabled;
	}

	public void SetSFXEnabled(bool enabled, bool stopSFXImmediate = true) {

		m_sfxEnabled = enabled;

		if (!m_sfxEnabled) {

			if (stopSFXImmediate) {

				for (int i = 0; i < m_pool.Length; i++) {
					m_pool[i].Stop();
					m_followTargets[i] = null;
				}

			}

		}

	}

	public void SetMusicVolume(float volume) {

		m_musicVolume = Mathf.Clamp01(volume);
		ApplyMusicVolumes();
	}

	public void SetSFXVolume(float volume) {

		m_sfxVolume = Mathf.Clamp01(volume);

		foreach (var src in m_pool)
			if (src.isPlaying)
				src.volume = m_sfxVolume;

	}

	public void ResetMusic(bool fade = true) {
		if (m_currentMusicClip != null)
			StartMusicTrack(m_currentMusicClip, fade, m_trackVolume, CurrentMusic.loop);
	}

	public void StopMusic(bool fade = true) {
		m_currentMusicClip = null;
		SetMusicFade(fade);
	}

	private void ApplyMusicVolumes() {
		CurrentMusic.volume = m_musicVolume * m_currentGain;
		OutgoingMusic.volume = m_musicVolume * m_outgoingGain;
	}

	private void SetMusicFade(bool fade) {
		
		if (m_musicFade != null) {
			StopCoroutine(m_musicFade);
			m_musicFade = null;
		}

		float target = m_musicEnabled && m_currentMusicClip != null ? m_trackVolume : 0f;
		if (fade && m_musicFadeDuration > 0f)
			m_musicFade = StartCoroutine(FadeMusic(target, m_musicFadeDuration));
		else
			FinishMusicFade(target);

	}

	private IEnumerator FadeMusic(float target, float duration) {
		
		float startCurrent = m_currentGain;
		float startOutgoing = m_outgoingGain;
		float elapsed = 0f;

		while (elapsed < duration) {
			
			elapsed += Time.unscaledDeltaTime;
			float progress = elapsed / duration;
		
			m_currentGain = Mathf.Lerp(startCurrent, target, progress);
			m_outgoingGain = Mathf.Lerp(startOutgoing, 0f, progress);
			
			ApplyMusicVolumes();
			
			yield return null;

		}

		FinishMusicFade(target);
		m_musicFade = null;

	}

	private void FinishMusicFade(float target) {
		
		m_currentGain = target;
		m_outgoingGain = 0f;
		
		ApplyMusicVolumes();
		
		OutgoingMusic.Stop();

		if (m_currentMusicClip == null)
			CurrentMusic.Stop();
		else if (!m_musicEnabled)
			CurrentMusic.Pause();

	}

}
