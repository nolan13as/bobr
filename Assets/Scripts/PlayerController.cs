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

    [Header("Форма «Бобр-Субмарина» (биом Река)")]
    public float submarineDuration = 15f;  // длинная форма — нужна на весь водный участок
    public float waterGravityScale = 0.3f; // пониженная гравитация в воде под Субмариной
    public float swimSpeed = 4.5f;         // вертикальная скорость плавания
    public float drownTime = 1.2f;         // сколько держится без Субмарины, прежде чем утонуть

    [Header("Форма «Бобр-Прыгун» (биом Болото)")]
    public float jumperDuration = 20f;     // длинная форма — на весь болотный участок

    [Header("Форма «Бобр-Светляк» (биом Пещеры)")]
    public float fireflyDuration = 20f;    // длительность формы Светляк, с
    public float orbSpeed = 11f;           // скорость светошара
    public float orbLife = 2.2f;           // время жизни светошара, с
    public float orbDistance = 16f;        // максимальная дистанция светошара
    public float orbCooldown = 0.45f;      // кулдаун между бросками светошара

    [Header("Форма «Бобр-Танк» (биом Крепость)")]
    // Танк живёт на весь уровень-арену (длинная форма), чтобы бой с боссом был
    // посильным и броня не слетала посреди драки.
    public float tankDuration = 60f;       // длительность формы Танк, с (фактически на уровень)
    public float cannonSpeed = 16f;        // скорость ядра (быстрее светошара)
    public float cannonLife = 2.5f;        // время жизни ядра, с
    public float cannonDistance = 24f;     // максимальная дистанция ядра
    public float cannonCooldown = 0.7f;    // кулдаун между выстрелами ядром

    // Базовая гравитация вне воды (эталон для восстановления).
    const float NormalGravity = 3f;

    Rigidbody2D rb;
    BoxCollider2D col;
    Vector3 startPos;
    int facing = 1;
    bool grounded;

    // --- Вода (биом «Река») ---
    // Счётчик перекрывающихся водных зон: >0 — бобёр в воде.
    // Считаем через OnTriggerEnter2D/OnTriggerExit2D по компоненту Water.
    int inWaterCount;
    bool InWater { get { return inWaterCount > 0; } }
    float drownTimer; // накопленное время под водой без Субмарины

    // --- Двойной прыжок (форма «Прыгун») ---
    int jumpsLeft; // осталось прыжков до касания земли

    // --- Каркас форм ---
    // «Форма уровня» — обязательная форма-перемещение (Субмарина/Прыгун/Светляк/
    // Танк), выданная на старте уровня. Не истекает по таймеру и возвращается при
    // НЕсмертельном респауне, чтобы потеря жизни не снимала нужную для прохождения
    // форму. Normal означает «обычный уровень без форсированной формы».
    public BeaverForm LevelForm { get; private set; } = BeaverForm.Normal;

    // Текущая форма и остаток её таймера доступны снаружи (HUD читает это).
    public BeaverForm CurrentForm { get; private set; } = BeaverForm.Normal;
    // Остаток таймера текущей формы в секундах (0 для Normal — бессрочно).
    public float FormTimeLeft { get; private set; }
    // true, пока идёт рывок-таран (неуязвимость + убийство врагов касанием).
    public bool IsDashing { get { return dashTimer > 0f; } }

    float dashTimer;      // остаток времени активного рывка
    float dashCdTimer;    // остаток перезарядки рывка

    // --- Метание (Светляк) / выстрел (Танк) ---
    float throwCdTimer;   // общий кулдаун дальней атаки (светошар/ядро)

    // Косметический жёлтый ореол-ребёнок вокруг игрока (только в форме Светляк).
    GameObject halo;

    SpriteAnimator anim;
    // Кэш наборов кадров бобра (строятся один раз в GameArt/PixelArt).
    Sprite[] idleFrames, walkFrames, jumpFrames, attackFrames;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;
        rb.gravityScale = NormalGravity;
        startPos = transform.position;
        jumpsLeft = MaxJumps();

        anim = GetComponent<SpriteAnimator>();
        idleFrames = GameArt.BeaverIdle();
        walkFrames = GameArt.BeaverWalk();
        jumpFrames = GameArt.BeaverJump();
        attackFrames = GameArt.BeaverAttack();
    }

    void Update()
    {
        // Пересчёт объединённого ввода (клавиатура + экранные кнопки) РОВНО раз
        // за кадр. Делаем это первым и ДО любого возврата, чтобы edge-детекция
        // (JumpPressed/AttackPressed) не пропускала кадры и prev-состояния всегда
        // обновлялись. Экранные кнопки свои флаги взводят в OnGUI (несколько
        // проходов), а Tick переносит их в стабильное состояние кадра.
        VirtualInput.Tick(Time.frameCount);

        // Вне состояния Playing геймплей стоит (заставка/история/пауза/финал).
        if (GameManager.I != null && GameManager.I.State != GameState.Playing)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Таймеры форм и способностей (Playing → timeScale=1, deltaTime идёт).
        UpdateFormTimers();

        // Режим воды/гравитации пересчитываем каждый кадр (вход/выход из воды,
        // смена формы). Здесь же обрабатываем утопление без Субмарины.
        UpdateWater();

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

        // Движение по горизонтали (клавиатура ИЛИ экранные кнопки — через слой ввода)
        float h = VirtualInput.Horizontal;
        if (Mathf.Abs(h) > 0.01f) facing = h > 0 ? 1 : -1;
        rb.linearVelocity = new Vector2(h * moveSpeed, rb.linearVelocity.y);

        if (Mathf.Abs(h) > 0.01f)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            transform.localScale = s;
        }

        grounded = IsGrounded();
        // На земле запас прыжков восстанавливается (двойной прыжок у Прыгуна).
        if (grounded && rb.linearVelocity.y <= 0.01f)
            jumpsLeft = MaxJumps();

        // Фронт нажатия прыжка (клавиатура ИЛИ экранная кнопка) — один кадр.
        bool jumpPressed = VirtualInput.JumpPressed;

        // ПЛАВАНИЕ в воде под Субмариной: вместо прыжка — вертикальное управление.
        // Вверх всплываем, вниз погружаемся; иначе медленно зависаем (гравитация
        // уже понижена в UpdateWater). Up/Down берём из слоя ввода: клавиши
        // (W/↑/Пробел — вверх; S/↓ — вниз) ИЛИ экранные кнопки ▲/▼.
        if (InWater && CurrentForm == BeaverForm.Submarine)
        {
            float v = 0f;
            // Прыжок-held тоже трактуем как «всплыть» (Space/кнопка Прыжок).
            if (VirtualInput.Up || VirtualInput.JumpHeld)
                v = swimSpeed;
            else if (VirtualInput.Down)
                v = -swimSpeed;

            if (Mathf.Abs(v) > 0.01f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, v);
        }
        // Прыжок (вне плавания). С земли — обычный прыжок; в воздухе — доп. прыжок,
        // если он доступен (форма «Прыгун» даёт второй). Счётчик jumpsLeft.
        else if (jumpPressed && jumpsLeft > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpsLeft--;
            Sfx.Jump();
        }

        // Кнопка удара (X / Ctrl). Поведение зависит от формы:
        //   Таран   — РЫВОК-ТАРАН (обычный удар заменён на рывок);
        //   Светляк — МЕТАНИЕ светошара вперёд по facing (с кулдауном);
        //   Танк    — ДАЛЬНИЙ ВЫСТРЕЛ ядром вперёд по facing (с кулдауном);
        //   прочее  — обычный удар дубиной.
        if (VirtualInput.AttackPressed)
        {
            switch (CurrentForm)
            {
                case BeaverForm.Taran:
                    TryStartDash();
                    break;
                case BeaverForm.Firefly:
                    TryThrowOrb();
                    break;
                case BeaverForm.Tank:
                    TryFireCannon();
                    break;
                default:
                    Attack();
                    break;
            }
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
        if (throwCdTimer > 0f) throwCdTimer -= Time.deltaTime;
        if (dashTimer > 0f)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f) EndDash();
        }

        // Normal — бессрочная форма, таймер не идёт.
        if (CurrentForm == BeaverForm.Normal) return;

        // FormTimeLeft == 0 трактуется как «бессрочная на уровень» (формы-
        // перемещения): таймер не идёт и форма не истекает. Только у временных
        // форм (Таран) FormTimeLeft > 0 — вот их и отсчитываем.
        if (FormTimeLeft <= 0f) return;

        FormTimeLeft -= Time.deltaTime;
        if (FormTimeLeft <= 0f)
        {
            FormTimeLeft = 0f;
            SetForm(BeaverForm.Normal);
        }
    }

    // Сколько всего прыжков доступно от земли до земли.
    // Прыгун — двойной прыжок (2), остальные формы — одинарный (1).
    int MaxJumps()
    {
        return CurrentForm == BeaverForm.Jumper ? 2 : 1;
    }

    // --- Вода и утопление (биом «Река») ---

    // Пересчёт поведения в воде КАЖДЫЙ кадр: гравитация и таймер утопления.
    // Вызывается после таймеров форм и до управления движением.
    void UpdateWater()
    {
        if (InWater)
        {
            if (CurrentForm == BeaverForm.Submarine)
            {
                // Субмарина: плавание — пониженная гравитация, таймер утопления сброшен.
                rb.gravityScale = waterGravityScale;
                drownTimer = 0f;
            }
            else
            {
                // Без Субмарины вода опасна: обычная гравитация (тонет вниз) +
                // таймер утопления. По истечении — смерть (есть шанс выпрыгнуть).
                rb.gravityScale = NormalGravity;
                drownTimer += Time.deltaTime;
                if (drownTimer >= drownTime)
                {
                    drownTimer = 0f;
                    Die();
                    return;
                }
            }
        }
        else
        {
            // Вне воды — всегда нормальная гравитация и обнулённый таймер.
            rb.gravityScale = NormalGravity;
            drownTimer = 0f;
        }
    }

    // --- Каркас форм: выдача/смена формы и визуал ---

    // Задать «форму уровня» (обязательную форму-перемещение уровня) и сразу
    // выдать её бобру. Вызывается из GameBootstrap при построении игрока, если
    // у уровня startForm != Normal. Хранится отдельно, чтобы вернуть при респауне.
    public void SetLevelForm(BeaverForm form)
    {
        LevelForm = form;
        SetForm(form);
    }

    // Публичный вход: выдать бобру форму (вызывается из пикапа Powerup).
    // Формы-перемещения (Субмарина/Прыгун/Светляк/Танк) — БЕССРОЧНЫ на уровень
    // (FormTimeLeft=0, как у Normal). Только Таран временный (боевой бонус).
    public void SetForm(BeaverForm form)
    {
        // При любой смене формы прерываем текущий рывок, чтобы не залипла скорость.
        if (IsDashing) EndDash();
        dashCdTimer = 0f;
        throwCdTimer = 0f;

        BeaverForm prev = CurrentForm;
        CurrentForm = form;

        // Длительность формы: Таран — временный (боевой бонус), остальные
        // (Normal + формы-перемещения) — бессрочны (FormTimeLeft=0).
        switch (form)
        {
            case BeaverForm.Taran:
                FormTimeLeft = taranDuration;
                break;
            case BeaverForm.Submarine:
            case BeaverForm.Jumper:
            case BeaverForm.Firefly:
            case BeaverForm.Tank:
            case BeaverForm.Normal:
            default:
                FormTimeLeft = 0f; // бессрочно на уровень
                break;
        }

        // Смена формы сбрасывает запас прыжков под новую форму (у Прыгуна — 2).
        jumpsLeft = MaxJumps();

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
            case BeaverForm.Submarine:
                // голубоватый оттенок «подводного» бобра-субмарины
                sr.color = new Color(0.55f, 0.8f, 1f, 1f);
                break;
            case BeaverForm.Jumper:
                // зеленоватый оттенок «пружинистого» бобра-прыгуна
                sr.color = new Color(0.6f, 1f, 0.55f, 1f);
                break;
            case BeaverForm.Firefly:
                // тёплый жёлтый оттенок «светящегося» бобра-светляка
                sr.color = new Color(1f, 0.95f, 0.5f, 1f);
                break;
            case BeaverForm.Tank:
                // серо-стальной оттенок бронированного бобра-танка
                sr.color = new Color(0.65f, 0.68f, 0.72f, 1f);
                break;
            default:
                sr.color = Color.white; // обычный вид
                break;
        }

        // Косметический ореол включаем только в форме Светляк.
        SetHalo(form == BeaverForm.Firefly);
    }

    // --- Косметический ореол Светляка (жёлтый полупрозрачный спрайт-ребёнок) ---
    // Никакого настоящего освещения: просто полупрозрачный жёлтый круг-квадрат
    // позади игрока, чтобы передать «свет во тьме» пещер. Включается в форме
    // Светляк, выключается при возврате в Normal/другую форму и при смерти.
    void SetHalo(bool on)
    {
        if (on)
        {
            if (halo == null)
            {
                halo = new GameObject("FireflyHalo");
                halo.transform.SetParent(transform, false);
                halo.transform.localPosition = Vector3.zero;
                // Крупнее игрока, чтобы ореол окружал его.
                halo.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
                var hsr = halo.AddComponent<SpriteRenderer>();
                hsr.sprite = SpriteUtil.MakeSprite(new Color(1f, 0.92f, 0.45f, 0.22f));
                hsr.sortingOrder = -1; // позади игрока (у игрока sortingOrder 0)
            }
        }
        else
        {
            if (halo != null)
            {
                Destroy(halo);
                halo = null;
            }
        }
    }

    // --- Рывок-таран ---

    void TryStartDash()
    {
        if (dashTimer > 0f || dashCdTimer > 0f) return;
        dashTimer = dashTime;
        // Лёгкая вспышка на старте рывка-тарана.
        Fx.Burst(transform.position, new Color(1f, 0.6f, 0.25f), 6, 2.5f, 0.3f);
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

    // --- Метание светошара (Светляк) ---

    void TryThrowOrb()
    {
        if (throwCdTimer > 0f) return;
        throwCdTimer = orbCooldown;

        // Короткий визуал замаха + звук (переиспользуем анимацию удара).
        if (anim != null)
        {
            anim.Play("attack", attackFrames, 10f, false);
            attackLock = 0.2f;
        }

        // Светошар вылетает перед бобром по facing, чуть выше центра.
        Vector3 spawn = transform.position + new Vector3(facing * 0.6f, 0.1f, 0f);
        Projectile.Spawn(spawn, new Vector2(facing, 0f), ProjectileTeam.Player,
            orbSpeed, orbLife, orbDistance, 1,
            new Color(1f, 0.95f, 0.45f), 0.45f); // жёлтый светящийся шар
        Sfx.Powerup();
    }

    // --- Дальний выстрел ядром (Танк) ---

    void TryFireCannon()
    {
        if (throwCdTimer > 0f) return;
        throwCdTimer = cannonCooldown;

        if (anim != null)
        {
            anim.Play("attack", attackFrames, 10f, false);
            attackLock = 0.2f;
        }

        // Ядро — быстрее и мощнее светошара, стальной шар по facing.
        Vector3 spawn = transform.position + new Vector3(facing * 0.6f, 0.1f, 0f);
        Projectile.Spawn(spawn, new Vector2(facing, 0f), ProjectileTeam.Player,
            cannonSpeed, cannonLife, cannonDistance, 1,
            new Color(0.5f, 0.52f, 0.58f), 0.5f); // серо-стальное ядро
        Sfx.Hit();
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
        // Вспышка удара — общий белый спрайт + цвет через color (без новой текстуры).
        sr.sprite = SpriteUtil.White();
        sr.color = new Color(0.5f, 0.35f, 0.15f);
        sr.sortingOrder = 5;
        Destroy(club, 0.12f);

        Sfx.Hit();

        foreach (var h in Physics2D.OverlapCircleAll(center, attackRadius))
        {
            var e = h.GetComponent<Enemy>();
            if (e != null)
            {
                Fx.Burst(e.transform.position, new Color(0.9f, 0.2f, 0.2f), 10);
                Destroy(e.gameObject);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;

        // Вход в водную зону — увеличиваем счётчик перекрытий (вода опасна/плавание
        // решается в UpdateWater по форме). Зоны могут перекрываться, поэтому счётчик.
        if (other.GetComponent<Water>() != null)
            inWaterCount++;

        var eDash = other.GetComponent<Enemy>();
        var bossDash = other.GetComponent<Boss>();

        // Во время рывка-тарана бобёр НЕУЯЗВИМ и УБИВАЕТ врагов касанием
        // в любую сторону (усиленный стомп). Боссу рывок наносит урон.
        // Шипы при этом не трогаем — рывок сквозь шипы безопасен
        // (неуязвимость), но шипы не ломаются.
        if (IsDashing)
        {
            if (bossDash != null)
                bossDash.Damage(1);
            else if (eDash != null)
            {
                Fx.Burst(eDash.transform.position, new Color(0.9f, 0.2f, 0.2f), 10);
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

        // Босс «Барон Выдра»: как враг, но с HP (стомп наносит урон, не убивает).
        var boss = bossDash;
        if (boss != null)
        {
            // Стомп по боссу засчитываем надёжнее: бобёр падает (vy<0.1) и его
            // НИЗ находится выше центра босса. Крупный босс (2x2) — такой допуск
            // уверенно ловит прыжок на голову и не превращает его в смерть.
            bool stompBoss = rb.linearVelocity.y < 0.1f &&
                             col.bounds.min.y > other.bounds.center.y;
            if (stompBoss)
            {
                // Прыжок на голову босса — урон и отскок.
                boss.Damage(1);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.7f);
            }
            else if (CurrentForm == BeaverForm.Tank)
            {
                // Броня Танка: боковой контакт с боссом НЕ убивает игрока,
                // лишь слегка отталкивает (боссу урон не наносим — для этого ядро/стомп).
                rb.linearVelocity = new Vector2(-facing * moveSpeed, rb.linearVelocity.y);
            }
            else
            {
                Die();
            }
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
                Fx.Burst(e.transform.position, new Color(0.9f, 0.2f, 0.2f), 10);
                Destroy(e.gameObject);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.7f);
                Sfx.Stomp();
            }
            else if (CurrentForm == BeaverForm.Tank)
            {
                // Броня Танка: боковой контакт с врагом не убивает игрока —
                // враг уничтожается (отлетает), бобёр невредим.
                Fx.Burst(e.transform.position, new Color(0.9f, 0.2f, 0.2f), 10);
                Destroy(e.gameObject);
                Sfx.Stomp();
            }
            else
            {
                Die();
            }
        }
    }

    // Публичный вход для вражеского снаряда (Projectile команды Enemy):
    // попадание в игрока = смерть, если это не неуязвимый рывок и не броня Танка.
    public void HitByProjectile()
    {
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;
        // Рывок-таран даёт неуязвимость; броня Танка держит удар снаряда.
        if (IsDashing || CurrentForm == BeaverForm.Tank) return;
        Die();
    }

    // Выход из водной зоны — уменьшаем счётчик (не ниже нуля на всякий случай).
    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<Water>() != null)
        {
            inWaterCount--;
            if (inWaterCount < 0) inWaterCount = 0;
        }
    }

    void Die()
    {
        // Коричневая вспышка на месте гибели бобра.
        Fx.Burst(transform.position, new Color(0.45f, 0.3f, 0.15f), 14);

        // Смерть сбрасывает форму и всё состояние (рывок, вода, гравитация,
        // прыжки) в базовое, чтобы после респауна ничего не залипало.
        dashTimer = 0f;
        dashCdTimer = 0f;
        throwCdTimer = 0f;
        CurrentForm = BeaverForm.Normal;
        FormTimeLeft = 0f;
        ApplyFormVisual(BeaverForm.Normal); // в т.ч. гасит ореол Светляка (SetHalo(false))

        // Сброс водного состояния и гравитации (респаун может быть вне воды).
        inWaterCount = 0;
        drownTimer = 0f;
        rb.gravityScale = NormalGravity;
        jumpsLeft = MaxJumps();

        // Death() вернёт true, если жизни кончились → GameOver, труп не респауним.
        if (GameManager.I != null && GameManager.I.Death()) return;
        transform.position = startPos;
        rb.linearVelocity = Vector2.zero;

        // Респаун на уровне с обязательной формой-перемещением: возвращаем её,
        // иначе без неё (напр. без Субмарины/Прыгуна) уровень не пройти.
        if (LevelForm != BeaverForm.Normal)
            SetForm(LevelForm);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 center = (Vector2)transform.position + Vector2.right * (facing * attackRange);
        Gizmos.DrawWireSphere(center, attackRadius);
    }
}
