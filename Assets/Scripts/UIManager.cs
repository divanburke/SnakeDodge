using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Scene Setup")]
    [Tooltip("Check this ONLY on the UIManager inside IntroScreen.")]
    [SerializeField] private bool isIntroScreen = false;

    [Tooltip("Check this ONLY on overlay screens (GameOverScreen / NextLevelScreen).")]
    [SerializeField] private bool isOverlayScreen = false;

    private void Awake()
    {
        // Auto-detect the screen type from the scene name when the manual
        // checkboxes were left at their defaults. This keeps menu/overlay
        // state correct without requiring the flags to be ticked in every scene.
        if (!isIntroScreen && !isOverlayScreen)
        {
            string sceneName = gameObject.scene.name;

            if (sceneName == "IntroScreen" || sceneName == "MainMenu" || sceneName == "Main Menu")
                isIntroScreen = true;
            else if (sceneName == "GameOverScreen" || sceneName == "NextLevelScreen")
                isOverlayScreen = true;
        }

        if (isIntroScreen)
        {
            GameManager.isInMenu = true;
            UnlockCursor();
        }
        else if (isOverlayScreen)
        {
            GameManager.isInMenu = true;
            UnlockCursor();
        }
        else
        {
            // Gameplay level started
            GameManager.isInMenu = false;
            GameManager.isAlive = true;
        }

        GameManager.OnMenuStateChanged();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void Update()
    {
        // Only gameplay levels watch for player death to trigger Game Over
        if (!isIntroScreen && !isOverlayScreen)
        {
            if (!GameManager.isAlive && !GameManager.isInMenu)
            {
                GameManager.isInMenu = true;
                GameManager.OnMenuStateChanged();
                UnlockCursor();

                if (!SceneManager.GetSceneByName("GameOverScreen").isLoaded)
                {
                    SceneManager.LoadScene("GameOverScreen", LoadSceneMode.Additive);
                }
            }
        }
    }

    /// <summary>
    /// Hook this up to the START button in IntroScreen to open level selection.
    /// </summary>
    public void OnStartGamePressed()
    {
        GameManager.PlayButtonClickSound();
        Time.timeScale = 1f;
        GameManager.score = 0;
        GameManager.isAlive = true;
        GameManager.isInMenu = true;

        // Open the level picker; its level buttons start the selected level.
        SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
    }

    /// <summary>
    /// Hook this up to the RESTART button in GameOverScreen.
    /// </summary>
    public void OnRestartPressed()
    {
        GameManager.PlayButtonClickSound();
        Time.timeScale = 1f;

        if (GameManager.currentLevel < 1)
        {
            GameManager.currentLevel = 1;
        }

        GameManager.score = 0;
        GameManager.isAlive = true;
        GameManager.isInMenu = false;

        // Single mode automatically unloads BOTH the old Level AND the additive GameOverScreen
        SceneManager.LoadScene("Level " + GameManager.currentLevel, LoadSceneMode.Single);
    }

    /// <summary>
    /// Hook this up to the NEXT LEVEL button in NextLevelScreen.
    /// </summary>
    public void OnNextLevelPressed()
    {
        GameManager.PlayButtonClickSound();
        Time.timeScale = 1f;

        if (GameManager.currentLevel < 1)
        {
            GameManager.currentLevel = 1;
        }

        GameManager.score = 0;
        GameManager.isAlive = true;
        GameManager.isInMenu = false;

        GameManager.currentLevel++;

        // Single mode automatically unloads the finished Level AND NextLevelScreen
        SceneManager.LoadScene("Level " + GameManager.currentLevel, LoadSceneMode.Single);
    }

    /// <summary>
    /// Hook this up to the MAIN MENU button on overlay screens.
    /// </summary>
    public void OnMainMenuPressed()
    {
        GameManager.PlayButtonClickSound();
        Time.timeScale = 1f;
        GameManager.isAlive = true;
        GameManager.isInMenu = true;

        SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
    }

    public void OnSelectLevelPressed(int levelNumber)
    {
        GameManager.PlayButtonClickSound();
        Time.timeScale = 1f;

        GameManager.currentLevel = levelNumber;
        GameManager.score = 0;
        GameManager.isAlive = true;
        GameManager.isInMenu = false;

        // Single mode automatically unloads the old Level AND the additive Main Menu
        SceneManager.LoadScene("Level " + GameManager.currentLevel, LoadSceneMode.Single);
    }

    /// <summary>
    /// Call this from your level goal/trigger when the player beats a level.
    /// </summary>
    public void ShowNextLevelScreen()
    {
        GameManager.isInMenu = true;
        GameManager.OnMenuStateChanged();
        UnlockCursor();

        if (!SceneManager.GetSceneByName("NextLevelScreen").isLoaded)
        {
            SceneManager.LoadScene("NextLevelScreen", LoadSceneMode.Additive);
        }
    }



    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
