using UnityEngine;

public class WheelVisualSync : MonoBehaviour
{
    public WheelCollider wheelCollider;

    void Update()
    {
        if (wheelCollider == null) return;

        // Получаем позицию и вращение от физического колеса
        Vector3 position;
        Quaternion rotation;
        wheelCollider.GetWorldPose(out position, out rotation);

        // Применяем к визуальной модели
        transform.position = position;

        // ДОБАВЛЯЕМ ПОВОРОТ для корректного отображения цилиндра
        transform.rotation = rotation * Quaternion.Euler(0, 0, 90f);
    }
}