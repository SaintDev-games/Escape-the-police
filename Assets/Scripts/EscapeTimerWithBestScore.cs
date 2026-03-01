using UnityEngine;
using TMPro;
using YG;

public class EscapeTimerTMP : MonoBehaviour
{
    private const string BEST_TIME_KEY = "BestEscapeTime";

    [Header("Текстовые поля UI")]
    public TMP_Text[] currentTimeTexts; 
    public TMP_Text[] bestTimeTexts; 

    private float currentTime = 0f;
    private float bestTime = 0f;
    private bool isRunning = false;

    public UIManager.Language currentLanguage = UIManager.Language.Russian;
    private const string LB_NAME = "BestTimeLeaderboard";

    void Start()
    {
        // Try loading from cloud first, fallback to PlayerPrefs
        if (YG2.saves != null && YG2.saves.bestEscapeTime > 0)
            bestTime = YG2.saves.bestEscapeTime;
        else
            bestTime = PlayerPrefs.GetFloat(BEST_TIME_KEY, 0.0f);
        
        UpdateLocalizedTexts();
    }

    void Update()
    {
        if (isRunning)
        {
            currentTime += Time.deltaTime;
            UpdateCurrentTimeDisplay();

            if (currentTime > bestTime)
            {
                bestTime = currentTime;
                UpdateBestTimeDisplay();
            }
        }
    }

    public void StartTimer()
    {
        currentTime = 0f;
        isRunning = true;
        UpdateCurrentTimeDisplay();
    }

    // Продолжить таймер без обнуления (для ревайва)
    public void ResumeTimer()
    {
        isRunning = true;
        UpdateCurrentTimeDisplay();
    }

    // Поставить таймер на паузу (для рекламы)
    public void PauseTimer()
    {
        isRunning = false;
    }

    // Полный сброс таймера (новая игра)
    public void ResetTimer()
    {
        currentTime = 0f;
        isRunning = false;
        // Load from cloud if available, else from PlayerPrefs
        if (YG2.saves != null && YG2.saves.bestEscapeTime > 0)
            bestTime = YG2.saves.bestEscapeTime;
        else
            bestTime = PlayerPrefs.GetFloat(BEST_TIME_KEY, 0.0f);
        UpdateCurrentTimeDisplay();
        UpdateBestTimeDisplay();
    }

    public void StopTimer()
    {
        if (isRunning)
        {
            isRunning = false;
            if (bestTime > PlayerPrefs.GetFloat(BEST_TIME_KEY, 0.0f))
            {
                PlayerPrefs.SetFloat(BEST_TIME_KEY, bestTime);
                PlayerPrefs.Save();
                
                // Save to cloud
                if (YG2.saves != null)
                {
                    YG2.saves.bestEscapeTime = bestTime;
                    YG2.SaveProgress();
                }
                
                YG2.SetLBTimeConvert(LB_NAME, bestTime);
                UpdateBestTimeDisplay();
            }
        }
    }
            
            

    private void UpdateCurrentTimeDisplay()
    {
        string prefix = "";
        string suffix = "";

        // Развернутая логика для всех 11 языков
        switch (currentLanguage)
        {
            case UIManager.Language.Russian: prefix = "ВРЕМЯ"; suffix = "сек"; break;
            case UIManager.Language.English: prefix = "TIME"; suffix = "sec"; break;
            case UIManager.Language.Turkish: prefix = "ZAMAN"; suffix = "sn"; break;
            case UIManager.Language.Spanish: prefix = "TIEMPO"; suffix = "seg"; break;
            case UIManager.Language.Portuguese: prefix = "TEMPO"; suffix = "seg"; break;
            case UIManager.Language.German: prefix = "ZEIT"; suffix = "sek"; break;
            case UIManager.Language.French: prefix = "TEMPS"; suffix = "sec"; break;
            case UIManager.Language.Italian: prefix = "TEMPO"; suffix = "sec"; break;
            case UIManager.Language.Dutch: prefix = "TIJD"; suffix = "sec"; break;
            case UIManager.Language.Uzbek: prefix = "VAQT"; suffix = "sek"; break;
        }

        string timeVal = currentTime.ToString("F1");
        timeVal = timeVal.Replace('.', ',');
        string timeText = $"{prefix}: {timeVal} {suffix}";

        foreach (var text in currentTimeTexts)
        {
            if (text != null) text.text = timeText;
        }
    }

    private void UpdateBestTimeDisplay()
    {
        string prefix = "";
        string suffix = "";

        // Развернутая логика для всех 11 языков
        switch (currentLanguage)
        {
            case UIManager.Language.Russian: prefix = "ЛУЧШЕЕ"; suffix = "сек"; break;
            case UIManager.Language.English: prefix = "BEST"; suffix = "sec"; break;
            case UIManager.Language.Turkish: prefix = "EN İYİ"; suffix = "sn"; break;
            case UIManager.Language.Spanish: prefix = "MEJOR"; suffix = "seg"; break;
            case UIManager.Language.Portuguese: prefix = "MELHOR"; suffix = "seg"; break;
            case UIManager.Language.German: prefix = "BESTE"; suffix = "sek"; break;
            case UIManager.Language.French: prefix = "RECORD"; suffix = "sec"; break;
            case UIManager.Language.Italian: prefix = "MIGLIORE"; suffix = "sec"; break;
            case UIManager.Language.Dutch: prefix = "BESTE"; suffix = "sec"; break;
            case UIManager.Language.Uzbek: prefix = "ENG YAXSHI"; suffix = "sek"; break;
        }

        string bestVal = bestTime.ToString("F1");
        bestVal = bestVal.Replace('.', ',');
        string bestText = $"{prefix}: {bestVal} {suffix}";

        foreach (var text in bestTimeTexts)
        {
            if (text != null) text.text = bestText;
        }
    }

    public void UpdateLocalizedTexts()
    {
        UpdateCurrentTimeDisplay();
        UpdateBestTimeDisplay();
    }

    public void SetLanguage(UIManager.Language newLanguage)
    {
        currentLanguage = newLanguage;
        UpdateLocalizedTexts();
    }
    public void ResetBestTime()
    {
        bestTime = 0f;
        PlayerPrefs.SetFloat(BEST_TIME_KEY, 0f);
        PlayerPrefs.Save();
        UpdateBestTimeDisplay();
    }

    public float GetBestTime()
    {
        return bestTime;
    }
}