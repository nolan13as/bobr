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

    [Header("Форма «Бобр-Таран»")]
    public float taranDuration = 10f;    // сколько секунд живёт форма Таран
    public float dashSpeed = 18f;        // горизонтальная скорость рывка
    public float dashTime = 0.25f;       // длительность рывка
    public float dashCooldown = 0.35f;   // пауза между рывками

    Rigidbody2D rb;
    BoxCollider2D col;
    Vector3 startPos;
    int facing = 1;
    bool grounded;

    // --- Каркас форм ---
    // Текущая форма и остаток её таймера доступны снаружи (HUD читает это).
    public BeaverForm CurrentForm { get; private set; } = BeaverForm.Normal;
    // Остаток таймера текущей формы в секундах (0 для Normal — бессрочно).
    public float FormTimeLeft { get; private set; }
    // true, пока идёт рывок-таран (неуязвимость + убийство врагов касанием).
    public bool IsDashing { get { return dashTimer > 0f; } }

    float dashTimer;      // остаток времени активного рывка
    float dashCdTimer;    // остаток перезарядки рывка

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

        // Таймеры форм и способностей (Playing → timeScale=1, deltaTime идёт).
        UpdateFormTimers();

        // Пока идёт рывок-таран — движением/прыжком не управляем:
        // скорость жёстко задаётся по facing, бобёр летит вперёд.
        if (IsDashing)
        {
            rb.linearVelocity = new Vector2(facing * dashSpeed, 0f);
            grounded = IsGrounded();
            UpdateAnimation(0f);
            if (transform.position.y < killY) Die();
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

        // Кнопка удара (X / Ctrl). В форме Таран она запускает РЫВОК-ТАРАН
        // (обычный удар на время формы заменён), в остальных формах — обычный удар.
        if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.LeftControl))
        {
            if (CurrentForm == BeaverForm.Taran)
                TryStartDash();
            else
                Attack();
        }

        UpdateAnimation(h);

        // Падение в яму
        if (transform.position.y < killY)
            Die();
    }

    // Отсчёт таймера текущей формы и таймеров рывка. Один центральный метод —
    // сюда же вешать поведение будущих форм (switch по CurrentForm при надобности).
    void UpdateFormTimers()
    {
        if (dashCdTimer > 0f) dashCdTimer -= Time.deltaTime;
        if (dashTimer > 0f)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f) EndDash();
        }

        // Normal — бессрочная форма, таймер не идёт.
        if (CurrentForm == BeaverForm.Normal) return;

        FormTimeLeft -= Time.deltaTime;
        if (FormTimeLeft <= 0f)
        {
            FormTimeLeft = 0f;
            SetForm(BeaverForm.Normal);
        }
    }

    // --- Каркас форм: выдача/смена формы и визуал ---

    // Публичный вход: выдать бобру форму (вызывается из пикапа Powerup).
    // Normal сбрасывает таймер; временные формы заводят таймер действия.
    public void SetForm(BeaverForm form)
    {
        // При любой смене формы прерываем текущий рывок, чтобы не залипла скорость.
        if (IsDashing) EndDash();
        dashCdTimer = 0f;

        BeaverForm prev = CurrentForm;
        CurrentForm = form;

        // Длительность формы (Normal — бессрочно; Таран — taranDuration).
        switch (form)
        {
            case BeaverForm.Taran:
                FormTimeLeft = taranDuration;
                break;
            case BeaverForm.Normal:
            default:
                FormTimeLeft = 0f;
                break;
        }

        ApplyFormVisual(form);

        // Возврат в Normal по истечении таймера — Бобр кричит «Курва!».
        if (form == BeaverForm.Normal && prev != BeaverForm.Normal)
            Sfx.Curva();
    }

    // Визуальное отличие формы: надёжный путь — цветовой tint SpriteRenderer.
    // Анимации/кадры не трогаем (tint применяется поверх любого кадра).
    void ApplyFormVisual(BeaverForm form)
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        switch (form)
        {
            case BeaverForm.Taran:
                // красновато-золотой оттенок «раскалённого» бобра-тарана
                sr.color = new Color(1f, 0.55f, 0.25f, 1f);
                break;
            default:
                sr.color = Color.white; // обычный вид
                break;
        }
    }

    // --- Рывок-таран ---

    void TryStartDash()
    {
        if (dashTimer > 0f || dashCdTimer > 0f) return;
        dashTimer = dashTime;
        // Короткий визуал удара + звук (переиспользуем анимацию удара и Hit).
        if (anim != null)
        {
            anim.Play("attack", attackFrames, 10f, false);
            attackLock = dashTime;
        }
        Sfx.Hit();
    }

    void EndDash()
    {
        dashTimer = 0f;
        dashCdTimer = dashCooldown;
        // Гасим разгон, чтобы бобёр не улетал по инерции после рывка.
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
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

        var eDash = other.GetComponent<Enemy>();

        // Во время рывка-тарана бобёр НЕУЯЗВИМ и УБИВАЕТ врагов касанием
        // в любую сторону (усиленный стомп). Шипы при этом не трогаем —
        // рывок сквозь шипы безопасен (неуязвимость), но шипы не ломаются.
        if (IsDashing)
        {
            if (eDash != null)
            {
                Destroy(eDash.gameObject);
                Sfx.Stomp();
            }
            return;
        }

        // Шипы: смертельны при любом касании. Их НЕ убить ударом/стомпом.
        if (other.GetComponent<Hazard>() != null)
        {
            Die();
            return;
        }

        var e = eDash;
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
        // Смерть сбрасывает форму и состояние рывка в базовое.
        dashTimer = 0f;
        dashCdTimer = 0f;
        CurrentForm = BeaverForm.Normal;
        FormTimeLeft = 0f;
        ApplyFormVisual(BeaverForm.Normal);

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
