using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Простая пульсация кнопки без DOTween
public class ReviveButtonPulse : MonoBehaviour
{
    [Tooltip("Если пусто — попытается взять компонент Button на том же объекте")]
    public Button targetButton;

    [Tooltip("Дополнительные цели для пульсации (можно добавить надписи и другие UI-объекты)")]
    public Transform[] additionalTargets;
    
    [Tooltip("UI Text-надписи, которые также будут пульсировать")]
    public Text[] textTargets;

    [Tooltip("TextMeshPro UGUI-надписи, которые также будут пульсировать")]
    public TextMeshProUGUI[] tmpTargets;

    [Tooltip("Максимальная амплитуда пульсации (0.12 = ±6%)")]
    public float amplitude = 0.12f;

    [Tooltip("Скорость пульсации")]
    public float speed = 2f;

    [Tooltip("Автозапуск при включении объекта")] 
    public bool playOnEnable = true;

    private Coroutine pulseCoroutine;
    private List<Transform> pulsingTransforms = new List<Transform>();
    private List<Vector3> baseScales = new List<Vector3>();

    void Awake()
    {
        Debug.Log("Скрипт запустился: " + gameObject.name);
    }
    

    void Start()
    {
        Debug.Log("Скрипт запустился: " + gameObject.name);
    }
    void OnEnable()
    {
        if (playOnEnable) StartPulse();
        Debug.Log(gameObject.name);
    }
    [ContextMenu("LogOwnerName")]
void LogOwnerName() { Debug.Log(gameObject.name); }

    void OnDisable()
    {
        StopPulse();
    }

    public void StartPulse()
    {
        if (targetButton == null) targetButton = GetComponent<Button>();
        Debug.Log(gameObject.name);
        if (pulseCoroutine != null) return;

        // Собираем список трансформов для пульсации
        pulsingTransforms.Clear();
        baseScales.Clear();

        if (targetButton != null)
        {
            pulsingTransforms.Add(targetButton.transform);
            baseScales.Add(targetButton.transform.localScale);
        }

        if (additionalTargets != null)
        {
            foreach (var tr in additionalTargets)
            {
                if (tr == null) continue;
                // Избегаем дублирования трансформа
                if (pulsingTransforms.Contains(tr)) continue;
                pulsingTransforms.Add(tr);
                baseScales.Add(tr.localScale);
            }
        }

        // Добавляем Text-надписи (их трансформы)
        if (textTargets != null)
        {
            foreach (var txt in textTargets)
            {
                if (txt == null) continue;
                var tr = txt.transform;
                if (pulsingTransforms.Contains(tr)) continue;
                pulsingTransforms.Add(tr);
                baseScales.Add(tr.localScale);
            }
        }
        // Добавляем TMP-надписи (их трансформы)
        if (tmpTargets != null)
        {
            foreach (var tmp in tmpTargets)
            {
                if (tmp == null) continue;
                var tr = tmp.transform;
                if (pulsingTransforms.Contains(tr)) continue;
                pulsingTransforms.Add(tr);
                baseScales.Add(tr.localScale);
            }
        }
        if (pulsingTransforms.Count == 0) return;

        pulseCoroutine = StartCoroutine(Pulse());
    }

    public void StopPulse()
    {
        if (pulseCoroutine != null)
        {
            StopCoroutine(pulseCoroutine);
            pulseCoroutine = null;
        }

        // Восстанавливаем базовые масштабы для всех целей
        for (int i = 0; i < pulsingTransforms.Count; i++)
        {
            var tr = pulsingTransforms[i];
            if (tr == null) continue;
            tr.localScale = baseScales.Count > i ? baseScales[i] : Vector3.one;
        }

        pulsingTransforms.Clear();
        baseScales.Clear();
    }

    private IEnumerator Pulse()
    {
        float time = 0f;

        // Используем unscaledDeltaTime, чтобы пульс работал при Time.timeScale = 0
        while (true)
        {
            time += Time.unscaledDeltaTime * speed;
            float s = 1f + Mathf.Sin(time) * amplitude * 0.5f;

            for (int i = 0; i < pulsingTransforms.Count; i++)
            {
                var tr = pulsingTransforms[i];
                if (tr == null) continue;
                var baseScale = baseScales.Count > i ? baseScales[i] : Vector3.one;
                tr.localScale = baseScale * s;
            }

            yield return null;
        }
    }
}
