using UnityEngine;

public class ManualTransmissionController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;

    [Header("Engine Settings")]
    public float maxMotorTorque = 600f; // Максимальный крутящий момент
    public float maxSteeringAngle = 35f;
    public float brakeTorque = 2000f;
    public float handbrakeTorque = 4000f;

    [Header("Transmission Settings")]
    public float[] gearRatios = { 3.5f, 2.5f, 1.8f, 1.3f, 1.0f, 0.8f }; // 1-6 передачи
    public float reverseGearRatio = 3.2f;
    public float finalDriveRatio = 3.5f;
    public float idleRPM = 800f;
    public float redlineRPM = 6000f;
    public float clutchEngageTime = 0.3f; // Время включения сцепления

    [Header("Current State (Read Only)")]
    public int currentGear = 0; // 0-нейтраль, -1-задняя, 1-6 передачи
    public float engineRPM = 800f;
    public float wheelRPM = 0f;
    public float vehicleSpeed = 0f; // км/ч
    public float clutchPosition = 1f; // 0-выжато, 1-отпущено
    public bool isEngineRunning = true;

    // Приватные переменные
    private float currentMotorTorque;
    private float currentSteeringAngle;
    private float currentBrakeTorque;
    private bool handbrakeActive = false;
    private float clutchTarget = 1f;
    private float[] shiftRPMMin = { 1500, 2000, 2500, 2500, 2500 };
    private float[] shiftRPMMax = { 3000, 3500, 4000, 4500, 5000 };

    void Start()
    {
        engineRPM = idleRPM;
        StartEngine();

        GetComponent<Rigidbody>().centerOfMass = new Vector3(0, -0.5f, 0);
    }

    void Update()
    {
        HandleInput();

        CalculatePhysics();

        ApplyForcesToWheels();

        UpdateEngineRPM();
    }

    void FixedUpdate()
    {
        StabilizeCar();
    }

    void StabilizeCar()
    {
        Rigidbody rb = GetComponent<Rigidbody>();

        if (vehicleSpeed < 5f)
        {
            Vector3 antiRollForce = -rb.transform.up * rb.mass * 5f;
            rb.AddForce(antiRollForce, ForceMode.Acceleration);

            rb.angularVelocity *= 0.95f;
        }

        float stability = 0.5f;
        Vector3 predictedUp = Quaternion.AngleAxis(
            rb.angularVelocity.magnitude * Mathf.Rad2Deg * stability / vehicleSpeed,
            rb.angularVelocity
        ) * rb.transform.up;

        Vector3 torqueVector = Vector3.Cross(predictedUp, Vector3.up);
        rb.AddTorque(torqueVector * vehicleSpeed * stability);
    }

    void HandleInput()
    {
        // Газ/Тормоз
        float throttleInput = Mathf.Max(0, Input.GetAxis("Vertical"));
        float brakeInput = Mathf.Max(0, -Input.GetAxis("Vertical"));

        // Руление
        currentSteeringAngle = maxSteeringAngle * Input.GetAxis("Horizontal");

        // Сцепление
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            clutchTarget = 0f; 
        }
        else
        {
            clutchTarget = 1f; 
        }

        clutchPosition = Mathf.MoveTowards(clutchPosition, clutchTarget, Time.deltaTime / clutchEngageTime);

        // Переключение передач
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SetGear(1);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetGear(2);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SetGear(3);
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SetGear(4);
        if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) SetGear(5);
        if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) SetGear(6);

        // Нейтраль и задняя
        if (Input.GetKeyDown(KeyCode.N)) SetGear(0);
        if (Input.GetKeyDown(KeyCode.R)) SetGear(-1);

        // Ручной тормоз
        handbrakeActive = Input.GetKey(KeyCode.Space);

        // Запуск/остановка двигателя
        if (Input.GetKeyDown(KeyCode.I))
        {
            if (isEngineRunning) StopEngine();
            else StartEngine();
        }

        float torqueMultiplier = GetTorqueCurve(engineRPM);
        float effectiveThrottle = throttleInput * clutchPosition;

        if (currentGear == 0) 
        {
            currentMotorTorque = 0;
            if (throttleInput > 0.1f && isEngineRunning)
            {
                engineRPM = Mathf.Lerp(engineRPM, redlineRPM, Time.deltaTime * 2f);
            }
        }
        else if (currentGear == -1) // Задняя
        {
            currentMotorTorque = -maxMotorTorque * torqueMultiplier * effectiveThrottle * reverseGearRatio * finalDriveRatio;
        }
        else // Передачи 1-6
        {
            currentMotorTorque = maxMotorTorque * torqueMultiplier * effectiveThrottle *
                                gearRatios[currentGear - 1] * finalDriveRatio;
        }

        // Тормоза
        currentBrakeTorque = brakeInput * brakeTorque;

        if (engineRPM < 500 && isEngineRunning && currentGear != 0 && clutchPosition > 0.5f)
        {
            Debug.Log("Двигатель заглох!");
            StopEngine();
        }
    }

    void SetGear(int gear)
    {
        if (Mathf.Abs(vehicleSpeed) < 10f || clutchPosition < 0.3f)
        {
            if (gear == -1 && vehicleSpeed > 2f)
            {
                Debug.LogWarning("Нельзя включить заднюю на скорости!");
                return;
            }

            currentGear = gear;
            Debug.Log($"Передача: {(gear == -1 ? "R" : (gear == 0 ? "N" : gear.ToString()))}");
        }
        else
        {
            Debug.LogWarning("Сначала выжмите сцепление!");
        }
    }

    float GetTorqueCurve(float rpm)
    {
        float normalizedRPM = Mathf.Clamp01((rpm - idleRPM) / (redlineRPM - idleRPM));

        if (normalizedRPM < 0.4f) 
            return Mathf.Lerp(0.7f, 1.0f, normalizedRPM / 0.4f);
        else if (normalizedRPM < 0.8f) 
            return Mathf.Lerp(1.0f, 0.9f, (normalizedRPM - 0.4f) / 0.4f);
        else 
            return Mathf.Lerp(0.9f, 0.6f, (normalizedRPM - 0.8f) / 0.2f);
    }

    void CalculatePhysics()
    {
        vehicleSpeed = GetComponent<Rigidbody>().velocity.magnitude * 3.6f; // км/ч

        wheelRPM = (rearLeftWheel.rpm + rearRightWheel.rpm) / 2f;
    }

    void UpdateEngineRPM()
    {
        if (!isEngineRunning)
        {
            engineRPM = 0;
            return;
        }

        if (currentGear == 0) // Нейтраль
        {
            engineRPM = Mathf.Lerp(engineRPM, idleRPM, Time.deltaTime);
            return;
        }

        // Расчет RPM от скорости колес и передачи
        float effectiveGearRatio = (currentGear == -1) ? reverseGearRatio :
                                  gearRatios[Mathf.Max(0, currentGear - 1)];

        float theoreticalRPM = Mathf.Abs(wheelRPM) * effectiveGearRatio * finalDriveRatio;

        if (clutchPosition > 0.1f) 
        {
            float blendFactor = clutchPosition * 0.8f + 0.2f;
            engineRPM = Mathf.Lerp(engineRPM, Mathf.Max(idleRPM, theoreticalRPM),
                                  Time.deltaTime * 5f * blendFactor);
        }

        // Ограничиваем RPM
        engineRPM = Mathf.Clamp(engineRPM, idleRPM * 0.8f, redlineRPM * 1.1f);
    }

    void ApplyForcesToWheels()
    {
        // Рулевое управление
        frontLeftWheel.steerAngle = currentSteeringAngle;
        frontRightWheel.steerAngle = currentSteeringAngle;

        // Крутящий момент
        rearLeftWheel.motorTorque = currentMotorTorque;
        rearRightWheel.motorTorque = currentMotorTorque;

        // Тормоза
        float totalBrakeTorque = currentBrakeTorque;
        if (handbrakeActive)
        {
            totalBrakeTorque += handbrakeTorque;
            // Ручник блокирует только задние колеса
            rearLeftWheel.brakeTorque = handbrakeTorque;
            rearRightWheel.brakeTorque = handbrakeTorque;
        }

        frontLeftWheel.brakeTorque = totalBrakeTorque;
        frontRightWheel.brakeTorque = totalBrakeTorque;
        rearLeftWheel.brakeTorque = Mathf.Max(totalBrakeTorque, rearLeftWheel.brakeTorque);
        rearRightWheel.brakeTorque = Mathf.Max(totalBrakeTorque, rearRightWheel.brakeTorque);
    }

    void StartEngine()
    {
        isEngineRunning = true;
        engineRPM = idleRPM;
        Debug.Log("Двигатель запущен");
    }

    void StopEngine()
    {
        isEngineRunning = false;
        currentGear = 0;
        Debug.Log("Двигатель остановлен");
    }

    void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 300, 160), "ПРИБОРНАЯ ПАНЕЛЬ");

        GUI.Label(new Rect(20, 40, 280, 25), $"СКОРОСТЬ: {vehicleSpeed:0} км/ч");

        float rpmPercent = engineRPM / redlineRPM;
        GUI.Label(new Rect(20, 70, 280, 25), $"ОБОРОТЫ: {engineRPM:0} RPM");
        GUI.Box(new Rect(20, 95, 280, 20), "");
        GUI.Box(new Rect(20, 95, 280 * rpmPercent, 20), "");

        // Передача
        string gearText = currentGear == -1 ? "R" :
                         currentGear == 0 ? "N" :
                         currentGear.ToString();
        GUI.Label(new Rect(20, 125, 280, 25), $"ПЕРЕДАЧА: {gearText}");

        // Сцепление
        GUI.Label(new Rect(20, 150, 280, 25), $"СЦЕПЛЕНИЕ: {(clutchPosition * 100):0}%");

        // Подсказки
        GUI.Box(new Rect(Screen.width - 310, 10, 300, 180), "УПРАВЛЕНИЕ");
        GUI.Label(new Rect(Screen.width - 300, 40, 290, 20), "W/S - Газ/Тормоз");
        GUI.Label(new Rect(Screen.width - 300, 60, 290, 20), "A/D - Руление");
        GUI.Label(new Rect(Screen.width - 300, 80, 290, 20), "Shift - Сцепление");
        GUI.Label(new Rect(Screen.width - 300, 100, 290, 20), "1-6 - Передачи");
        GUI.Label(new Rect(Screen.width - 300, 120, 290, 20), "N - Нейтраль");
        GUI.Label(new Rect(Screen.width - 300, 140, 290, 20), "R - Задняя (на малой скорости)");
        GUI.Label(new Rect(Screen.width - 300, 160, 290, 20), "I - Запуск/Остановка двигателя");
    }
}