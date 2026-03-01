using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using YG;

public class ShopManager : MonoBehaviour
{

    [System.Serializable]
    public class CarEntry
    {
        public string carName = "New Car";
        public int price = 100;
        public GameObject carObject; // Ссылка на объект машины в сцене
    }

    public static ShopManager Instance { get; private set; }

    [Header("Shop Settings")]
    public int initialPlayerMoney = 0;
    public string initialUnlockedCarName = "DefaultCar";
    public List<CarEntry> availableCars;

    [Header("UI Elements")]
    public TextMeshProUGUI playerMoneyText;
    public Button[] carButtons;

    [Header("Player Car Control")]
    public PlayerTransformFollower playerTransformFollower;

    [SerializeField] private int currentPlayerMoney;
    private List<string> unlockedCarNames = new List<string>();
    private string selectedCarName;
    private GameObject currentPlayerCar;

    private const string MONEY_KEY = "PlayerMoney";
    private const string UNLOCKED_CARS_KEY = "UnlockedCars";
    private const string SELECTED_CAR_KEY = "SelectedCar";
    private const string FIRST_LAUNCH_KEY = "FirstLaunch";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        LoadPlayerData();
    }

    void Start()
    {
        PopulateShopUI();
        UpdatePlayerMoneyUI();
        ActivateSelectedCar();
    }

    private void LoadPlayerData()
    {
        if (PlayerPrefs.GetInt(FIRST_LAUNCH_KEY, 0) == 0)
        {
            currentPlayerMoney = initialPlayerMoney;
            unlockedCarNames.Add(initialUnlockedCarName);
            selectedCarName = initialUnlockedCarName;
            PlayerPrefs.SetInt(FIRST_LAUNCH_KEY, 1);
            SavePlayerData();
        }
        else
        {
            // Load from PlayerPrefs only during Awake (cloud will load later)
            currentPlayerMoney = PlayerPrefs.GetInt(MONEY_KEY, initialPlayerMoney);
            unlockedCarNames = PlayerPrefs.GetString(UNLOCKED_CARS_KEY, "").Split(',').Where(s => !string.IsNullOrEmpty(s)).ToList();
            selectedCarName = PlayerPrefs.GetString(SELECTED_CAR_KEY, initialUnlockedCarName);
        }
    }

    /// <summary>
    /// Load from cloud - вызывается из UIManager.LoadYGSave() ПОСЛЕ инициализации облака
    /// </summary>
    public void LoadFromCloud()
    {
        if (YG2.saves == null) return;

        // Загружаем монеты
        if (YG2.saves.totalCoins > 0)
        {
            currentPlayerMoney = YG2.saves.totalCoins;
        }

        // Загружаем машины
        if (!string.IsNullOrEmpty(YG2.saves.unlockedCarsJson))
        {
            try
            {
                CarListWrapper wrapper = JsonUtility.FromJson<CarListWrapper>(YG2.saves.unlockedCarsJson);
                if (wrapper != null && wrapper.carNames != null && wrapper.carNames.Count > 0)
                {
                    unlockedCarNames = new List<string>(wrapper.carNames);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ShopManager] Failed to load cars from cloud: {e.Message}");
            }
        }

        UpdatePlayerMoneyUI();
    }

    private void SavePlayerData()
    {
        PlayerPrefs.SetInt(MONEY_KEY, currentPlayerMoney);
        PlayerPrefs.SetString(UNLOCKED_CARS_KEY, string.Join(",", unlockedCarNames));
        PlayerPrefs.SetString(SELECTED_CAR_KEY, selectedCarName);
        PlayerPrefs.Save();
        
        // Save to cloud
        if (YG2.saves != null)
        {
            YG2.saves.totalCoins = currentPlayerMoney;
            YG2.saves.unlockedCarsJson = JsonUtility.ToJson(new CarListWrapper { carNames = unlockedCarNames });
            YG2.SaveProgress();
        }
    }

    private void UpdatePlayerMoneyUI()
    {
        if (playerMoneyText != null)
        {
            playerMoneyText.text = $"{currentPlayerMoney}";
        }
    }

    public void PopulateShopUI()
    {
        for (int i = 0; i < carButtons.Length; i++)
        {
            if (i < availableCars.Count)
            {
                CarEntry car = availableCars[i];
                Button button = carButtons[i];

                button.gameObject.SetActive(true);

                TextMeshProUGUI carPriceText = button.transform.Find("CarPriceText")?.GetComponent<TextMeshProUGUI>();
                Image selectionImage = button.transform.Find("SelectionImage")?.GetComponent<Image>();

                // --- Вот здесь: если машина куплена, цена скрывается ---
                if (unlockedCarNames.Contains(car.carName))
                {
                    if (carPriceText != null)
                        carPriceText.gameObject.SetActive(false); // Скрываем цену

                    if (selectionImage != null)
                        selectionImage.gameObject.SetActive(selectedCarName == car.carName);

                    button.interactable = true;
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => SelectCar(car));
                }
                else
                {
                    if (carPriceText != null)
                    {
                        carPriceText.gameObject.SetActive(true); // Показываем цену
                        carPriceText.text = $"{car.price} <sprite index=0>";
                        carPriceText.color = currentPlayerMoney >= car.price ? Color.white : Color.black;
                    }

                    if (selectionImage != null)
                        selectionImage.gameObject.SetActive(false);

                    button.interactable = currentPlayerMoney >= car.price;
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => BuyCar(car));
                }
            }
            else
            {
                carButtons[i].gameObject.SetActive(false);
            }
        }
    }

    public void BuyCar(CarEntry carToBuy)
    {
        if (unlockedCarNames.Contains(carToBuy.carName))
        {
            Debug.Log($"{carToBuy.carName} is already unlocked.");
            return;
        }

        if (currentPlayerMoney >= carToBuy.price)
        {
            currentPlayerMoney -= carToBuy.price;
            unlockedCarNames.Add(carToBuy.carName);
            SavePlayerData();
            PopulateShopUI();
        }
        else
        {
            Debug.Log("Not enough money to buy this car.");
        }
    }

    public void SelectCar(CarEntry carToSelect)
    {
        if (unlockedCarNames.Contains(carToSelect.carName))
        {
            selectedCarName = carToSelect.carName;
            SavePlayerData();
            PopulateShopUI();
            ActivateSelectedCar();
        }
    }

    private void ActivateSelectedCar()
    {
        foreach (var car in availableCars)
        {
            if (car.carObject != null)
                car.carObject.SetActive(car.carName == selectedCarName);

            if (car.carName == selectedCarName)
            {
                currentPlayerCar = car.carObject;
                if (playerTransformFollower != null)
                    playerTransformFollower.playerCar = currentPlayerCar.transform;
            }
        }
    }

    public void AddMoney(int amount)
    {
        currentPlayerMoney += amount;
        UpdatePlayerMoneyUI();
        SavePlayerData(); // Гарантирует сохранение в PlayerPrefs и облако
    }

    /// <summary>
    /// Полная перезагрузка данных после синхронизации с облаком
    /// Обновляет UI магазина и активирует выбранную машину
    /// </summary>
    public void ReloadFromCloud()
    {
        LoadFromCloud();
        PopulateShopUI();
        ActivateSelectedCar();
    }

    public void ResetPlayerData()
    {
        currentPlayerMoney = initialPlayerMoney;
        unlockedCarNames.Clear();
        unlockedCarNames.Add(initialUnlockedCarName);
        selectedCarName = initialUnlockedCarName;
        SavePlayerData();
        PopulateShopUI();
        ActivateSelectedCar();
    }

    public void SaveCoins()
    {
        SavePlayerData();
    }

    public int GetTotalCoins()
    {
        return currentPlayerMoney;
    }

    [System.Serializable]
    public class CarListWrapper
    {
        public List<string> carNames = new List<string>();
    }
}