using UnityEngine;
using UnityEngine.UI;

public class HillExerciseManager : MonoBehaviour
{
    [Header("Hill Objects")]
    public GameObject hillObject;
    public GameObject startLine;
    public GameObject finishLine;

    [Header("Exercise Settings")]
    public float maxRollbackAllowed = 0.3f;
    public float stopTimeRequired = 2f;
    public float successDelay = 0.5f; 

    [Header("UI Elements")]
    public Text statusText;
    public Text timerText;
    public Text rollbackText;
    public GameObject uiPanel;

    [Header("Current State")]
    public ExerciseState currentState = ExerciseState.NotStarted;
    public float currentRollback = 0f;
    public float stopTimer = 0f;
    public Vector3 stopPosition;
    public bool isFailed = false;
    private bool canMoveForward = false; 
    private bool hasShowedSuccessMessage = false;

    public enum ExerciseState
    {
        NotStarted,
        OnHill,
        Stopped,
        RollingBack,
        CanProceed, 
        Finished,
        Failed
    }

    void Start()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (currentState == ExerciseState.NotStarted)
            {
                StartExercise();
            }
            else if (currentState == ExerciseState.CanProceed && other.gameObject == finishLine)
            {
                FinishExercise();
            }
        }
    }

    void StartExercise()
    {
        currentState = ExerciseState.OnHill;
        canMoveForward = false;
        hasShowedSuccessMessage = false;
        Debug.Log("Начало упражнения 'Эстакада'");

        if (uiPanel != null)
            uiPanel.SetActive(true);

        ShowMessage("ЭСТАКАДА: Заезжайте на подъем и остановитесь");
    }

    void Update()
    {
        switch (currentState)
        {
            case ExerciseState.OnHill:
            case ExerciseState.Stopped:
            case ExerciseState.RollingBack:
            case ExerciseState.CanProceed:
                CheckCarPosition();
                UpdateUI();
                break;
        }
    }

    void CheckCarPosition()
    {
        GameObject car = GameObject.FindGameObjectWithTag("Player");
        if (car == null) return;

        Rigidbody carRb = car.GetComponent<Rigidbody>();
        if (carRb == null) return;

        Vector3 carPosition = car.transform.position;

        switch (currentState)
        {
            case ExerciseState.OnHill:
                // Ждем остановки
                if (carRb.velocity.magnitude < 0.05f && Mathf.Abs(carRb.angularVelocity.magnitude) < 0.1f)
                {
                    currentState = ExerciseState.Stopped;
                    stopPosition = carPosition;
                    stopTimer = 0f;
                    Debug.Log("Машина остановилась на подъеме");
                    ShowMessage("СТОП! Фиксируем положение... Удерживайте 2 сек");
                }
                break;

            case ExerciseState.Stopped:
                // Отсчет времени фиксации
                stopTimer += Time.deltaTime;

                // Проверка отката
                float rollbackDistance = stopPosition.z - carPosition.z;
                currentRollback = Mathf.Max(0, rollbackDistance);

                // Если откат слишком большой
                if (currentRollback > maxRollbackAllowed)
                {
                    FailExercise($"Откат превысил 30 см! ({currentRollback * 100:F1} см)");
                    return;
                }

                // Если поехали вперед до истечения времени
                if (carPosition.z > stopPosition.z + 0.03f && stopTimer < stopTimeRequired)
                {
                    FailExercise($"Тронулись раньше времени! Оставалось: {stopTimeRequired - stopTimer:F1} сек");
                    return;
                }

                // Если время вышло успешно
                if (stopTimer >= stopTimeRequired && !canMoveForward)
                {
                    canMoveForward = true;
                    currentState = ExerciseState.CanProceed;
                    ShowMessage("УСПЕХ! Можно ехать дальше");
                    Debug.Log($"Фиксация завершена. Откат: {currentRollback * 100:F1} см");
                }
                break;

            case ExerciseState.CanProceed:
                float currentDistance = stopPosition.z - carPosition.z;
                currentRollback = Mathf.Max(0, currentDistance);

                if (currentRollback > maxRollbackAllowed)
                {
                    FailExercise($"Откат после успеха! {currentRollback * 100:F1} см");
                }
                break;
        }
    }

    void UpdateUI()
    {
        if (statusText != null)
        {
            string stateText = "";
            switch (currentState)
            {
                case ExerciseState.OnHill: stateText = "Заезд на подъем"; break;
                case ExerciseState.Stopped:
                    if (stopTimer < stopTimeRequired)
                        stateText = $"Фиксация: {stopTimer:F1}/{stopTimeRequired:F1}с";
                    else
                        stateText = "ГОТОВО! Можно ехать";
                    break;
                case ExerciseState.RollingBack: stateText = "ОТКАТ!"; break;
                case ExerciseState.CanProceed: stateText = "Едьте вперед"; break;
                case ExerciseState.Finished: stateText = "УСПЕХ!"; break;
                case ExerciseState.Failed: stateText = "ПРОВАЛ"; break;
            }
            statusText.text = stateText;
        }

        if (timerText != null)
        {
            if (currentState == ExerciseState.Stopped)
                timerText.text = $"{stopTimer:F1} / {stopTimeRequired:F1} сек";
            else
                timerText.text = "";
        }

        if (rollbackText != null)
        {
            rollbackText.text = $"Откат: {currentRollback * 100:F1} см";
            float percent = currentRollback / maxRollbackAllowed;

            if (percent > 0.8f) rollbackText.color = Color.red;
            else if (percent > 0.5f) rollbackText.color = Color.yellow;
            else if (percent > 0) rollbackText.color = Color.green;
            else rollbackText.color = Color.white;
        }
    }

    void FinishExercise()
    {
        if (currentState == ExerciseState.CanProceed)
        {
            currentState = ExerciseState.Finished;
            Debug.Log("Упражнение 'Эстакада' успешно завершено!");
            ShowMessage("ЭСТАКАДА: УПРАЖНЕНИЕ СДАНО!");

            if (uiPanel != null)
                Invoke("HideUI", 3f);
        }
        else
        {
            FailExercise("Не выполнили условия упражнения!");
        }
    }

    void HideUI()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);
    }

    void FailExercise(string reason)
    {
        currentState = ExerciseState.Failed;
        isFailed = true;

        Debug.Log($"ЭСТАКАДА ПРОВАЛЕНА: {reason}");
        ShowMessage($"ЭСТАКАДА: {reason}");

        if (uiPanel != null)
            Invoke("HideUI", 3f);
    }

    void ShowMessage(string message)
    {
        Debug.Log(message);

        if (statusText != null)
            statusText.text = message;
    }

    void OnGUI()
    {
        if (currentState == ExerciseState.NotStarted ||
            currentState == ExerciseState.Finished ||
            currentState == ExerciseState.Failed)
            return;

        GUI.Box(new Rect(Screen.width / 2 - 150, 50, 300, 120), "ЭСТАКАДА");

        string stateText = "";
        switch (currentState)
        {
            case ExerciseState.OnHill: stateText = "Заезд на подъем"; break;
            case ExerciseState.Stopped: stateText = "Фиксация на подъеме"; break;
            case ExerciseState.RollingBack: stateText = "ОТКАТ!"; break;
            case ExerciseState.CanProceed: stateText = "Можно ехать"; break;
        }

        GUI.Label(new Rect(Screen.width / 2 - 140, 80, 280, 20), $"Состояние: {stateText}");

        if (currentState == ExerciseState.Stopped)
        {
            GUI.Label(new Rect(Screen.width / 2 - 140, 100, 280, 20),
                     $"Время: {stopTimer:F1} / {stopTimeRequired:F1} сек");
        }

        GUI.Label(new Rect(Screen.width / 2 - 140, 120, 280, 20),
                 $"Откат: {currentRollback * 100:F1} см / {maxRollbackAllowed * 100:F0} см");

        float rollbackPercent = currentRollback / maxRollbackAllowed;
        GUI.Box(new Rect(Screen.width / 2 - 140, 140, 280, 20), "");
        if (rollbackPercent > 0)
        {
            Color originalColor = GUI.color;
            GUI.color = (rollbackPercent > 0.8f) ? Color.red :
                       (rollbackPercent > 0.5f) ? Color.yellow : Color.green;
            GUI.Box(new Rect(Screen.width / 2 - 140, 140, 280 * rollbackPercent, 20), "");
            GUI.color = originalColor;
        }
    }
}