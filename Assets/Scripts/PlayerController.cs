using UnityEngine;

// Бобёр: ходьба, прыжок, удар дубиной, прыжок на голову врагу (стомп),
// смерть от падения в яму или от врага сбоку, респаун.
// ← → / A D — движение, Пробел / ↑ — прыжок, X / Ctrl — удар.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Движение")]
    public float moveSpeed = 6f;
    public float jumpForce = 12f;

    [Header("Удар дубиной")]
    public float attackRange = 0.9f;
    public float attackRadius = 0.6f;

    [Header("Прочее")]
    public float killY = -10f;   // ниже этого — падение в яму

    Rigidbody2D rb;
    BoxCollider2D col;
    Vector3 startPos;
    int facing = 1;
    bool grounded;

    SpriteAnimator anim;
    // Кэш наборов кадров бобра (строятся один раз в GameArt/PixelArt).
    Sprite[] idleFrames, walkFrames, jumpFrames, attackFrames;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 3f;
        startPos = transform.position;

        anim = GetComponent<SpriteAnimator>();
        idleFrames = GameArt.BeaverIdle();
        walkFrames = GameArt.BeaverWalk();
        jumpFrames = GameArt.BeaverJump();
        attackFrames = GameArt.BeaverAttack();
    }

    void Update()
    {
        // Вне состояния Playing геймплей стоит (заставка/история/пауза/финал).
        if (GameManager.I != null && GameManager.I.State != GameState.Playing)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Движение
        float h = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(h) > 0.01f) facing = h > 0 ? 1 : -1;
        rb.linearVelocity = new Vector2(h * moveSpeed, rb.linearVelocity.y);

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
            Sfx.Jump();
        }

        // Удар
        if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.LeftControl))
            Attack();

        UpdateAnimation(h);

        // Падение в яму
        if (transform.position.y < killY)
            Die();
    }

    // Пока идёт удар — не перебиваем его ходьбой/прыжком.
    float attackLock;

    void UpdateAnimation(float h)
    {
        if (anim == null) return;

        // Таймер блокировки анимации удара.
        if (attackLock > 0f)
        {
            attackLock -= Time.deltaTime;
            return;
        }

        if (!grounded)
        {
            anim.Play("jump", jumpFrames, 1f, true);
        }
        else if (Mathf.Abs(h) > 0.01f)
        {
            anim.Play("walk", walkFrames, 10f, true);
        }
        else
        {
            anim.Play("idle", idleFrames, 3f, true);
        }
    }

    bool IsGrounded()
    {
        Bounds b = col.bounds;
        Vector2 feet = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.1f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(feet, size, 0f);
        foreach (var hh in hits)
            if (hh.gameObject != gameObject && !hh.isTrigger)
                return true;
        return false;
    }

    void Attack()
    {
        // анимация замаха дубиной (не зацикленная), блокируем перебивание на время удара
        if (anim != null)
        {
            anim.Play("attack", attackFrames, 10f, false);
            attackLock = 0.25f;
        }

        Vector2 center = (Vector2)transform.position + Vector2.right * (facing * attackRange);

        // визуал дубины — короткая вспышка перед бобром
        var club = new GameObject("ClubHit");
        club.transform.position = center;
        club.transform.localScale = new Vector3(0.7f, 0.25f, 1f);
        var sr = club.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteUtil.MakeSprite(new Color(0.5f, 0.35f, 0.15f));
        sr.sortingOrder = 5;
        Destroy(club, 0.12f);

        Sfx.Hit();

        foreach (var h in Physics2D.OverlapCircleAll(center, attackRadius))
        {
            var e = h.GetComponent<Enemy>();
            if (e != null) Destroy(e.gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;

        // Шипы: смертельны при любом касании. Их НЕ убить ударом/стомпом.
        if (other.GetComponent<Hazard>() != null)
        {
            Die();
            return;
        }

        var e = other.GetComponent<Enemy>();
        if (e != null)
        {
            // Прыжок на голову — давим врага и отскакиваем
            bool fromAbove = rb.linearVelocity.y < 0.1f &&
                             transform.position.y > other.bounds.max.y - 0.25f;
            if (fromAbove)
            {
                Destroy(e.gameObject);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.7f);
                Sfx.Stomp();
            }
            else
            {
                Die();
            }
        }
    }

    void Die()
    {
        // Death() вернёт true, если жизни кончились → GameOver, труп не респауним.
        if (GameManager.I != null && GameManager.I.Death()) return;
        transform.position = startPos;
        rb.linearVelocity = Vector2.zero;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 center = (Vector2)transform.position + Vector2.right * (facing * attackRange);
        Gizmos.DrawWireSphere(center, attackRadius);
    }
}
