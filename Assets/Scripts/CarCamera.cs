using UnityEngine;

public class CarCamera : MonoBehaviour
{
    public Transform car;
    public float height = 3f;
    public float distance = 8f;
    public float smoothSpeed = 0.1f;
    public float rotationSmoothSpeed = 0.05f;

    void LateUpdate()
    {
        if (car == null) return;

        // 1. Вычисляем позицию ПРЯМО сзади машины
        Vector3 desiredPosition = car.position - car.forward * distance;
        desiredPosition.y = car.position.y + height; // Поднимаем на высоту

        // 2. Плавное перемещение
        Vector3 smoothedPosition = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothSpeed * Time.deltaTime * 50f
        );

        transform.position = smoothedPosition;

        // 3. Плавный поворот камеры к машине
        Quaternion targetRotation = Quaternion.LookRotation(
            car.position - transform.position,
            Vector3.up
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSmoothSpeed * Time.deltaTime * 50f
        );
    }
}