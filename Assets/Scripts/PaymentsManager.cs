using UnityEngine;
using YG;
using TMPro;

public class PaymentsManager : MonoBehaviour
{
    public static PaymentsManager Instance { get; private set; }

    [System.Serializable]
    public class PaymentProduct
    {
        public string id;           // "coins_100", "coins_200", etc.
        public int coins;           // 100, 200, 300, 400
        public int priceYAN;        // 29, 49, 79, 99 (YAN - Yandex internal currency, 1 YAN = 1 RUB)
    }

    [System.Serializable]
    public class LocalizedText
    {
        public string russian;
        public string english;
        public string turkish;
        public string spanish;
        public string portuguese;
        public string german;
        public string french;
        public string italian;
        public string dutch;
        public string uzbek;

        public string GetText(UIManager.Language language)
        {
            switch (language)
            {
                case UIManager.Language.Russian: return russian;
                case UIManager.Language.English: return english;
                case UIManager.Language.Turkish: return turkish;
                case UIManager.Language.Spanish: return spanish;
                case UIManager.Language.Portuguese: return portuguese;
                case UIManager.Language.German: return german;
                case UIManager.Language.French: return french;
                case UIManager.Language.Italian: return italian;
                case UIManager.Language.Dutch: return dutch;
                case UIManager.Language.Uzbek: return uzbek;
                default: return english;
            }
        }
    }

    [SerializeField] private PaymentProduct[] products = new PaymentProduct[]
    {
        new PaymentProduct { id = "coins_100", coins = 100, priceYAN = 29 },
        new PaymentProduct { id = "coins_200", coins = 200, priceYAN = 49 },
        new PaymentProduct { id = "coins_300", coins = 300, priceYAN = 79 },
        new PaymentProduct { id = "coins_400", coins = 400, priceYAN = 99 }
    };

    [SerializeField] private LocalizedText[] productTitles = new LocalizedText[]
    {
        new LocalizedText 
        { 
            russian = "100 Монет",
            english = "100 Coins",
            turkish = "100 Para",
            spanish = "100 Monedas",
            portuguese = "100 Moedas",
            german = "100 Münzen",
            french = "100 Pièces",
            italian = "100 Monete",
            dutch = "100 Munten",
            uzbek = "100 Tangalar"
        },
        new LocalizedText 
        { 
            russian = "200 Монет",
            english = "200 Coins",
            turkish = "200 Para",
            spanish = "200 Monedas",
            portuguese = "200 Moedas",
            german = "200 Münzen",
            french = "200 Pièces",
            italian = "200 Monete",
            dutch = "200 Munten",
            uzbek = "200 Tangalar"
        },
        new LocalizedText 
        { 
            russian = "300 Монет",
            english = "300 Coins",
            turkish = "300 Para",
            spanish = "300 Monedas",
            portuguese = "300 Moedas",
            german = "300 Münzen",
            french = "300 Pièces",
            italian = "300 Monete",
            dutch = "300 Munten",
            uzbek = "300 Tangalar"
        },
        new LocalizedText 
        { 
            russian = "400 Монет",
            english = "400 Coins",
            turkish = "400 Para",
            spanish = "400 Monedas",
            portuguese = "400 Moedas",
            german = "400 Münzen",
            french = "400 Pièces",
            italian = "400 Monete",
            dutch = "400 Munten",
            uzbek = "400 Tangalar"
        }
    };

    [SerializeField] private LocalizedText[] productDescriptions = new LocalizedText[]
    {
        new LocalizedText 
        { 
            russian = "Получите 100 бонусных монет",
            english = "Get 100 bonus coins",
            turkish = "100 bonus para alın",
            spanish = "Obtén 100 monedas bonus",
            portuguese = "Obtenha 100 moedas bônus",
            german = "Erhalten Sie 100 Bonusmünzen",
            french = "Obtenez 100 pièces bonus",
            italian = "Ottieni 100 monete bonus",
            dutch = "Ontvang 100 bonusmunten",
            uzbek = "100 bonus tangalar oling"
        },
        new LocalizedText 
        { 
            russian = "Получите 200 бонусных монет",
            english = "Get 200 bonus coins",
            turkish = "200 bonus para alın",
            spanish = "Obtén 200 monedas bonus",
            portuguese = "Obtenha 200 moedas bônus",
            german = "Erhalten Sie 200 Bonusmünzen",
            french = "Obtenez 200 pièces bonus",
            italian = "Ottieni 200 monete bonus",
            dutch = "Ontvang 200 bonusmunten",
            uzbek = "200 bonus tangalar oling"
        },
        new LocalizedText 
        { 
            russian = "Получите 300 бонусных монет",
            english = "Get 300 bonus coins",
            turkish = "300 bonus para alın",
            spanish = "Obtén 300 monedas bonus",
            portuguese = "Obtenha 300 moedas bônus",
            german = "Erhalten Sie 300 Bonusmünzen",
            french = "Obtenez 300 pièces bonus",
            italian = "Ottieni 300 monete bonus",
            dutch = "Ontvang 300 bonusmunten",
            uzbek = "300 bonus tangalar oling"
        },
        new LocalizedText 
        { 
            russian = "Получите 400 бонусных монет",
            english = "Get 400 bonus coins",
            turkish = "400 bonus para alın",
            spanish = "Obtén 400 monedas bonus",
            portuguese = "Obtenha 400 moedas bônus",
            german = "Erhalten Sie 400 Bonusmünzen",
            french = "Obtenez 400 pièces bonus",
            italian = "Ottieni 400 monete bonus",
            dutch = "Ontvang 400 bonusmunten",
            uzbek = "400 bonus tangalar oling"
        }
    };

    private void Awake()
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
    }

    private void OnEnable()
    {
        YG2.onPurchaseSuccess += OnPurchaseSuccess;
        YG2.onPurchaseFailed += OnPurchaseFailed;
    }

    private void OnDisable()
    {
        YG2.onPurchaseSuccess -= OnPurchaseSuccess;
        YG2.onPurchaseFailed -= OnPurchaseFailed;
    }

    private void Start()
    {
        // Обработать незавершённые покупки при старте
        YG2.ConsumePurchases();
    }

    /// <summary>
    /// Успешная покупка - добавляем монеты и подтверждаем потребление
    /// </summary>
    private void OnPurchaseSuccess(string id)
    {
        Debug.Log($"[Payments] Purchase successful: {id}");

        foreach (var product in products)
        {
            if (product.id == id)
            {
                // Добавляем монеты
                if (ShopManager.Instance != null)
                {
                    ShopManager.Instance.AddMoney(product.coins);
                    Debug.Log($"[Payments] Added {product.coins} coins for purchase {id}");
                    
                    // Сохраняем в облако
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.SaveYGData();
                    }
                }
                return;
            }
        }

        Debug.LogWarning($"[Payments] Unknown product ID: {id}");
    }

    /// <summary>
    /// Неудачная покупка
    /// </summary>
    private void OnPurchaseFailed(string id)
    {
        Debug.LogWarning($"[Payments] Purchase failed: {id}");
    }

    /// <summary>
    /// Открыть окно покупки по ID продукта
    /// </summary>
    public void BuyProduct(string productId)
    {
        if (!YG2.isSDKEnabled)
        {
            Debug.LogWarning("[Payments] SDK is not enabled");
            return;
        }

        Debug.Log($"[Payments] Opening purchase window for: {productId}");
        YG2.BuyPayments(productId);
    }

    /// <summary>
    /// Удобный метод для кнопок - по индексу продукта (0, 1, 2, 3)
    /// </summary>
    public void BuyProductByIndex(int index)
    {
        if (index >= 0 && index < products.Length)
        {
            BuyProduct(products[index].id);
        }
        else
        {
            Debug.LogError($"[Payments] Invalid product index: {index}");
        }
    }

    /// <summary>
    /// Получить локализованное название товара по индексу
    /// </summary>
    public string GetProductTitle(int index)
    {
        if (index < 0 || index >= productTitles.Length)
            return "Unknown Product";

        if (UIManager.Instance == null)
            return productTitles[index].english;

        return productTitles[index].GetText(UIManager.Instance.currentLanguage);
    }

    /// <summary>
    /// Получить локализованное описание товара по индексу
    /// </summary>
    public string GetProductDescription(int index)
    {
        if (index < 0 || index >= productDescriptions.Length)
            return "";

        if (UIManager.Instance == null)
            return productDescriptions[index].english;

        return productDescriptions[index].GetText(UIManager.Instance.currentLanguage);
    }

    /// <summary>
    /// Обновить текст UI элемента при смене языка
    /// </summary>
    public void UpdateProductUI(int index, TMP_Text titleText, TMP_Text descriptionText)
    {
        if (titleText != null)
            titleText.text = GetProductTitle(index);
        
        if (descriptionText != null)
            descriptionText.text = GetProductDescription(index);
    }
}
