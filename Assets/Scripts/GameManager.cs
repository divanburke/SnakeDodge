using UnityEngine;

/// <summary>
/// Global game state and central sound bank shared by every other script.
/// Holds static state (score, alive/menu flags, level) so any script can read or
/// write it without an instance reference. It also owns the persistent audio
/// sources and exposes simple static Play... methods that any script can call,
/// e.g. <see cref="PlayMoveSound"/>, <see cref="PlayDeathSound"/> and
/// <see cref="PlayAmbientMusic"/>.
/// </summary>
public class GameManager : MonoBehaviour
{
    // --------------------------------------------------
    // GAME STATE
    // --------------------------------------------------

    /// <summary>Points collected in the current run.</summary>
    public static int score;

    /// <summary>False once the player has died; drives Game Over and stops movement loops.</summary>
    public static bool isAlive;

    /// <summary>True while a menu/overlay is open; pauses gameplay input and snake movement.</summary>
    public static bool isInMenu;

    /// <summary>Index of the level currently being played. Used to build scene names like "Level 3".</summary>
    public static int currentLevel;

    /// <summary>Guards against re-initialising the statics more than once per session.</summary>
    private static bool isInitialized = false;

    // --------------------------------------------------
    // INSPECTOR-ASSIGNED SOUNDS
    // --------------------------------------------------

    [Header("Sound Effects")]
    [Tooltip("Played whenever the player starts a step.")]
    [SerializeField] private AudioClip moveSound;

    [Tooltip("Played when the player dies.")]
    [SerializeField] private AudioClip deathSound;

    [Tooltip("Played when the player picks up a shield.")]
    [SerializeField] private AudioClip shieldSound;

    [Tooltip("Played when the player reaches the level end.")]
    [SerializeField] private AudioClip levelCompleteSound;

    [Tooltip("Played when a UI button is pressed.")]
    [SerializeField] private AudioClip buttonClickSound;

    [Header("Ambient Music")]
    [Tooltip("Looping background music. Starts automatically and survives scene changes.")]
    [SerializeField] private AudioClip ambientMusic;

    [Tooltip("Volume of the looping ambient music (0 = silent, 1 = full).")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

    [Tooltip("Multiplier applied to ambient music while a menu or UI overlay is open (0 = silent, 1 = unchanged).")]
    [SerializeField, Range(0f, 1f)] private float menuMusicVolumeMultiplier = 0.25f;

    [Tooltip("Volume of the player's step sound.")]
    [SerializeField, Range(0f, 1f)] private float moveVolume = 1f;

    [Tooltip("Volume of the player death sound.")]
    [SerializeField, Range(0f, 1f)] private float deathVolume = 1f;

    [Tooltip("Volume of the shield pickup sound.")]
    [SerializeField, Range(0f, 1f)] private float shieldVolume = 1f;

    [Tooltip("Volume of the level-complete sound.")]
    [SerializeField, Range(0f, 1f)] private float levelCompleteVolume = 1f;

    [Tooltip("Volume of the UI button click sound.")]
    [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 1f;

    // --------------------------------------------------
    // AUDIO INFRASTRUCTURE
    // --------------------------------------------------

    /// <summary>The one persistent GameManager instance. Duplicates in loaded scenes are removed.</summary>
    private static GameManager instance;

    /// <summary>Persistent object that hosts both audio sources across scene loads.</summary>
    private static GameObject audioRoot;

    /// <summary>Source used for short one-shot effects via PlayOneShot.</summary>
    private static AudioSource sfxSource;

    /// <summary>Source used for the looping ambient music.</summary>
    private static AudioSource musicSource;

    // Cached clips, copied from the inspector fields so static methods can use them.
    private static AudioClip moveClip;
    private static AudioClip deathClip;
    private static AudioClip shieldClip;
    private static AudioClip levelCompleteClip;
    private static AudioClip buttonClickClip;
    private static AudioClip ambientClip;

    private static float cachedMusicVolume = 0.5f;
    private static float cachedMenuMusicVolumeMultiplier = 0.25f;
    private static float cachedMoveVolume = 1f;
    private static float cachedDeathVolume = 1f;
    private static float cachedShieldVolume = 1f;
    private static float cachedLevelCompleteVolume = 1f;
    private static float cachedButtonClickVolume = 1f;

    /// <summary>True once the persistent audio sources have been created.</summary>
    private static bool audioInitialized = false;

    // This forces Unity to reset the static flag every single time you hit the Play button
    /// <summary>
    /// Runs before the first scene loads when entering Play mode in the editor.
    /// Resets the "initialized" guard and audio handles so nothing carries over
    /// from a previous play session (also safe with domain reload disabled).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetStaticVariablesForEditor()
    {
        isInitialized = false;
        audioInitialized = false;
        instance = null;
        audioRoot = null;
        sfxSource = null;
        musicSource = null;
        moveClip = deathClip = shieldClip = levelCompleteClip = buttonClickClip = ambientClip = null;
    }

    /// <summary>
    /// Keeps a single GameManager alive, applies default state, and builds the
    /// persistent audio setup. If a scene contains another GameManager, its
    /// inspector sounds are copied across before that duplicate is destroyed.
    /// </summary>
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            // This scene has its own GameManager prefab instance. Copy its
            // inspector sounds, then destroy ONLY this duplicate script.
            // Destroying the whole GameObject would also destroy the
            // UIManager component on that object, which is exactly what this
            // scene's UI Button onClick events point at - leaving every
            // button in the scene with a missing target at runtime.
            ApplyInspectorSounds();
            Destroy(this);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeIfNeeded();
        SetupAudio();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        UpdateMusicForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
            UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        if (instance == this)
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        UpdateMusicForScene(scene.name, mode);
    }

    private static void UpdateMusicForScene(string sceneName, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (mode == UnityEngine.SceneManagement.LoadSceneMode.Single)
            isInMenu = IsUiScene(sceneName);
        UpdateMusicVolume();
        PlayAmbientMusic();
    }

    /// <summary>
    /// Call this when the menu state changes (e.g., overlay loaded/unloaded) to update music volume.
    /// </summary>
    public static void OnMenuStateChanged()
    {
        UpdateMusicVolume();
    }

    /// <summary>
    /// Applies the default starting state exactly once:
    /// zero score, player alive, not in a menu, starting on level 1.
    /// </summary>
    private static void InitializeIfNeeded()
    {
        if (isInitialized)
            return;

        score = 0;
        isAlive = true;
        isInMenu = false;
        currentLevel = 1;
        isInitialized = true;
    }

    /// <summary>
    /// Creates the persistent audio object and sources on first use, copies the
    /// inspector clips into static fields, and starts the ambient music.
    /// </summary>
    private static void SetupAudio()
    {
        if (!audioInitialized)
        {
            audioRoot = new GameObject("GameManager Audio");
            Object.DontDestroyOnLoad(audioRoot);

            sfxSource = audioRoot.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;

            musicSource = audioRoot.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;

            audioInitialized = true;
        }

        // Instance method calls from a static context need the live instance.
        if (instance != null)
        {
            instance.ApplyInspectorSounds();
            instance.StartAmbientMusicIfAvailable();
        }
    }

    /// <summary>
    /// Copies this GameManager's inspector clips/volumes into the static audio
    /// bank. Only non-null clips replace existing ones, so a scene that leaves
    /// a slot empty will not silence a sound assigned in another scene.
    /// </summary>
    private void ApplyInspectorSounds()
    {
        if (moveSound != null) moveClip = moveSound;
        if (deathSound != null) deathClip = deathSound;
        if (shieldSound != null) shieldClip = shieldSound;
        if (levelCompleteSound != null) levelCompleteClip = levelCompleteSound;
        if (buttonClickSound != null) buttonClickClip = buttonClickSound;
        if (ambientMusic != null) ambientClip = ambientMusic;

        cachedMusicVolume = musicVolume;
        cachedMenuMusicVolumeMultiplier = menuMusicVolumeMultiplier;
        cachedMoveVolume = moveVolume;
        cachedDeathVolume = deathVolume;
        cachedShieldVolume = shieldVolume;
        cachedLevelCompleteVolume = levelCompleteVolume;
        cachedButtonClickVolume = buttonClickVolume;

        UpdateMusicVolume();
    }

    /// <summary>Plays the looping ambient clip if one is assigned. Safe to call repeatedly.</summary>
    private void StartAmbientMusicIfAvailable()
    {
        if (musicSource != null && ambientClip != null && !musicSource.isPlaying)
        {
            musicSource.clip = ambientClip;
            UpdateMusicVolume();
            musicSource.Play();
        }
    }

    private static void UpdateMusicVolume()
    {
        if (musicSource == null)
            return;

        float multiplier = isInMenu ? cachedMenuMusicVolumeMultiplier : 1f;
        musicSource.volume = cachedMusicVolume * multiplier;
    }

    private static bool IsUiScene(string sceneName)
    {
        return sceneName == "IntroScreen" || sceneName == "MainMenu" || sceneName == "Main Menu" ||
               sceneName == "GameOverScreen" || sceneName == "NextLevelScreen";
    }

    // --------------------------------------------------
    // PUBLIC PLAYBACK API - call from any script
    // --------------------------------------------------

    /// <summary>Plays the player's step sound.</summary>
    public static void PlayMoveSound() => PlaySfx(moveClip, cachedMoveVolume);

    /// <summary>Plays the player death sound.</summary>
    public static void PlayDeathSound() => PlaySfx(deathClip, cachedDeathVolume);

    /// <summary>Plays the shield pickup sound.</summary>
    public static void PlayShieldSound() => PlaySfx(shieldClip, cachedShieldVolume);

    /// <summary>Plays the level-complete sound.</summary>
    public static void PlayLevelCompleteSound() => PlaySfx(levelCompleteClip, cachedLevelCompleteVolume);

    /// <summary>Plays the UI button click sound.</summary>
    public static void PlayButtonClickSound() => PlaySfx(buttonClickClip, cachedButtonClickVolume);

    /// <summary>Starts (or resumes) the looping ambient music.</summary>
    public static void PlayAmbientMusic()
    {
        if (instance != null)
            instance.StartAmbientMusicIfAvailable();
    }

    /// <summary>Stops the looping ambient music.</summary>
    public static void StopAmbientMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    /// <summary>Plays a one-shot effect through the shared SFX source at the given volume.</summary>
    private static void PlaySfx(AudioClip clip, float volume)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }
}
