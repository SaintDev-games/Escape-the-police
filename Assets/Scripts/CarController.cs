using UnityEngine;

public class CarController : MonoBehaviour
{
    // Массивы для WheelCollider и Transform колес
    public WheelCollider[] wheelColliders;
    public Transform[] wheelMeshes;

    [Header("Настройки машины")]
    [Tooltip("Максимальный угол поворота передних колес в градусах.")]
    public float maxSteerAngle = 35f;
    [Tooltip("Сила крутящего момента. Отвечает за ускорение и мощность.")]
    public float baseMotorForce = 9000f;
    [Tooltip("Сила обычного торможения (Пробел).")]
    public float brakeForce = 4500f;
    [Tooltip("Максимальная скорость автомобиля в км/ч.")]
    public float baseMaxSpeed = 200f;

    [Header("Настройки дрифта и сцепления")]
    [Tooltip("Общий множитель для бокового сцепления. Чем выше (1.8-2.5), тем стабильнее машина.")]
    [Range(0.5f, 3.0f)]
    public float gripFactor = 2.0f;
    [Tooltip("Порог бокового проскальзывания для активации эффектов дрифта.")]
    [Range(0.01f, 1f)]
    public float driftControlFactor = 0.4f;
    
    // ⭐️ Tooltip обновлен для звуковых, визуальных эффектов и СЛЕДОВ
    [Tooltip("⭐️ ПОРОГ ЭФФЕКТОВ: Порог бокового проскальзывания для активации ДЫМА, ЗВУКА и СЛЕДОВ от шин. Понизьте это значение (0.1-0.3) для ранних эффектов.")]
    [Range(0.01f, 1f)]
    public float visualDriftThreshold = 0.1f;
    
    [Tooltip("Скорость, с которой руль поворачивается в ответ на ввод игрока.")]
    public float steerResponseSpeed = 80f;
    [Tooltip("Скорость (км/ч), до которой сохраняется полный угол поворота руля.")]
    public float fullSteerSpeedThreshold = 80f;
    [Tooltip("Насколько сильно уменьшается угол поворота руля на высоких скоростях.")]
    [Range(0.01f, 0.5f)]
    public float highSpeedSteerReductionFactor = 0.3f;

    [Header("Настройки подвески WheelCollider")]
    public float suspensionSpring = 30000f;
    public float suspensionDamper = 4000f;
    public float suspensionDistance = 0.15f;

    [Header("Эффекты")]
    public ParticleSystem[] driftParticles;
    public AudioSource engineAudio;
    public AudioSource driftAudio;
    // ⭐️ НОВОЕ ПОЛЕ: Для следов от шин (TrailRenderer)
    public TrailRenderer[] tireTrails;
    
    public float minPitch = 0.8f;
    public float maxPitch = 2.0f;
    [Tooltip("Скорость (в секундах), с которой громкость дрифта будет плавно меняться.")]
    public float driftVolumeChangeSpeed = 5f;

    private Rigidbody rb;
    private float moveInput;
    private float steerInput;
    private bool isBraking;
    private float currentTotalSidewaysSlip = 0f;

    // Шаблон статического класса MobileInput удален (предполагаем, что он доступен)
    
    [Header("Мобильное управление - плавность")]
    [Tooltip("Скорость плавного переход мобильного ввода (чем выше, тем более мягкое управление)")]
    [Range(5f, 50f)]
    public float mobileInputSmoothSpeed = 15f;
    
    private float smoothedMobileHorizontal = 0f;
    private float smoothedMobileVertical = 0f;
    
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0f, 0.05f, 0f);

        foreach (var wheelCollider in wheelColliders)
        {
            JointSpring spring = wheelCollider.suspensionSpring;
            spring.spring = suspensionSpring;
            spring.damper = suspensionDamper;
            wheelCollider.suspensionSpring = spring;
            wheelCollider.suspensionDistance = suspensionDistance;
            wheelCollider.forceAppPointDistance = 0f;
        }

        if (driftAudio != null)
        {
            driftAudio.loop = true;
            driftAudio.volume = 0f;
            driftAudio.Stop();
        }
        
        // ⭐️ НОВОЕ: Отключаем TrailRenderer при старте
        if (tireTrails != null)
        {
            foreach (var trail in tireTrails)
            {
                if (trail != null)
                    trail.enabled = false;
            }
        }
    }

    [Header("Управление")]
    [Tooltip("Отключить мобильный input (только клавиатура/геймпад)")]
    public bool disableMobileInput = false;

    private void Update()
    {
        // Чтение ввода с клавиатуры (ВСЕГДА имеет приоритет)
        float verticalKeyboard = Input.GetAxis("Vertical");
        float horizontalKeyboard = Input.GetAxis("Horizontal");
        bool keyboardBraking = Input.GetKey(KeyCode.Space);

        // Если клавиатура активна, используем её. Иначе используем мобильный input (если он не отключен)
        if (Mathf.Abs(verticalKeyboard) > 0.01f || Mathf.Abs(horizontalKeyboard) > 0.01f || keyboardBraking)
        {
            // Клавиатура активна - используем только клавиатуру
            moveInput = verticalKeyboard;
            steerInput = horizontalKeyboard;
            isBraking = keyboardBraking;
            // Сбрасываем сглаженные мобильные значения при переключении на клавиатуру
            smoothedMobileHorizontal = 0f;
            smoothedMobileVertical = 0f;
        }
        else if (!disableMobileInput)
        {
            // Клавиатура неактивна, мобильный input включен - используем мобильный с плавностью
            smoothedMobileVertical = Mathf.Lerp(smoothedMobileVertical, MobileInput.vertical, Time.deltaTime * mobileInputSmoothSpeed);
            smoothedMobileHorizontal = Mathf.Lerp(smoothedMobileHorizontal, MobileInput.horizontal, Time.deltaTime * mobileInputSmoothSpeed);
            
            moveInput = smoothedMobileVertical;
            steerInput = smoothedMobileHorizontal;
            isBraking = MobileInput.brake;
        }
        else
        {
            // Всё неактивно
            moveInput = 0f;
            steerInput = 0f;
            isBraking = false;
            smoothedMobileHorizontal = 0f;
            smoothedMobileVertical = 0f;
        }

        UpdateWheelMeshes();
        UpdateEngineSound();
        UpdateDriftEffects();
    }

    private void FixedUpdate()
    {
        ApplyGlobalForces();
        LimitSpeed(moveInput);
        HandleMotor(moveInput);
        HandleSteering(steerInput);
        HandleBraking(isBraking);
        UpdateWheelFriction();
    }

    private void ApplyGlobalForces()
    {
        // Оставлен пустым
    }

    private void HandleMotor(float moveInput)
    {
        float currentMotorForce = baseMotorForce;
        float currentMaxSpeed = baseMaxSpeed;

        float currentSpeedKmH = rb.linearVelocity.magnitude * 3.6f;

        if (moveInput > 0 && currentSpeedKmH < currentMaxSpeed)
        {
            for (int i = 2; i < 4; i++) // RWD
            {
                wheelColliders[i].motorTorque = currentMotorForce * moveInput;
            }
        }
        else if (moveInput < 0 && currentSpeedKmH < currentMaxSpeed * 0.3f)
        {
            if (Vector3.Dot(rb.linearVelocity, transform.forward) > 0.1f && !isBraking)
            {
                for (int i = 2; i < 4; i++)
                {
                    wheelColliders[i].motorTorque = 0f;
                    wheelColliders[i].brakeTorque = brakeForce * 0.5f;
                }
            }
            else
            {
                for (int i = 2; i < 4; i++)
                {
                    wheelColliders[i].motorTorque = currentMotorForce * moveInput;
                    wheelColliders[i].brakeTorque = 0f;
                }
            }
        }
        else
        {
            for (int i = 2; i < 4; i++)
            {
                wheelColliders[i].motorTorque = 0f;
            }
        }
    }

    private void HandleSteering(float steerInput)
    {
        float currentSpeedKmH = rb.linearVelocity.magnitude * 3.6f;
        float steerAngleAtSpeed = maxSteerAngle;

        float noSteerSpeed = baseMaxSpeed;

        if (currentSpeedKmH > fullSteerSpeedThreshold)
        {
            steerAngleAtSpeed = Mathf.Lerp(maxSteerAngle, maxSteerAngle * highSpeedSteerReductionFactor,
                                             (currentSpeedKmH - fullSteerSpeedThreshold) / (noSteerSpeed - fullSteerSpeedThreshold));
            steerAngleAtSpeed = Mathf.Max(steerAngleAtSpeed, maxSteerAngle * 0.05f);
        }

        float targetSteer = steerInput * steerAngleAtSpeed;

        for (int i = 0; i < 2; i++) // передние колеса
        {
            wheelColliders[i].steerAngle = Mathf.Lerp(
                wheelColliders[i].steerAngle,
                targetSteer,
                Time.fixedDeltaTime * steerResponseSpeed
            );
        }
    }

    private void HandleBraking(bool isBraking)
    {
        float currentBrakeForce = brakeForce;

        bool applyImmediateBrake = (moveInput < 0 && Vector3.Dot(rb.linearVelocity, transform.forward) > 0.1f) ||
                                   (moveInput > 0 && Vector3.Dot(rb.linearVelocity, transform.forward) < -0.1f);

        for (int i = 0; i < 4; i++)
        {
            if (isBraking) // Пробел
            {
                wheelColliders[i].brakeTorque = currentBrakeForce;
            }
            else if (applyImmediateBrake) // S (Назад)
            {
                wheelColliders[i].brakeTorque = brakeForce * 0.5f;
            }
            else if (moveInput == 0 && rb.linearVelocity.magnitude < 0.5f) // На месте
            {
                wheelColliders[i].brakeTorque = brakeForce * 0.1f;
            }
            else
            {
                wheelColliders[i].brakeTorque = 0;
            }
        }
    }

    private void LimitSpeed(float moveInput)
    {
        float currentMaxSpeed = baseMaxSpeed;

        float speed = rb.linearVelocity.magnitude * 3.6f;

        if (moveInput >= 0 && speed > currentMaxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * (currentMaxSpeed / 3.6f);
        }
        else if (moveInput < 0 && speed > currentMaxSpeed * 0.3f)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * (currentMaxSpeed * 0.3f / 3.6f);
        }
    }

    private void UpdateWheelFriction()
    {
        bool enableDriftMode = IsDrifting();

        for (int i = 0; i < wheelColliders.Length; i++)
        {
            var wheel = wheelColliders[i];

            // Продольное трение (для качения)
            WheelFrictionCurve forwardFriction = wheel.forwardFriction;
            forwardFriction.extremumSlip = 0.3f;
            forwardFriction.extremumValue = 3.5f;
            forwardFriction.asymptoteSlip = 0.6f;
            forwardFriction.asymptoteValue = 3.0f;
            forwardFriction.stiffness = 1.0f;
            wheel.forwardFriction = forwardFriction;

            // Боковое трение (для стабильности)
            WheelFrictionCurve sidewaysFriction = wheel.sidewaysFriction;

            if (enableDriftMode) // Логика, если машина СКОЛЬЗИТ
            {
                if (i >= 2) // Задние колеса
                {
                    sidewaysFriction.extremumSlip = 0.8f;
                    sidewaysFriction.extremumValue = 0.5f * gripFactor;
                    sidewaysFriction.asymptoteSlip = 1.5f;
                    sidewaysFriction.asymptoteValue = 0.3f * gripFactor;
                    sidewaysFriction.stiffness = 0.9f;
                }
                else // Передние колеса
                {
                    sidewaysFriction.extremumSlip = 0.1f;
                    sidewaysFriction.extremumValue = 2.8f * gripFactor;
                    sidewaysFriction.asymptoteSlip = 0.25f;
                    sidewaysFriction.asymptoteValue = 2.3f * gripFactor;
                    sidewaysFriction.stiffness = 1.1f;
                }
            }
            else // Нормальное вождение (Стабильный баланс)
            {
                if (i < 2) // Передние колеса
                {
                    sidewaysFriction.extremumSlip = 0.1f;
                    sidewaysFriction.extremumValue = 2.5f * gripFactor;
                    sidewaysFriction.asymptoteSlip = 0.25f;
                    sidewaysFriction.asymptoteValue = 2.0f * gripFactor;
                    sidewaysFriction.stiffness = 1.0f;
                }
                else // Задние колеса (более цепкие для стабильности)
                {
                    sidewaysFriction.extremumSlip = 0.1f;
                    sidewaysFriction.extremumValue = 2.8f * gripFactor;
                    sidewaysFriction.asymptoteSlip = 0.25f;
                    sidewaysFriction.asymptoteValue = 2.3f * gripFactor;
                    sidewaysFriction.stiffness = 1.1f;
                }
            }
            wheel.sidewaysFriction = sidewaysFriction;
        }
    }

    private void UpdateWheelMeshes()
    {
        for (int i = 0; i < wheelColliders.Length; i++)
        {
            Vector3 pos;
            Quaternion rot;
            wheelColliders[i].GetWorldPose(out pos, out rot);
            wheelMeshes[i].position = pos;
            wheelMeshes[i].rotation = rot;
        }
    }

    private void UpdateEngineSound()
    {
        if (engineAudio == null) return;

        float currentMaxSpeedForPitch = baseMaxSpeed;

        float speed = rb.linearVelocity.magnitude;
        float pitch = Mathf.Lerp(minPitch, maxPitch, speed / (currentMaxSpeedForPitch / 3.6f));
        engineAudio.pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void UpdateDriftEffects()
    {
        float currentSpeedKmH = rb.linearVelocity.magnitude * 3.6f;
        bool isMovingFast = currentSpeedKmH > 20f;

        currentTotalSidewaysSlip = GetTotalSidewaysSlip();

        // Флаг для активации эффектов (визуал, звук, следы), использует более низкий порог
        bool enableDriftEffects = (currentTotalSidewaysSlip > visualDriftThreshold) && isMovingFast;

        // 1. Управление частицами (Дым)
        foreach (var particle in driftParticles)
        {
            if (particle == null) continue;

            if (enableDriftEffects && !particle.isPlaying)
                particle.Play();
            else if (!enableDriftEffects && particle.isPlaying)
                particle.Stop();
        }

        // 2. Управление звуком (Визг шин)
        if (driftAudio != null)
        {
            // Аудио всегда играет, а громкость контролирует его слышимость
            if (!driftAudio.isPlaying)
            {
                driftAudio.Play();
            }

            // Громкость начинает нарастать от низкого порога visualDriftThreshold
            float slipNormalized = Mathf.InverseLerp(visualDriftThreshold, 1.0f, currentTotalSidewaysSlip);
            float targetVolume = Mathf.Clamp01(slipNormalized);

            driftAudio.volume = Mathf.Lerp(driftAudio.volume, targetVolume, Time.deltaTime * driftVolumeChangeSpeed);

            // Останавливаем, если эффект не активен И громкость упала
            if (!enableDriftEffects && driftAudio.isPlaying && driftAudio.volume < 0.01f)
            {
                driftAudio.Stop();
            }
        }
        
        // ⭐️ 3. Управление следами от шин (Tire Trails)
        if (tireTrails != null && tireTrails.Length == wheelColliders.Length)
        {
            for (int i = 0; i < wheelColliders.Length; i++)
            {
                if (tireTrails[i] == null) continue;

                WheelHit hit;
                wheelColliders[i].GetGroundHit(out hit);

                // След включается, если машина достаточно быстрая И проскальзывание достаточно велико.
                // Для каждого колеса проверяется индивидуальное проскальзывание (sidewaysSlip)
                bool wheelIsSkidding = Mathf.Abs(hit.sidewaysSlip) > (visualDriftThreshold * 0.5f);
                
                // Для задних колес (i >= 2) можно немного снизить порог для более раннего появления следов
                if (i >= 2)
                {
                     wheelIsSkidding = Mathf.Abs(hit.sidewaysSlip) > (visualDriftThreshold * 0.3f);
                }
                
                bool shouldDrawSkid = isMovingFast && wheelIsSkidding;

                // Включаем или выключаем компонент TrailRenderer
                tireTrails[i].enabled = shouldDrawSkid;
            }
        }
    }

    private float GetTotalSidewaysSlip()
    {
        float totalSidewaysSlip = 0;
        foreach (var wheel in wheelColliders)
        {
            WheelHit hit;
            wheel.GetGroundHit(out hit);
            totalSidewaysSlip += Mathf.Abs(hit.sidewaysSlip);
        }
        return totalSidewaysSlip;
    }

    private bool IsDrifting()
    {
        float minSpeedCheck = 5f / 3.6f;
        // Этот метод используется для ЛОГИКИ ТРЕНИЯ/ФИЗИКИ, поэтому он по-прежнему использует driftControlFactor.
        return GetTotalSidewaysSlip() > driftControlFactor && rb.linearVelocity.magnitude > minSpeedCheck;
    }
}