using UnityEngine;
using UnityEngine.UI;

public class ParkingExerciseManager : MonoBehaviour
{
    [Header("Parking Objects")]
    public GameObject parkingArea;       // Зона парковки
    public GameObject carA;              // Машина спереди (препятствие)
    public GameObject carB;              // Машина сзади (препятствие)
    public GameObject leftBoundary;      // Левая граница
    public GameObject rightBoundary;     // Правая граница

    [Header("Exercise Settings")]
    public float maxTime = 120f;         // Время на выполнение
    public float perfectDistance = 0.3f; // Идеальное расстояние от границ
    public float maxPenaltyDistance = 0.5f; // Максимально допустимое расстояние

    [Header("UI Elements")]
    public Text statusText;
    public Text timerText;
    public Text distanceText;
    public Text instructionsText;
    public GameObject uiPanel;

    [Header("Current State")]
    public ParkingState currentState = ParkingState.NotStarted;
    public float currentTime = 0f;
    public float distanceToLeft = 0f;
    public float distanceToRight = 0f;
    public bool isInParkingZone = false;
    public bool isCorrectAngle = false;
    public bool isFailed = false;

    private Vector3 parkingStartPosition;
    private Quaternion parkingStartRotation;
    private GameObject playerCar;

    public enum ParkingState
    {
        NotStarted,
        Positioning,      
        Reversing,        
        Adjusting,        
        Completed,        
        Failed,          
        TimeOut          
    }

    void Start()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);

        // Находим игрока
        playerCar = GameObject.FindGameObjectWithTag("Player");

        // Сохраняем начальную позицию для парковки
        if (parkingArea != null)
        {
            parkingStartPosition = parkingArea.transform.position;
            parkingStartRotation = parkingArea.transform.rotation;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (currentState == ParkingState.NotStarted)
            {
                StartExercise();
            }
        }
    }

    void StartExercise()
    {
        currentState = ParkingState.Positioning;
        currentTime = 0f;
        isFailed = false;

        Debug.Log("Начало упражнения 'Парковка'");

        if (uiPanel != null)
            uiPanel.SetActive(true);

        ShowMessage("ПАРКОВКА: Займите позицию для заезда");
        ShowInstructions("1. Подъезжайте к начальной позиции\n2. Включите заднюю передачу\n3. Заезжайте в карман");
    }

    void Update()
    {
        if (currentState == ParkingState.NotStarted ||
            currentState == ParkingState.Completed ||
            currentState == ParkingState.Failed ||
            currentState == ParkingState.TimeOut)
            return;

        // Таймер
        currentTime += Time.deltaTime;

        if (currentTime >= maxTime)
        {
            TimeOut();
            return;
        }

        CheckParkingStatus();
        UpdateUI();
    }

    void CheckParkingStatus()
    {
        if (playerCar == null) return;

        Rigidbody rb = playerCar.GetComponent<Rigidbody>();
        if (rb == null) return; 

        Transform carTransform = playerCar.transform;
        Vector3 carPos = carTransform.position;
        Quaternion carRot = carTransform.rotation;

        isInParkingZone = IsCarInParkingZone(carPos);

        float angleToParking = 0f;
        if (parkingArea != null)
        {
            angleToParking = Quaternion.Angle(carRot, parkingStartRotation);
        }
        isCorrectAngle = angleToParking < 15f; 

        if (leftBoundary != null && rightBoundary != null)
        {
            distanceToLeft = Vector3.Distance(carPos, leftBoundary.transform.position);
            distanceToRight = Vector3.Distance(carPos, rightBoundary.transform.position);
        }
        else
        {
            distanceToLeft = 0f;
            distanceToRight = 0f;
        }

        switch (currentState)
        {
            case ParkingState.Positioning:
                if (rb.velocity.magnitude < 0.1f)
                {
                    SimpleCarController carController = playerCar.GetComponent<SimpleCarController>();
                    if (carController != null && carController.currentGear == -1)
                    {
                        currentState = ParkingState.Reversing;
                        ShowMessage("Начинайте движение задним ходом");
                        ShowInstructions("Медленно двигайтесь назад, контролируя руль");
                    }
                    else
                    {
                        ShowInstructions("Остановитесь и включите заднюю передачу (R)");
                    }
                }
                break;

            case ParkingState.Reversing:
                if (isInParkingZone && rb.velocity.magnitude < 0.05f)
                {
                    currentState = ParkingState.Adjusting;
                    ShowMessage("Машина в зоне, корректируйте положение");
                    ShowInstructions("При необходимости подкорректируйте позицию");
                }
                break;

            case ParkingState.Adjusting:
                // Проверяем окончательные условия только когда остановились
                if (rb.velocity.magnitude < 0.05f)
                {
                    CheckFinalPosition();
                }
                break;
        }

        CheckForCollisions();
    }

    void CheckFinalPosition()
    {
        bool isCentered = Mathf.Abs(distanceToLeft - distanceToRight) < 0.2f;
        bool isProperDistance = distanceToLeft > 0.1f && distanceToRight > 0.1f;
        bool isNotTouching = distanceToLeft > 0.05f && distanceToRight > 0.05f;

        if (isInParkingZone && isCorrectAngle && isCentered && isProperDistance && isNotTouching)
        {
            CompleteExercise();
        }
        else
        {
            if (!isInParkingZone)
            {
                FailExercise("Машина не полностью в зоне парковки");
            }
            else if (!isCorrectAngle)
            {
                FailExercise($"Неправильный угол: {Quaternion.Angle(playerCar.transform.rotation, parkingStartRotation):F0}°");
            }
            else if (!isCentered)
            {
                FailExercise($"Не по центру: разница {(Mathf.Abs(distanceToLeft - distanceToRight) * 100):F0} см");
            }
            else if (!isNotTouching)
            {
                FailExercise("Машина задела границы");
            }
        }
    }

    bool IsCarInParkingZone(Vector3 carPosition)
    {
        if (parkingArea == null) return false;

        Collider parkingCollider = parkingArea.GetComponent<Collider>();
        if (parkingCollider == null) return false;

        return parkingCollider.bounds.Contains(carPosition);
    }

    void CheckForCollisions()
    {
        if (carA != null)
        {
            float distToCarA = Vector3.Distance(playerCar.transform.position, carA.transform.position);
            if (distToCarA < 1.0f)
            {
                FailExercise("Столкновение с машиной A!");
            }
        }

        if (carB != null)
        {
            float distToCarB = Vector3.Distance(playerCar.transform.position, carB.transform.position);
            if (distToCarB < 1.0f)
            {
                FailExercise("Столкновение с машиной B!");
            }
        }
    }

    void CompleteExercise()
    {
        currentState = ParkingState.Completed;

        // Расчет очков
        float timeScore = Mathf.Max(0, 100 - (currentTime / maxTime * 50));
        float distanceScore = 50 * (1 - Mathf.Abs(distanceToLeft - distanceToRight) / maxPenaltyDistance);
        float angleScore = isCorrectAngle ? 50 : 25;

        int totalScore = Mathf.RoundToInt(timeScore + distanceScore + angleScore);

        Debug.Log($"ПАРКОВКА УСПЕШНА! Время: {currentTime:F1}с, Очки: {totalScore}");
        ShowMessage($"ПАРКОВКА: УСПЕХ! Очки: {totalScore}");
        ShowInstructions("");

        if (uiPanel != null)
            Invoke("HideUI", 5f);
    }

    void FailExercise(string reason)
    {
        currentState = ParkingState.Failed;
        isFailed = true;

        Debug.Log($"ПАРКОВКА ПРОВАЛЕНА: {reason}");
        ShowMessage($"ПАРКОВКА: {reason}");
        ShowInstructions("");

        if (uiPanel != null)
            Invoke("HideUI", 3f);
    }

    void TimeOut()
    {
        currentState = ParkingState.TimeOut;

        Debug.Log("ПАРКОВКА: Время вышло!");
        ShowMessage("ПАРКОВКА: Время вышло!");
        ShowInstructions("");

        if (uiPanel != null)
            Invoke("HideUI", 3f);
    }

    void HideUI()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);
    }

    void UpdateUI()
    {
        if (statusText != null)
        {
            string stateText = "";
            switch (currentState)
            {
                case ParkingState.Positioning: stateText = "Позиционирование"; break;
                case ParkingState.Reversing: stateText = "Движение назад"; break;
                case ParkingState.Adjusting: stateText = "Корректировка"; break;
                case ParkingState.Completed: stateText = "УСПЕХ!"; break;
                case ParkingState.Failed: stateText = "ПРОВАЛ"; break;
                case ParkingState.TimeOut: stateText = "Время вышло"; break;
            }
            statusText.text = $"Статус: {stateText}";
        }

        if (timerText != null)
            timerText.text = $"Время: {currentTime:F1} / {maxTime:F0} сек";

        if (distanceText != null)
        {
            if (distanceToLeft > 0 && distanceToRight > 0)
            {
                float diff = Mathf.Abs(distanceToLeft - distanceToRight);
                distanceText.text = $"Смещение: {diff * 100:F1} см\nЛевый: {distanceToLeft * 100:F1} см\nПравый: {distanceToRight * 100:F1} см";

                if (diff < 0.1f) distanceText.color = Color.green;
                else if (diff < 0.2f) distanceText.color = Color.yellow;
                else distanceText.color = Color.red;
            }
            else
            {
                distanceText.text = "Расстояние: ---";
            }
        }
    }

    void ShowMessage(string message)
    {
        Debug.Log(message);

        if (statusText != null)
            statusText.text = message;
    }

    void ShowInstructions(string instructions)
    {
        if (instructionsText != null)
            instructionsText.text = instructions;
    }

    void OnGUI()
    {
        if (currentState == ParkingState.NotStarted ||
            currentState == ParkingState.Completed ||
            currentState == ParkingState.Failed ||
            currentState == ParkingState.TimeOut)
            return;

        GUI.Box(new Rect(Screen.width / 2 - 200, 50, 400, 150), "ПАРАЛЛЕЛЬНАЯ ПАРКОВКА");

        string stateText = "";
        switch (currentState)
        {
            case ParkingState.Positioning: stateText = "Позиционирование для заезда"; break;
            case ParkingState.Reversing: stateText = "Движение задним ходом"; break;
            case ParkingState.Adjusting: stateText = "Корректировка позиции"; break;
        }

        GUI.Label(new Rect(Screen.width / 2 - 190, 80, 380, 20), $"Состояние: {stateText}");
        GUI.Label(new Rect(Screen.width / 2 - 190, 105, 380, 20), $"Время: {currentTime:F1} / {maxTime:F0} сек");

        if (distanceToLeft > 0 && distanceToRight > 0)
        {
            float diff = Mathf.Abs(distanceToLeft - distanceToRight);
            GUI.Label(new Rect(Screen.width / 2 - 190, 130, 380, 40),
                     $"Расстояние до границ:\nЛевый: {distanceToLeft * 100:F1} см | Правый: {distanceToRight * 100:F1} см\nРазница: {diff * 100:F1} см");

            float centeringPercent = 1 - Mathf.Clamp01(diff / maxPenaltyDistance);
            GUI.Box(new Rect(Screen.width / 2 - 190, 175, 380, 20), "");
            Color originalColor = GUI.color;
            GUI.color = centeringPercent > 0.8f ? Color.green :
                       centeringPercent > 0.5f ? Color.yellow : Color.red;
            GUI.Box(new Rect(Screen.width / 2 - 190, 175, 380 * centeringPercent, 20), "");
            GUI.color = originalColor;
        }

        string extraInfo = $"В зоне: {(isInParkingZone ? "Да" : "Нет")} | Угол: {(isCorrectAngle ? "OK" : "Нет")}";
        GUI.Label(new Rect(Screen.width / 2 - 190, 195, 380, 20), extraInfo);
    }

    void OnDrawGizmosSelected()
    {
        if (parkingArea != null)
        {
            Gizmos.color = Color.green;
            Collider collider = parkingArea.GetComponent<Collider>();
            if (collider != null)
                Gizmos.DrawWireCube(collider.bounds.center, collider.bounds.size);
        }

        if (leftBoundary != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(leftBoundary.transform.position, 0.2f);
        }

        if (rightBoundary != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(rightBoundary.transform.position, 0.2f);
        }
    }
}