using UnityEngine;

// Первый скрипт проекта «Бобр», версия 0.0.
// Пока просто заглушка: при старте сцены пишет в консоль, что проект жив.
// Отсюда будем наращивать механики по мере обсуждения.
public class Beaver : MonoBehaviour
{
    public string version = "0.0";

    void Start()
    {
        Debug.Log($"Бобр запущен. Версия {version}.");
    }
}
