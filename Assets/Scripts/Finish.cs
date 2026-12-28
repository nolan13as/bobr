using UnityEngine;

// Финиш уровня: игрок дошёл — уровень пройден.
public class Finish : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
        {
            // Засчитываем финиш только во время игры (один раз за уровень).
            if (GameManager.I != null && GameManager.I.State == GameState.Playing)
            {
                GameManager.I.Complete();
                Sfx.Finish();
            }
        }
    }
}
