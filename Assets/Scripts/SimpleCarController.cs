using UnityEngine;

public class SimpleCarController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;

    [Header("Car Settings")]
    public float maxMotorTorque = 800f;
    public float maxSteeringAngle = 35f;
    public float brakeTorque = 1000f;

    [Header("Transmission Settings")]
    public TransmissionType transmissionType = TransmissionType.Manual;
    public float[] gearRatios = { 3.5f, 2.5f, 1.8f, 1.3f, 1.0f, 0.8f };
    public float reverseGearRatio = 3.0f;
    public float finalDriveRatio = 3.5f;
    public float shiftUpRPM = 3000f;
    public float shiftDownRPM = 1500f;
    public float idleRPM = 800f;

    [Header("Current State")]
    public int currentGear = 0; // 0 - нейтраль, -1 - задняя, 1-6 передачи
    public float currentRPM = 800f;
    public float currentSpeed = 0f;

    private float currentMotorTorque;
    private float currentSteeringAngle;
    private float currentBrakeTorque;
    private bool clutchPressed = false;

    public enum TransmissionType
    {
        Manual,
        Automatic
    }

    void Start()
    {
        currentRPM = idleRPM;
        currentGear = 0; 
    }

    void Update()
    {
        float verticalInput = Input.GetAxis("Vertical");
        float horizontalInput = Input.GetAxis("Horizontal");

        currentSpeed = GetSpeed();

        HandleGearInput();

        clutchPressed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (transmissionType == TransmissionType.Automatic)
        {
            HandleAutomaticTransmission();
        }

        CalculateEngineForces(verticalInput);
        currentSteeringAngle = maxSteeringAngle * horizontalInput;
        currentBrakeTorque = Input.GetKey(KeyCode.Space) ? brakeTorque : 0f;

        ApplyForcesToWheels();
    }

    void HandleGearInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) { SetGear(1); }
        if (Input.GetKeyDown(KeyCode.Alpha2)) { SetGear(2); }
        if (Input.GetKeyDown(KeyCode.Alpha3)) { SetGear(3); }
        if (Input.GetKeyDown(KeyCode.Alpha4)) { SetGear(4); }
        if (Input.GetKeyDown(KeyCode.Alpha5)) { SetGear(5); }
        if (Input.GetKeyDown(KeyCode.Alpha6)) { SetGear(6); }

        if (Input.GetKeyDown(KeyCode.R))
        {
            if (Mathf.Abs(currentSpeed) < 5f)
            {
                SetGear(-1);
            }
        }

        if (Input.GetKeyDown(KeyCode.N)) { SetGear(0); }
    }

    void SetGear(int gear)
    {
        currentGear = gear;

        string gearName = gear == -1 ? "R (задняя)" :
                         gear == 0 ? "N (нейтраль)" :
                         gear.ToString();
        Debug.Log($"Включена передача: {gearName}");
    }

    void HandleAutomaticTransmission()
    {
        if (currentGear <= 0) return; 

        if (currentRPM > shiftUpRPM && currentGear < gearRatios.Length)
        {
            currentGear++;
            Debug.Log($"Автопереключение ↑ : {currentGear}");
        }
        else if (currentRPM < shiftDownRPM && currentGear > 1)
        {
            currentGear--;
            Debug.Log($"Автопереключение ↓ : {currentGear}");
        }
    }

    float GetSpeed()
    {
        return GetComponent<Rigidbody>().velocity.magnitude * 3.6f;
    }

    void CalculateEngineForces(float input)
    {
        if (currentGear == 0) // Нейтраль
        {
            currentMotorTorque = 0;
            if (input > 0)
            {
                currentRPM = Mathf.Lerp(currentRPM, 4000f, Time.deltaTime);
            }
            else
            {
                currentRPM = Mathf.Lerp(currentRPM, idleRPM, Time.deltaTime);
            }
            return;
        }

        float effectiveGearRatio = (currentGear == -1) ? reverseGearRatio : gearRatios[currentGear - 1];
        float theoreticalRPM = (currentSpeed * effectiveGearRatio * finalDriveRatio * 60f) / (2f * Mathf.PI * 0.3f);

        if (clutchPressed)
        {
            currentRPM = Mathf.Lerp(currentRPM, idleRPM + input * 3000f, Time.deltaTime * 3f);
            currentMotorTorque = 0; 
        }
        else
        {
            currentRPM = Mathf.Lerp(currentRPM, Mathf.Max(idleRPM, theoreticalRPM), Time.deltaTime * 5f);

            float torqueCurve = Mathf.Clamp01(1f - Mathf.Abs(currentRPM - 3000f) / 3000f);
            currentMotorTorque = maxMotorTorque * torqueCurve * input * effectiveGearRatio * finalDriveRatio;
        }


        currentRPM = Mathf.Clamp(currentRPM, idleRPM, 6000f);
    }

    void ApplyForcesToWheels()
    {
        // Руль
        frontLeftWheel.steerAngle = currentSteeringAngle;
        frontRightWheel.steerAngle = currentSteeringAngle;

        // Мотор
        rearLeftWheel.motorTorque = currentMotorTorque;
        rearRightWheel.motorTorque = currentMotorTorque;

        // Тормоза
        frontLeftWheel.brakeTorque = currentBrakeTorque;
        frontRightWheel.brakeTorque = currentBrakeTorque;
        rearLeftWheel.brakeTorque = currentBrakeTorque;
        rearRightWheel.brakeTorque = currentBrakeTorque;
    }

    void OnGUI()
    {
        //GUI.Box(new Rect(10, 10, 250, 120), "ПРИБОРНАЯ ПАНЕЛЬ");

        //GUI.Label(new Rect(20, 35, 230, 20), $"Скорость: {currentSpeed:F1} км/ч");
        //GUI.Label(new Rect(20, 55, 230, 20), $"Обороты: {currentRPM:F0} RPM");

        //string gearText = currentGear == -1 ? "R (Задняя)" :
        //currentGear == 0 ? "N (Нейтраль)" :
        //$"{currentGear} передача";
        // GUI.Label(new Rect(20, 75, 230, 20), $"Передача: {gearText}");

        //string clutchText = clutchPressed ? "Сцепление: ВЫЖАТО" : "Сцепление: ОТПУЩЕНО";
        //GUI.Label(new Rect(20, 95, 230, 20), clutchText);

        // Подсказки управления
        //GUI.Box(new Rect(Screen.width - 260, 10, 250, 160), "УПРАВЛЕНИЕ");
        //GUI.Label(new Rect(Screen.width - 250, 35, 240, 20), "W/S - Газ/Тормоз");
        //GUI.Label(new Rect(Screen.width - 250, 55, 240, 20), "A/D - Руление");
        //GUI.Label(new Rect(Screen.width - 250, 75, 240, 20), "Shift - Сцепление");
        //GUI.Label(new Rect(Screen.width - 250, 95, 240, 20), "1-6 - Передачи 1-6");
        //GUI.Label(new Rect(Screen.width - 250, 115, 240, 20), "R - Задняя (на малой скорости)");
        //GUI.Label(new Rect(Screen.width - 250, 135, 240, 20), "N - Нейтраль");
    }
}