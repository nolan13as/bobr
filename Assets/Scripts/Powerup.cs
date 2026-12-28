using UnityEngine;

// Пикап-трансформация: собирается как монетка (триггер-коллайдер).
// При касании игроком выдаёт ему форму form через PlayerController.SetForm,
// играет звук и исчезает. Для новых форм достаточно выставить другое form —
// выдача устроена единообразно.
public class Powerup : MonoBehaviour
{
    // Какую форму выдаёт этот пикап (задаётся при создании в GameBootstrap).
    public BeaverForm form = BeaverForm.Taran;

    // Параметры лёгкой пульсации (чисто визуал, чтобы пикап был заметен).
    Vector3 baseScale;
    float t;

    void Start()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        // Вне Playing — не пульсируем (timeScale всё равно 0, но на всякий случай).
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;

        // Пульсация масштаба синусом (±8%).
        t += Time.deltaTime;
        float k = 1f + 0.08f * Mathf.Sin(t * 4f);
        transform.localScale = new Vector3(baseScale.x * k, baseScale.y * k, baseScale.z);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        if (player == null) return;

        player.SetForm(form);
        Sfx.Powerup();
        Destroy(gameObject);
    }
}
