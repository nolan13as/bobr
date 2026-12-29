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
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;
        var player = other.GetComponent<PlayerController>();
        if (player == null) return;

        player.SetForm(form);
        Sfx.Powerup();
        // Вспышка цветом формы в позиции пикапа.
        Fx.Burst(transform.position, FormColor(form), 12);
        Destroy(gameObject);
    }

    // Цвет вспышки по форме (совпадает с tint-ами из PlayerController.ApplyFormVisual).
    static Color FormColor(BeaverForm f)
    {
        switch (f)
        {
            case BeaverForm.Taran: return new Color(1f, 0.55f, 0.25f);
            case BeaverForm.Submarine: return new Color(0.55f, 0.8f, 1f);
            case BeaverForm.Jumper: return new Color(0.6f, 1f, 0.55f);
            case BeaverForm.Firefly: return new Color(1f, 0.95f, 0.5f);
            case BeaverForm.Tank: return new Color(0.65f, 0.68f, 0.72f);
            default: return Color.white;
        }
    }
}
