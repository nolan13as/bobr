using UnityEngine;

// Финиш уровня: игрок дошёл — уровень пройден.
public class Finish : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
        {
            if (GameManager.I != null && !GameManager.I.complete)
            {
                GameManager.I.Complete();
                Sfx.Finish();
            }
        }
    }
}
