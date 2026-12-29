using UnityEngine;

// Камера едет за героем по горизонтали (и чуть по вертикали), плавно.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 8f;
    public Vector2 offset = new Vector2(2f, 1f);

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z);
        transform.position = Vector3.Lerp(transform.position, goal, smooth * Time.deltaTime);
    }

    // Мгновенно поставить камеру на цель (без плавного доезда). Z сохраняем.
    // Вызывается при смене уровня, чтобы камера не ехала через всю карту от
    // позиции прошлого уровня к новому игроку.
    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z);
    }
}
