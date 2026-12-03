
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Won
    }

    private GameState currentState = GameState.MainMenu;

    [Header("Game Settings")]
    [SerializeField] private int requiredCoins = 6;

    [Header("Gameplay References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Behaviour cameraInputController;

    [Header("UI Panels")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("HUD Text")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text finalTimeText;

    [Header("Settings")]
    [SerializeField] private Slider masterVolumeSlider;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip coinClip;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip winClip;

    private int coinsCollected;
    private float elapsedTime;
    private float masterVolume = 0.8f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Make sure a previous pause does not affect this scene.
        Time.timeScale = 1f;
    }

    
    private void Start()
    {
        PlayerPrefs.DeleteKey("MasterVolume");
        // Load the previously saved volume.
        masterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat("MasterVolume", 0.8f)
        );

        // Configure the volume slider.
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.wholeNumbers = false;

            // Set the saved value without triggering the callback.
            masterVolumeSlider.SetValueWithoutNotify(masterVolume);

            // Connect the slider directly to our volume method.
            masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        ApplyMasterVolume();

        if (musicSource != null)
        {
            musicSource.Stop();
        }

        ResetRunData();
        ShowMainMenu();
    }


    private void Update()
    {
        if (currentState != GameState.Playing)
            return;

        // Escape opens the pause menu.
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            PauseGame();
            return;
        }

        // Update the gameplay timer.
        elapsedTime += Time.deltaTime;
        UpdateTimerUI();
    }

    private void ResetRunData()
    {
        coinsCollected = 0;
        elapsedTime = 0f;

        UpdateScoreUI();
        UpdateTimerUI();
    }

    private void ShowMainMenu()
    {
        currentState = GameState.MainMenu;

        SetPanel(hudPanel, false);
        SetPanel(mainMenuPanel, true);
        SetPanel(pausePanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(victoryPanel, false);

        SetGameplayInput(false);
        SetCursorLocked(false);

        Time.timeScale = 0f;
    }

    public void StartGame()
    {
        if (currentState != GameState.MainMenu)
            return;

        currentState = GameState.Playing;

        SetPanel(hudPanel, true);
        SetPanel(mainMenuPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(pausePanel, false);
        SetPanel(victoryPanel, false);

        Time.timeScale = 1f;

        SetGameplayInput(true);
        SetCursorLocked(true);

        SetMessage("Collect all 6 coins and reach the finish!");

        // Start background audio.
        if (musicSource != null && musicSource.clip != null)
        {
            musicSource.time = 0f;
            musicSource.Play();
        }
    }

    public void PauseGame()
    {
        if (currentState != GameState.Playing)
            return;

        currentState = GameState.Paused;

        SetPanel(pausePanel, true);

        SetGameplayInput(false);
        SetCursorLocked(false);

        Time.timeScale = 0f;

        if (musicSource != null)
        {
            musicSource.Pause();
        }
    }

    public void ResumeGame()
    {
        if (currentState != GameState.Paused)
            return;

        currentState = GameState.Playing;

        SetPanel(pausePanel, false);

        Time.timeScale = 1f;

        SetGameplayInput(true);
        SetCursorLocked(true);

        if (musicSource != null)
        {
            musicSource.UnPause();
        }
    }

    public void OpenSettings()
    {
        if (currentState != GameState.MainMenu)
            return;

        SetPanel(mainMenuPanel, false);
        SetPanel(settingsPanel, true);
    }

    public void CloseSettings()
    {
        if (currentState != GameState.MainMenu)
            return;

        SetPanel(settingsPanel, false);
        SetPanel(mainMenuPanel, true);
    }

    public void CollectCoin(int amount)
    {
        if (currentState != GameState.Playing || amount <= 0)
            return;

        coinsCollected = Mathf.Min(
            coinsCollected + amount,
            requiredCoins
        );

        UpdateScoreUI();

        // Play the coin collection sound.
        PlaySfx(coinClip);

        if (coinsCollected >= requiredCoins)
        {
            SetMessage("All coins collected! Reach the finish!");
        }
        else
        {
            int remaining = requiredCoins - coinsCollected;

            SetMessage($"Nice! {remaining} more coins to go!");
        }
    }

    public void TryCompleteLevel()
    {
        if (currentState != GameState.Playing)
            return;

        if (coinsCollected < requiredCoins)
        {
            int remaining = requiredCoins - coinsCollected;

            SetMessage(
                $"Collect {remaining} more coins before finishing!"
            );

            return;
        }

        // The level has been successfully completed.
        currentState = GameState.Won;

        Time.timeScale = 0f;

        SetGameplayInput(false);
        SetCursorLocked(false);

        SetPanel(hudPanel, false);
        SetPanel(victoryPanel, true);
        SetPanel(pausePanel, false);

        if (finalScoreText != null)
        {
            finalScoreText.text =
                $"COINS: {coinsCollected} / {requiredCoins}";
        }

        if (finalTimeText != null)
        {
            finalTimeText.text =
                $"TIME: {FormatTime(elapsedTime)}";
        }

        if (musicSource != null)
        {
            musicSource.Stop();
        }

        PlaySfx(winClip);

        Debug.Log("Congratulations! Level completed.");
    }

    public void RestartGame()
    {
        ReloadCurrentScene();
    }

    public void ReturnToMainMenu()
    {
        ReloadCurrentScene();
    }

    private void ReloadCurrentScene()
    {
        Time.timeScale = 1f;
        SetCursorLocked(false);

        string currentScene =
            SceneManager.GetActiveScene().name;

        SceneManager.LoadScene(currentScene);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

        Debug.Log("Quitting Coin Collector 3D.");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Called by PlayerController when the player jumps.
    public void PlayJumpSound()
    {
        PlaySfx(jumpClip);
    }
    // Plays reusable pickup sounds through the existing SFX source.
    public void PlayPickupSound(AudioClip clip)
    {
        PlaySfx(clip);
    }
    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    
    public void SetMasterVolume(float value)
    {
        // Ensure the value stays between 0 and 1.
        masterVolume = Mathf.Clamp01(value);

        // Apply volume to both audio sources.
        ApplyMasterVolume();

        // Save the new setting.
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        PlayerPrefs.Save();

        Debug.Log($"Master Volume Updated: {masterVolume:F2}");
    }


    private void ApplyMasterVolume()
    {
        if (musicSource != null)
        {
            musicSource.volume = masterVolume;
        }

        if (sfxSource != null)
        {
            sfxSource.volume = masterVolume;
        }
    }

    private void SetGameplayInput(bool enabled)
    {
        if (playerController != null)
        {
            playerController.SetControlEnabled(enabled);
        }

        if (cameraInputController != null)
        {
            cameraInputController.enabled = enabled;
        }
    }

    private void SetCursorLocked(bool locked)
    {
        if (locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void SetPanel(GameObject panel, bool active)
    {
        if (panel != null)
        {
            panel.SetActive(active);
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text =
                $"Coins: {coinsCollected} / {requiredCoins}";
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            timerText.text =
                $"Time: {FormatTime(elapsedTime)}";
        }
    }

    private string FormatTime(float totalSeconds)
    {
        int minutes = Mathf.FloorToInt(totalSeconds / 60f);
        int seconds = Mathf.FloorToInt(totalSeconds % 60f);

        return $"{minutes:00}:{seconds:00}";
    }

    private void SetMessage(string message)
    {
        if (messageText != null)
        {
            messageText.text = message;
        }
    }
}
