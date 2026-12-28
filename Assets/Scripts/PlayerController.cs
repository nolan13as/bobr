using UnityEngine;

// Бобёр: ходьба влево/вправо, прыжок, удар.
// Ввод v0.1 — старый Input Manager (клавиатура), для проверки на ПК.
// ← → / A D — движение, Пробел / ↑ — прыжок, X / Ctrl — удар.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Движение")]
    public float moveSpeed = 6f;
    public float jumpForce = 12f;

    [Header("Удар")]
    public float attackRange = 0.9f;
    public float attackRadius = 0.6f;

    Rigidbody2D rb;
    BoxCollider2D col;
    int facing = 1;        // 1 — вправо, -1 — влево
    bool grounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 3f;
    }

    void Update()
    {
        // Горизонтальное движение
        float h = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(h) > 0.01f) facing = h > 0 ? 1 : -1;
        rb.linearVelocity = new Vector2(h * moveSpeed, rb.linearVelocity.y);

        // Разворот спрайта по направлению
        if (Mathf.Abs(h) > 0.01f)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            transform.localScale = s;
        }

        grounded = IsGrounded();

        // Прыжок
        if (grounded && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        // Удар
        if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.LeftControl))
        {
            Attack();
        }
    }

    bool IsGrounded()
    {
        // Коробка чуть ниже коллайдера; земля — любой коллайдер, кроме своего.
        Bounds b = col.bounds;
        Vector2 feet = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.1f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(feet, size, 0f);
        foreach (var h in hits)
            if (h.gameObject != gameObject && !h.isTrigger)
                return true;
        return false;
    }

    void Attack()
    {
        Vector2 center = (Vector2)transform.position + Vector2.right * (facing * attackRange);
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, attackRadius);
        foreach (var h in hits)
        {
            Enemy e = h.GetComponent<Enemy>();
            if (e != null) Destroy(e.gameObject);
        }
    }

    // Отрисовка зоны удара в редакторе (для наглядности).
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 center = (Vector2)transform.position + Vector2.right * (facing * attackRange);
        Gizmos.DrawWireSphere(center, attackRadius);
    }
}
