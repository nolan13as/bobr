using UnityEngine;

// Монетка: при касании игроком +1 к счёту и исчезает.
public class Coin : MonoBehaviour
{
    void Start()
    {
        var anim = GetComponent<SpriteAnimator>();
        if (anim != null)
            anim.Play("coin_spin", GameArt.CoinSpin(), 8f, true);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;
        if (other.GetComponent<PlayerController>() != null)
        {
            if (GameManager.I != null) GameManager.I.AddCoin();
            Sfx.Coin();
            // Жёлтая вспышка-искры в позиции монеты.
            Fx.Burst(transform.position, new Color(1f, 0.9f, 0.25f), 8);
            Destroy(gameObject);
        }
    }
}
