using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public partial class GameAPP : MonoBehaviour
{
	public struct EVEPlant
	{
		public int row;

		public int column;

		public int type;
	}

	public struct LastCards
	{
		public int theSeedType;

		public bool isExtra;
	}

	public enum GameStatus
	{
		OpenOptions = -2,
		OutGame = -1,
		InGame = 0,
		Pause = 1,
		InInterlude = 2,
		Selecting = 3
	}

	public enum MusicType
	{
		MainMenu = 0,
		SelectCard = 1,
		Day = 2,
		Day1 = 3,
		Night = 4,
		Night1 = 5,
		Pool = 6,
		Pool1 = 7,
		Loon = 12,
		UltimateBattle = 13,
		WinMusic = 14,
		IZE = 15
	}

	public static GameObject gameAPP;

	public static GameObject canvas;

	public static GameObject canvasUp;

	public static GameObject board;

	public static readonly SparseAssetMap<AudioClip> audioPrefab = new SparseAssetMap<AudioClip>(Resources.Load<AudioClip>);

	public static readonly SparseAssetMap<GameObject> plantPrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<GameObject> prePlantPrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<bool> unlockMixPlant = new SparseAssetMap<bool>();

	public static readonly SparseAssetMap<GameObject> zombiePrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<GameObject> preZombiePrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<GameObject> bulletPrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<GameObject> particlePrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<GameObject> coinPrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<GameObject> gridItemPrefab = new SparseAssetMap<GameObject>(Resources.Load<GameObject>);

	public static readonly SparseAssetMap<Sprite> spritePrefab = new SparseAssetMap<Sprite>(Resources.Load<Sprite>);

	public static readonly SparseAssetMap<AudioClip> musicPrefab = new SparseAssetMap<AudioClip>(Resources.Load<AudioClip>);

	public static List<LastCards> lastCards = new List<LastCards>();

	public static float gameMusicVolume = 1f;

	public static float currentMusicVolume = 1f;

	public static float currentDrumVolume = 1f;

	public static float gameSoundVolume = 1f;

	public static int difficulty = 2;

	public static bool[] advLevelCompleted = new bool[128];

	public static bool[] clgLevelCompleted = new bool[256];

	public static bool[] gameLevelCompleted = new bool[128];

	public static bool[] survivalLevelCompleted = new bool[128];

	public static float gameSpeed = 1f;

	public static int theBoardLevel = 0;

	public static int theBoardType = 0;

	public static int theGameStatus = -1;

	public static bool autoCollect = true;

	public static bool developerMode = false;

	public static List<SoundCtrl> sound = new List<SoundCtrl>();

	public static List<EVEPlant> plantEVE = new List<EVEPlant>();

	public static AudioSource music;

	public static AudioSource musicDrum;

	private static float drumPlayTime;

	private static bool automaticLawnMusic;

	private static int lawnScene;

	private static bool lawnRoofPool;

	private static int activeLawnTrack = -1;

	private static float nextLawnMusicCheck;

	private bool isFullScreen = true;

	private static bool isDrumPlaying;


	public static bool[] unlocked = new bool[5];

	public static bool hardZombie = false;

	private void Awake()
	{
		this.AddComponent<SaveInfo>();
		music = GetComponent<AudioSource>();
		musicDrum = Camera.main.GetComponent<AudioSource>();
		LoadResources();
		gameAPP = base.gameObject;
		canvas = GameObject.Find("Canvas");
		canvasUp = GameObject.Find("CanvasUp");
		IOSDisplayAdapter.ConfigureSceneCanvasOrder();
		QualitySettings.vSyncCount = 0;
#if UNITY_IOS && !UNITY_EDITOR
		MobileFrameRate.Apply(MobileFrameRate.Preferred);
		Input.simulateMouseWithTouches = true;
		Input.multiTouchEnabled = true;
#else
		Application.targetFrameRate = 200;
#endif
		this.AddComponent<IOSDisplayAdapter>();
		MixData.InitMixData();
		Port41ContentBootstrap.TryRegisterAll();
		PlantDataManager.SyncManifestDefaults();
		Time.timeScale = gameSpeed;
		CursorChange.SetDefaultCursor();
	}

	private void Start()
	{
		InGameText.EnsureToastHost();
		UIMgr.EnterMainMenu();
	}

	public static void PlaySoundNotPause(int theSoundID, float theVolume = 0.5f)
	{
		AudioClip clip = audioPrefab[theSoundID];
		if (clip != null && AudioManager.Instance != null)
			AudioManager.Instance.PlaySound(clip, theVolume);
	}

	public static AudioClip GetSoundClip(SoundType id) => Port41M10Resources.GetSound(id);

	public static AudioClip GetMusicClip(global::MusicType id) => Port41M10Resources.GetMusic(id);

	public static GameObject GetParticlePrefab(ParticleType id) => Port41M10Resources.GetParticle(id);

	public static GameObject SpawnFieldEffect(ParticleType id, Vector3 position, int row)
	{
		var field = Board.Instance;
		var prefab = GetParticlePrefab(id);
		if (field == null || prefab == null || row < 0 || row >= field.roadNum) return null;
		var effect = Instantiate(prefab, position, Quaternion.identity, field.transform);
		if (effect.TryGetComponent<FireOcean>(out var fire)) fire.SetRow(row);
		if (effect.TryGetComponent<Miasma>(out var miasma)) miasma.theRow = row;
		return effect;
	}

	public static void PlaySound(int theSoundID, float theVolume = 0.5f) =>
		PlayResolvedSound(theSoundID, audioPrefab[theSoundID], theVolume);

	public static void PlaySound(SoundType id, float volume = 0.5f) =>
		PlayResolvedSound((int)id, GetSoundClip(id), volume);

	private static void PlayResolvedSound(int theSoundID, AudioClip clip, float theVolume, float pitch = 1f)
	{
		if (clip == null) return;
		int num = 0;
		float num2 = float.MaxValue;
		foreach (SoundCtrl item in sound)
		{
			if (item.theSoundID == theSoundID)
			{
				num++;
				if (item.existTime < num2)
				{
					num2 = item.existTime;
				}
			}
		}
		if (num2 < 0.1f || num > 4)
		{
			return;
		}
		switch (theSoundID)
		{
		case 69:
			if (num > 1)
			{
				return;
			}
			break;
		case 49:
			theVolume = 0.4f;
			break;
		}
		GameObject obj = new GameObject
		{
			name = "SoundPlayer"
		};
		AudioSource audioSource = obj.AddComponent<AudioSource>();
		audioSource.clip = clip;
		SoundCtrl soundCtrl = obj.AddComponent<SoundCtrl>();
		soundCtrl.theSoundID = theSoundID;
		sound.Add(soundCtrl);
		audioSource.volume = theVolume * gameSoundVolume;
		switch (theSoundID)
		{
		case 0:
		case 1:
		case 2:
			if (clip.length > 0.05f) audioSource.time = 0.05f;
			audioSource.pitch = Random.Range(1f, 1.7f);
			break;
		case 3:
		case 4:
		case 16:
		case 17:
			audioSource.pitch = Random.Range(1f, 1.8f);
			break;
		case 12:
		case 57:
		case 80:
			audioSource.pitch = Random.Range(1f, 1.4f);
			break;
		case 7:
		case 10:
		case 13:
		case 14:
		case 15:
			audioSource.pitch = Random.Range(1f, 1.5f);
			break;
		}
		audioSource.pitch = Mathf.Clamp(audioSource.pitch * pitch, 0.25f, 3f);
		audioSource.Play();
	}

	public static void ChangeMusic(int id)
	{
		automaticLawnMusic = false;
		PlayMusic(id, id < 8 || id == 12 || id == 13 || id == 15);
	}

	public static void ChangeMusic(global::MusicType id)
	{
		automaticLawnMusic = false;
		PlayMusic((int)id, false);
	}

	public static void ChangeLawnMusic(int scene, bool hasWaterOnRoof)
	{
		lawnScene = scene;
		lawnRoofPool = hasWaterOnRoof;
		automaticLawnMusic = true;
		activeLawnTrack = -1;
		nextLawnMusicCheck = 0f;
		UpdateLawnTrack(Board.Instance);
	}

	private static void UpdateLawnTrack(Board field)
	{
		int track;
		if (EvolutionSnowSystem.IsSnowEnvironmentActive)
			track = lawnScene == 1 || lawnScene == 3 || lawnScene == 5 || lawnScene == 7 ? 24 : 19;
		else if (EvolutionFogSystem.IsFogEnabled || lawnScene == 3)
			track = 8;
		else
			track = lawnScene == 4 || lawnScene == 5 ? (lawnRoofPool ? 22 : 10)
				: lawnScene == 2 ? 6 : lawnScene == 1 || lawnScene == 7 ? 4 : 2;

		if (field != null)
		{
			foreach (var entity in field.zombieArray)
			{
				if (entity == null || !entity.TryGetComponent<Zombie>(out var zombie)
					|| zombie.isMindControlled || zombie.theStatus == 1 || zombie.theHealth <= 0) continue;
				switch (zombie.theZombieType)
				{
					case 339: track = 27; break;
					case 46: track = 18; break;
					case 44: case 260: case 261: track = EvolutionSnowSystem.IsSnowEnvironmentActive ? 21 : 17; break;
					default: continue;
				}
				break;
			}
		}

		if (track == activeLawnTrack) return;
		activeLawnTrack = track;
		PlayMusic(track, track == 2 || track == 4 || track == 6);
	}

	private static void PlayMusic(int id, bool legacyAudio)
	{
		if (music == null || musicDrum == null) return;

		music.Stop();
		musicDrum.Stop();
		musicDrum.clip = null;
		musicDrum.volume = 0f;
		music.volume = gameMusicVolume;
		isDrumPlaying = false;
		drumPlayTime = 0f;
		currentMusicVolume = 1f;
		currentDrumVolume = 0f;
		var field = Board.Instance;
		if (field != null) field.musicType = 0;

		var clip = legacyAudio ? musicPrefab[id] : GetMusicClip((global::MusicType)id);
		music.clip = clip;
		if (clip == null) return;
		int drumId = id == 2 || id == 4 || id == 6 || id == 8 || id == 10 || id == 19 || id == 22 || id == 24 ? id + 1 : -1;
		if (drumId >= 0)
		{
			var drum = legacyAudio ? musicPrefab[drumId] : GetMusicClip((global::MusicType)drumId);
			if (drum != null)
			{
				musicDrum.clip = drum;
				musicDrum.time = 0f;
				if (field != null) field.musicType = !legacyAudio ? 3 : id == 4 ? 2 : 1;
				if (!legacyAudio || id != 4) musicDrum.Play();
			}
		}
		music.time = id == 0 && clip.length > 1f ? 1f : 0f;
		music.Play();
	}

	private static void LoadResources()
	{
		ResourceCatalog.RegisterPaths();
	}

	internal static void OnModeChanging()
	{
		EvolutionModeDirector.ResetForLawn();
		ModeLifecycle.Exit();
		ModeResourceCleanup.Request();
	}

	private void Update()
	{
#if !UNITY_IOS || UNITY_EDITOR
		if (Input.GetKeyDown(KeyCode.F))
		{
			if (isFullScreen)
			{
				Screen.SetResolution(1920, 1080, fullscreen: false);
			}
			else
			{
				Screen.SetResolution(1920, 1080, fullscreen: true);
			}
			isFullScreen = !isFullScreen;
		}
		if (Input.GetKeyDown(KeyCode.G))
		{
			Screen.SetResolution(1280, 720, fullscreen: false);
		}
#endif
		MusicUpdate();
	}

	private void MusicUpdate()
	{
		if (music == null || musicDrum == null) return;
		var field = Board.Instance;
		if (theGameStatus == 0 && field != null)
		{
			if (automaticLawnMusic && Time.unscaledTime >= nextLawnMusicCheck)
			{
				nextLawnMusicCheck = Time.unscaledTime + 0.25f;
				UpdateLawnTrack(field);
			}
			switch (field.musicType)
			{
			case 1:
				DayMusicUpdate();
				break;
			case 2:
				NightMusicUpdate();
				break;
			case 3:
				float target = field.theCurrentNumOfZombieUncontroled >= 10 ? gameMusicVolume : 0f;
				musicDrum.volume = Mathf.MoveTowards(musicDrum.volume, target, Time.unscaledDeltaTime);
				music.volume = Mathf.Max(0f, gameMusicVolume - musicDrum.volume);
				break;
			}
		}
		if (theGameStatus < 0 || theGameStatus == 1)
		{
			music.volume = gameMusicVolume;
		}
	}

	private void DayMusicUpdate()
	{
		if (Board.Instance.theCurrentNumOfZombieUncontroled >= 10)
		{
			if (musicDrum.volume < gameMusicVolume)
			{
				musicDrum.volume += Time.deltaTime;
				music.volume -= Time.deltaTime;
			}
			else
			{
				musicDrum.volume = gameMusicVolume;
				music.volume = 0f;
			}
		}
		if (Board.Instance.theCurrentNumOfZombieUncontroled < 10)
		{
			if (musicDrum.volume > 0f)
			{
				musicDrum.volume -= Time.deltaTime;
				music.volume += Time.deltaTime;
			}
			else
			{
				music.volume = gameMusicVolume;
				musicDrum.volume = 0f;
			}
		}
		if ((int)Time.time % 10 == 0 && music.time != musicDrum.time)
		{
			music.time = musicDrum.time;
		}
	}

	private void NightMusicUpdate()
	{
		music.volume = currentMusicVolume * gameMusicVolume;
		musicDrum.volume = currentDrumVolume * gameMusicVolume;
		if (Input.GetKeyDown(KeyCode.K))
		{
			Debug.Log(music.volume);
			Debug.Log(currentMusicVolume);
		}
		if (Board.Instance.theCurrentNumOfZombieUncontroled >= 10)
		{
			currentMusicVolume = Mathf.Max(0f, currentMusicVolume - Time.deltaTime * 0.1f);
			if (!musicDrum.isPlaying)
			{
				musicDrum.Play();
			}
			currentDrumVolume = Mathf.Min(1f, currentDrumVolume + Time.deltaTime * 0.1f);
			isDrumPlaying = true;
			drumPlayTime = 0f;
		}
		else
		{
			if (Board.Instance.theCurrentNumOfZombieUncontroled >= 10)
			{
				return;
			}
			if (isDrumPlaying)
			{
				drumPlayTime += Time.deltaTime;
				if (drumPlayTime >= 10f)
				{
					currentDrumVolume = Mathf.Max(0f, currentDrumVolume - Time.deltaTime * 0.1f);
					if (currentDrumVolume == 0f)
					{
						musicDrum.Stop();
						isDrumPlaying = false;
					}
				}
			}
			else
			{
				currentMusicVolume = Mathf.Min(1f, currentMusicVolume + Time.deltaTime * 0.1f);
			}
		}
	}

	public static void ClearItemInCanvas()
	{
		foreach (Transform item in canvas.transform)
		{
			Object.Destroy(item.gameObject);
		}
		foreach (Transform item2 in canvasUp.transform)
		{
			Object.Destroy(item2.gameObject);
		}
	}
}
