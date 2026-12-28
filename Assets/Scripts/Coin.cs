using UnityEngine;

// Монетка: при касании игроком +1 к счёту и исчезает.
public class Coin : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
        {
            if (GameManager.I != null) GameManager.I.AddCoin();
            Sfx.Coin();
            Destroy(gameObject);
        }
    }
}
