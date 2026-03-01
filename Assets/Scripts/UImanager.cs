using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using YG;

public class UIManager : MonoBehaviour
{
    // --- СИНГЛТОН ---
    public static UIManager Instance { get; private set; }

    // --- ФЛАГ БЫСТРОГО РЕСТАРТА (Переживает перезагрузку сцены) ---
    // Если true, игра начнется сразу без меню
    public static bool fastStart = false;

    // --- ФЛАГИ ГОТОВНОСТИ ИГРЫ ---
    private static bool isGameInitialized = false;
    private static bool gameReadyAPICalled = false;

    public static bool IsGameReady => isGameInitialized && gameReadyAPICalled;

    [Header("UI Canvas References")]
    public GameObject MenuCanvas;
    public GameObject TimeCanvas;
    public GameObject LoseCanvas;
    public GameObject MobileCanvas;
    public GameObject SettingsCanvas;
    public GameObject ShopCanvas;

    [Header("Game State References")]
    public EscapeTimerTMP escapeTimer;
    public bool IsGameOver { get; private set; } = false;
    
    [Header("Player Management (Для возрождения)")]
    [Tooltip("Перетащи сюда объект игрока. Если пусто, скрипт попытается найти его по тегу 'Player'")]
    public Transform playerTransform;
    private Vector3 initialPlayerPosition;
    private Quaternion initialPlayerRotation;
    private bool pendingRevive = false;
    private bool initialPlayerCached = false;

    [Header("Coin UI & Data")]
    public TMP_Text totalLifetimeCoinsText;

    [Header("Cameras")]
    public GameObject gameCamera;

    [Header("Editor Settings")]
    [Tooltip("Показывать MobileCanvas в редакторе Unity для тестирования.")]
    public bool showMobileCanvasInEditor = true;

    // --- ЛОКАЛИЗАЦИЯ ---
    public enum Language 
    { 
        Russian, English, Turkish, Spanish, Portuguese, German, French, Italian, Dutch, Uzbek
    }
    
    public Language currentLanguage = Language.Russian;
    private const string LANGUAGE_KEY = "SelectedLanguage";
    private const string FIRST_LAUNCH_KEY = "IsFirstLaunch_Done";

    [Header("Selection Frames for 10 Languages")]
    [Tooltip("Сюда перетащи объекты рамок: 0-RU, 1-EN, 2-TR, 3-ES, 4-PT, 5-DE, 6-FR, 7-IT, 8-NL, 9-UZ")]
    public GameObject[] languageFrames; 

    [Header("Localized Text Components")]
    [Space(10)]
    public TMP_Text pressToStartText;       // "Нажмите, чтобы начать"
    
    [Header("Lose Screen Texts")]
    public TMP_Text caughtText;             // "Почти получилось!" (Заголовок)
    public TMP_Text reviveButtonText;       // "Второй шанс (Видео)" (Кнопка по центру)
    public TMP_Text restartButtonText;      // "Начать заново" (Кнопка снизу)
    // Пульсация перенесена в отдельный компонент `ReviveButtonPulse`.

    [Header("Audio Settings - Music")]
    [SerializeField] AudioSource BackgroundMusic;
    [SerializeField] bool isMusicPlaying;
    public GameObject blockMusicImage;

    [Header("Audio Settings - Sounds")]
    [SerializeField] AudioSource loseSound;
    [SerializeField] bool isSoundPlaying;
    public GameObject blockSoundImage; 

    [Header("Global Police Siren (Optimization)")]
    [Tooltip("Перетащите сюда AudioSource с сиреной, который висит на этом же объекте UIManager")]
    public AudioSource globalSirenSource; 

    // --- БЛОК ИНТЕГРАЦИИ YANDEX SDK ---

    private void OnEnable()
    {
        YG2.onCorrectLang += HandleYandexLanguage; 
        YG2.onSwitchLang += HandleYandexLanguage;
        YG2.onGetPayments += OnCloudReady; // Когда облако загружено
    }

    private void OnDisable()
    {
        YG2.onCorrectLang -= HandleYandexLanguage;
        YG2.onSwitchLang -= HandleYandexLanguage;
        YG2.onGetPayments -= OnCloudReady;
    }

    private void OnCloudReady()
    {
        // Облако загружено - синхронизируем данные
        if (YG2.saves != null && ShopManager.Instance != null)
        {
            ShopManager.Instance.LoadFromCloud();
            ShopManager.Instance.ReloadFromCloud(); // Обновляем UI магазина и машины
            Debug.Log("[UIManager] Cloud synced - coins: " + YG2.saves.totalCoins);
        }
    }

    private void HandleYandexLanguage(string lang)
    {
        int index = 1; // Default English
        if (lang == "ru") index = 0;
        else if (lang == "tr") index = 2;
        else if (lang == "es") index = 3;
        else if (lang == "pt") index = 4;
        else if (lang == "de") index = 5;
        else if (lang == "fr") index = 6;
        else if (lang == "it") index = 7;
        else if (lang == "nl") index = 8;
        else if (lang == "uz") index = 9;
        // else if (lang == "kk") index = 10; // Kazakh removed
        SetLanguage(index);
    }

    // --- ИНИЦИАЛИЗАЦИЯ (AWAKE & START) ---

    private void Awake()
    {   gameReadyAPICalled = false;
        if (YG2.isSDKEnabled) HandleYandexLanguage(YG2.lang);
        else LoadLanguage();
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        IsGameOver = false;
        isGameInitialized = false;
        

        CacheInitialPlayerTransform();

        if (YG2.isSDKEnabled) HandleYandexLanguage(YG2.lang);
        else LoadLanguage();

        // Деактивируем ВСЕ канвасы в Awake
        SetAllCanvasesInactive();
    }

    private void Start()
    {   
        QualitySettings.shadowDistance = 50f;
        UpdateTotalLifetimeCoinsDisplay();

        // Полная инициализация ДО сигнала
        InitAudio();
        CacheInitialPlayerTransform();

        isGameInitialized = true; // флаг готовности игры для API       
        
            YG2.GameReadyAPI();
            gameReadyAPICalled = true;

        // If SDK available, load cloud save now
        if (YG2.isSDKEnabled) LoadYGSave();

        // Остальное (fastStart, ShowMenu и т.д.)
        if (fastStart)
        {
            fastStart = false;
            ShowGameUI(true);
        }
        else
        {
            ShowMenu();
        }

        if (globalSirenSource != null && (IsGameOver || MenuCanvas.activeSelf)) 
        {
            globalSirenSource.Stop();
        }
    }

    // Кэширование начальной позиции/ротации игрока.
    // Вызывается и в Awake, и в Start на случай, если объект игрока создаётся позже.
    private void CacheInitialPlayerTransform()
    {
        if (initialPlayerCached) return;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (playerTransform != null)
        {
            initialPlayerPosition = playerTransform.position;
            initialPlayerRotation = playerTransform.rotation;
            initialPlayerCached = true;
        }
    }

    private void InitAudio()
    {
        // Музыка
        if (PlayerPrefs.HasKey("MusicMuted")) isMusicPlaying = PlayerPrefs.GetInt("MusicMuted") == 0;
        else isMusicPlaying = true;

        if (isMusicPlaying) PlayBackgroundMusic(); else StopBackgroundMusic();

        // Звуки
        if (PlayerPrefs.HasKey("soundMuted")) isSoundPlaying = PlayerPrefs.GetInt("soundMuted") == 0;
        else isSoundPlaying = true;

        if (isSoundPlaying)
        {
            AudioListener.volume = 1f;
            if (blockSoundImage != null) blockSoundImage.SetActive(false);
        }
        else
        {
            AudioListener.volume = 0f;
            if (blockSoundImage != null) blockSoundImage.SetActive(true);
        }
        
        Debug.Log($"[Audio Init] Music: {isMusicPlaying}, Sound: {isSoundPlaying}");
    }

    private void Update()
    {
        if (ShopManager.Instance != null && totalLifetimeCoinsText != null)
            totalLifetimeCoinsText.text = ShopManager.Instance.GetTotalCoins().ToString();
    }

    // --- СИСТЕМА ЯЗЫКОВ ---

    private void LoadLanguage()
    {
        int savedLangIndex = PlayerPrefs.GetInt(LANGUAGE_KEY, 0);
        SetLanguage(savedLangIndex);
    }

    public void SetLanguage(int index)
    {
        if (index == 0) currentLanguage = Language.Russian;
        else if (index == 1) currentLanguage = Language.English;
        else if (index == 2) currentLanguage = Language.Turkish;
        else if (index == 3) currentLanguage = Language.Spanish;
        else if (index == 4) currentLanguage = Language.Portuguese;
        else if (index == 5) currentLanguage = Language.German;
        else if (index == 6) currentLanguage = Language.French;
        else if (index == 7) currentLanguage = Language.Italian;
        else if (index == 8) currentLanguage = Language.Dutch;
        else if (index == 9) currentLanguage = Language.Uzbek;
        // else if (index == 10) currentLanguage = Language.Kazakh; // Kazakh removed

        UpdateLocalizedTexts();

        // Обновление рамок
        for (int i = 0; i < languageFrames.Length; i++)
        {
            if (languageFrames[i] != null)
                languageFrames[i].SetActive(i == index);
        }
        if (escapeTimer != null) escapeTimer.SetLanguage(currentLanguage);
        
        // Синхронизация с SDK
        string code = "en";
        if (index == 0) code = "ru";
        else if (index == 2) code = "tr";
        else if (index == 3) code = "es";
        else if (index == 4) code = "pt";
        else if (index == 5) code = "de";
        else if (index == 6) code = "fr";
        else if (index == 7) code = "it";
        else if (index == 8) code = "nl";
        else if (index == 9) code = "uz";
        // else if (index == 10) code = "kk"; // Kazakh removed
        
        if (YG2.lang != code) YG2.SwitchLanguage(code);


        PlayerPrefs.SetInt(LANGUAGE_KEY, index);
        PlayerPrefs.Save();

        // Persist to cloud as well
        SaveYGData();
    }

    public void UpdateLocalizedTexts()
    {
        // Переводы всех текстов
        switch (currentLanguage)
        {
            case Language.Russian:
                SetTexts("Нажмите, чтобы начать", "Почти получилось!", "Возрождение", "Начать заново");
                break;
            case Language.English:
                SetTexts("Press to start", "Almost there!", "Revive", "Restart");
                break;
            case Language.Turkish:
                SetTexts("Başlamak için basın", "Az kalsın oluyordu!", "Yeniden canlan", "Yeniden başlat");
                break;
            case Language.Spanish:
                SetTexts("Presiona para comenzar", "¡Casi lo logras!", "Revivir", "Reiniciar");
                break;
            case Language.Portuguese:
                SetTexts("Pressione para iniciar", "Quase conseguiu!", "Reviver", "Reiniciar");
                break;
            case Language.German:
                SetTexts("Zum Starten drücken", "Fast geschafft!", "Wiederbeleben", "Neustart");
                break;
            case Language.French:
                SetTexts("Appuyez pour commencer", "Presque réussi !", "Ressusciter", "Recommencer");
                break;
            case Language.Italian:
                SetTexts("Premi per iniziare", "Quasi ce l'hai fatta!", "Rinascere", "Ricomincia");
                break;
            case Language.Dutch:
                SetTexts("Druk om te starten", "Bijna gelukt!", "Herleven", "Opnieuw starten");
                break;
            case Language.Uzbek:
                SetTexts("Boshlash uchun bosing", "Deyarli muvaffaq!", "Qayta tiklash", "Qayta boshlash");
                break;
            // case Language.Kazakh:
            //     SetTexts("Басу үшін басыңыз", "Сәтті болды!", "Қайта өмір сүндіру", "Қайта бастау", "Тілді таңдаңыз", "Жалғастыру");
            //     break;
        }}

    // Вспомогательный метод для установки текстов
    private void SetTexts(string start, string caught, string revive, string restart)
    {
        if (pressToStartText != null) pressToStartText.text = start;
        if (caughtText != null) caughtText.text = caught;
        if (reviveButtonText != null) reviveButtonText.text = revive;
        if (restartButtonText != null) restartButtonText.text = restart;
    }

    // --- НОВЫЕ МЕХАНИКИ (РЕСТАРТ И ВОЗРОЖДЕНИЕ) ---

    // 1. Метод для ЦЕНТРАЛЬНОЙ кнопки (Возрождение за Rewarded)
    // Вешай этот метод на кнопку "Второй шанс"
    public void ReviveForAd()
    {
        // Подписываемся на закрытие рекламы и на ошибку — ревайв выполним только после закрытия
        pendingRevive = false;
        YG2.onCloseRewardedAdv += OnRewardAdClosed;
        YG2.onErrorRewardedAdv += OnRewardAdClosed;

        // Просим SDK показать рекламу. Колбэк срабатывает при успешном получении вознаграждения.
        YG2.RewardedAdvShow("revive_player", () => { pendingRevive = true; });
    }

    private void OnRewardAdClosed()
    {
        YG2.onCloseRewardedAdv -= OnRewardAdClosed;
        YG2.onErrorRewardedAdv -= OnRewardAdClosed;

        // Если пользователь действительно получил вознаграждение — выполняем ревайв
        if (pendingRevive)
        {
            // Сбрасываем возможную паузу SDK
            try { YG2.PauseGame(false); } catch { }
            AudioListener.pause = false;
            Time.timeScale = 1f;

            PerformRevive();
        }
        pendingRevive = false;
    }

    private void PerformRevive()
    {
        IsGameOver = false;

        // --- СБРОС МАШИНЫ ---
        // Ищем объект машины (playerCar) через PlayerTransformFollower, если есть
        PlayerTransformFollower follower = FindAnyObjectByType<PlayerTransformFollower>();
        Transform carTransform = null;
        if (follower != null && follower.playerCar != null)
        {
            carTransform = follower.playerCar;
        }
        else if (playerTransform != null)
        {
            carTransform = playerTransform.root != null ? playerTransform.root : playerTransform;
        }

        if (carTransform != null)
        {
            carTransform.position = initialPlayerPosition;
            carTransform.rotation = initialPlayerRotation;

            Rigidbody rb = carTransform.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = initialPlayerPosition;
                rb.rotation = initialPlayerRotation;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // Синхронизируем физику после телепорта
        Physics.SyncTransforms();
        

        // Включаем интерфейс игры (это запустит сирену и вернет управление)
        // Показываем UI и НЕ сбрасываем таймер (resume)
        ShowGameUI(false);

        // Сбрасываем состояние полиции
        var cops = Object.FindObjectsByType<PoliceCarAI>(FindObjectsSortMode.None);
        foreach (var c in cops)
        {
            if (c != null)
            {
                c.ResetAI();
                // Если есть поле isCaught, сбрасываем его
                var caughtField = c.GetType().GetField("isCaught");
                if (caughtField != null && caughtField.FieldType == typeof(bool))
                    caughtField.SetValue(c, false);
            }
        }

        // Важно: Мы НЕ сбрасываем таймер, просто продолжаем его (EscapeTimerTMP.ResumeTimer())
        if (escapeTimer != null) escapeTimer.ResumeTimer();
    }

    // 2. Метод для НИЖНЕЙ кнопки (Полный рестарт с Interstitial)
    // Вешай этот метод на кнопку "Начать заново"
    public void RestartWithAdAndChase()
    {
        // Подписываемся на закрытие/ошибку межстраничной рекламы
        YG2.onCloseInterAdv += FastRestartLevel; 
        YG2.onErrorInterAdv += FastRestartLevel; 
        
        // Показываем рекламу
        YG2.InterstitialAdvShow();
    }

    private void FastRestartLevel()
    {
        // Отписка
        YG2.onCloseInterAdv -= FastRestartLevel;
        YG2.onErrorInterAdv -= FastRestartLevel;

        // Ставим флаг "Быстрый старт"
        fastStart = true;

        // Перезагружаем сцену
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // --- СТАРЫЕ МЕТОДЫ (AUDIO И ПРОЧЕЕ) ---

    public void ToggleVolume()
    {
        PlayerPrefs.SetInt("soundMuted", isSoundPlaying ? 0 : 1);
        PlayerPrefs.Save();
        isSoundPlaying = !isSoundPlaying;
        AudioListener.volume = isSoundPlaying ? 1f : 0f;
        if (blockSoundImage != null) blockSoundImage.SetActive(!isSoundPlaying);
    }

    public void ToggleMusic()
    {
        isMusicPlaying = !isMusicPlaying;
        PlayerPrefs.SetInt("MusicMuted", isMusicPlaying ? 0 : 1);
        PlayerPrefs.Save();
    
        if (isMusicPlaying) PlayBackgroundMusic(); else StopBackgroundMusic();
    }

    private void PauseBackgroundMusic() { if (BackgroundMusic != null && BackgroundMusic.isPlaying) BackgroundMusic.Pause(); }
    private void UnPauseBackgroundMusic() { if (BackgroundMusic != null && !BackgroundMusic.isPlaying) BackgroundMusic.Play(); }
    private void StopBackgroundMusic() { if (BackgroundMusic != null) BackgroundMusic.Stop(); isMusicPlaying = false; if (blockMusicImage != null) blockMusicImage.SetActive(true); }
    private void PlayBackgroundMusic() { if (BackgroundMusic != null && !BackgroundMusic.isPlaying) BackgroundMusic.Play(); isMusicPlaying = true; if (blockMusicImage != null) blockMusicImage.SetActive(false); }

    // --- УПРАВЛЕНИЕ UI ---

    private void SetAllCanvasesInactive()
    {
        if (MenuCanvas != null) MenuCanvas.SetActive(false);
        if (TimeCanvas != null) TimeCanvas.SetActive(false);
        if (LoseCanvas != null) LoseCanvas.SetActive(false);
        if (MobileCanvas != null) MobileCanvas.SetActive(false);
        if (SettingsCanvas != null) SettingsCanvas.SetActive(false);
        if (ShopCanvas != null) ShopCanvas.SetActive(false);
    }

    public void ShowMenu()
    {
        if (IsGameOver) return;
        Time.timeScale = 0f;
        SetAllCanvasesInactive();
        if (MenuCanvas != null) MenuCanvas.SetActive(true);
        if (globalSirenSource != null) globalSirenSource.Stop();
    }

    public void ShowGameUI()
    {
        if (!gameReadyAPICalled || !isGameInitialized) return;
        ShowGameUI(true);
    }

    public void ShowGameUI(bool resetTimer)
    {
        if (!gameReadyAPICalled || !isGameInitialized) return;

        IsGameOver = false; // Сбрасываем флаг проигрыша
        
        if (globalSirenSource != null) globalSirenSource.Play();

        // Возобновляем музыку (если она была на паузе при проигрыше или переходе в меню)
        if (isMusicPlaying) UnPauseBackgroundMusic();
        
        Time.timeScale = 1f;
        SetAllCanvasesInactive();
        if (TimeCanvas != null) TimeCanvas.SetActive(true);
        
        if (MobileCanvas != null)
        {
            if (Application.isMobilePlatform == true || showMobileCanvasInEditor == true)
                MobileCanvas.SetActive(true);
            else
                MobileCanvas.SetActive(false);
        }
        
        // Запускаем таймер (reset или resume в зависимости от флага)
        if (escapeTimer != null)
        {
            if (resetTimer) escapeTimer.StartTimer();
            else escapeTimer.ResumeTimer();
        }

        // пульсация теперь управляется компонентом `ReviveButtonPulse` на кнопке
    }

    public void ShowLoseScreen()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        
        Time.timeScale = 0f;
        SetAllCanvasesInactive();
        if (LoseCanvas != null) LoseCanvas.SetActive(true);
        
        if (globalSirenSource != null) globalSirenSource.Stop();
        // Паузируем музыку вместо полной остановки (сохраняет позицию для возрождения)
        if (isMusicPlaying) PauseBackgroundMusic();
        if (loseSound != null) loseSound.Play();
        
        if (escapeTimer != null) escapeTimer.StopTimer();
        if (ShopManager.Instance != null) ShopManager.Instance.SaveCoins();
        SaveYGData();
        // Пульсация кнопки возрождения выполняется через компонент `ReviveButtonPulse` на самой кнопке
    }

    public void ShowSettings()
    {
        Time.timeScale = 0f;
        SetAllCanvasesInactive();
        if (SettingsCanvas != null) SettingsCanvas.SetActive(true);
    }

    public void ShowShop()
    {
        Time.timeScale = 0f;
        SetAllCanvasesInactive();
        if (ShopCanvas != null) ShopCanvas.SetActive(true);
        if (ShopManager.Instance != null) ShopManager.Instance.PopulateShopUI();
        if (gameCamera != null) gameCamera.transform.position += new Vector3(10f, 0f, 0f);
    }

    public void leaveShop()
    {
        ShowMenu();
        if (gameCamera != null) gameCamera.transform.position -= new Vector3(10f, 0f, 0f);
    }

    // --- РЕКЛАМА (СТАРЫЕ МЕТОДЫ) ---

    // Оставляем для совместимости, но для геймплея лучше использовать RestartWithAdAndChase
    public void RestartCurrentScene()
    {
        YG2.onCloseInterAdv += ReloadLevelStandard;
        YG2.onErrorInterAdv += ReloadLevelStandard;
        YG2.InterstitialAdvShow();
    }

    private void ReloadLevelStandard()
    {
        YG2.onCloseInterAdv -= ReloadLevelStandard;
        YG2.onErrorInterAdv -= ReloadLevelStandard;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ShowRewardAdForCoins()
    {
        YG2.RewardedAdvShow("reward100coins", () =>
        {
            if (ShopManager.Instance != null)
            {
                ShopManager.Instance.AddMoney(50);
                UpdateTotalLifetimeCoinsDisplay();
                SaveYGData(); // Сохраняем в облако
            }
        });
    }

    public void AddCollectedCoin(int amount)
    {
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.AddMoney(amount);
            SaveYGData();
        }
    }

    private void UpdateTotalLifetimeCoinsDisplay()
    {
        if (totalLifetimeCoinsText != null && ShopManager.Instance != null)
            totalLifetimeCoinsText.text = ShopManager.Instance.GetTotalCoins().ToString();
    }

    // Load save data from Yandex (saves)
    private void LoadYGSave()
    {
        if (YG2.saves == null) return;

        // Load coins and cars from cloud
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.LoadFromCloud();
        }
    }

    // Save current important state to Yandex cloud
    public void SaveYGData()
    {
        if (YG2.saves == null) return;

        if (ShopManager.Instance != null)
            YG2.saves.totalCoins = ShopManager.Instance.GetTotalCoins();

        YG2.SaveProgress();
    }

    // Pulsing moved to `ReviveButtonPulse` component attached to the revive button.
}