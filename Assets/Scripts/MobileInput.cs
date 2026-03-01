using UnityEngine;

// Статический класс для хранения данных мобильного ввода.
// Этот класс не добавляется на GameObject в Инспекторе.
// Его методы вызываются напрямую из Event Trigger на UI-кнопках.
public static class MobileInput
{
    public static float vertical = 0f;   // Текущее значение вертикального ввода (вперед/назад)
    public static float horizontal = 0f; // Текущее значение горизонтального ввода (влево/вправо)
    public static bool brake = false;    // Флаг для состояния тормоза
    public static bool handBrake = false; // Флаг для состояния ручного тормоза

    // Методы для установки и сброса вертикального ввода
    public static void PressVertical(float value) => vertical = value;
    public static void ReleaseVertical() => vertical = 0f;

    // Методы для установки и сброса горизонтального ввода
    public static void PressHorizontal(float value) => horizontal = value;
    public static void ReleaseHorizontal() => horizontal = 0f;

    // Методы для активации и деактивации обычного тормоза
    public static void PressBrake() => brake = true;
    public static void ReleaseBrake() => brake = false;

    // Методы для активации и деактивации ручного тормоза
    public static void PressHandBrake() => handBrake = true;
    public static void ReleaseHandBrake() => handBrake = false;
}
