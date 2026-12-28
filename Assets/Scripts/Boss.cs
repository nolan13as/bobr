using UnityEngine;

// Босс «Барон Выдра» (уровень 10, биом «Крепость»).
// Крупный объект (~2x2), патрулирует арену влево-вправо и периодически
// бросает вражеский снаряд (Projectile команды Enemy) в сторону игрока.
//
// HP и урон:
//   - hp по умолчанию 5; каждое попадание снимает 1 (Damage(1)).
//   - урон наносят: стомп на голову, рывок Таран, светошар Светляка,
//     ядро Танка — все через публичный Damage(). Сама обработка стомпа/
//     рывка/контакта — в PlayerController.OnTriggerEnter2D (босс там как Enemy-
//     подобная цель, но с HP вместо мгновенной смерти).
//   - при hp<=0 босс уничтожается и вызывает GameManager.Complete()
//     (на последнем уровне это даёт экран Victory).
//
// Контакт с боссом сбоку (не стомп, не рывок, не броня Танка) убивает игрока —
// это тоже решается в PlayerController.OnTriggerEnter2D.
//
// HP босса читает GameManager через FindAnyObjectByType<Boss>() для HUD.
public class Boss : MonoBehaviour
{
    [Header("Здоровье")]
    public int maxHp = 5;
    public int hp = 5;

    [Header("Движение по арене")]
    public float speed = 2.5f;   // скорость патруля влево-вправо
    public float patrolMin = 0f; // левая граница по X
    public float patrolMax = 0f; // правая граница по X

    [Header("Атака снарядом")]
    public float fireInterval = 2.2f; // пауза между бросками, с
    public float projectileSpeed = 7f;
    public float projectileLife = 3.5f;
    public float projectileDist = 18f;

    int dir = -1;         // направление движения (старт влево, к игроку)
    float fireTimer;      // накопитель до следующего броска
    float flashTimer;     // остаток мигания после попадания
    bool dead;            // защита от повторного Complete()

    SpriteRenderer sr;
    SpriteAnimator anim;
    Sprite[] frames;

    void Awake()
    {
        hp = maxHp;
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        anim = GetComponent<SpriteAnimator>();
        frames = GameArt.BossBaron();
        if (anim != null && frames != null && frames.Length > 0)
            anim.Play("boss_idle", frames, 2f, true);
        // Первый бросок — не сразу, дать игроку осмотреться.
        fireTimer = fireInterval * 0.5f;
    }

    void Update()
    {
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;
        if (dead) return;

        // Мигание после попадания (косметика): гасим тинт постепенно.
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (sr != null)
            {
                float k = Mathf.Clamp01(flashTimer / 0.2f);
                // от красного к обычному тёмному
                sr.color = new Color(1f, 1f - 0.5f * k, 1f - 0.5f * k, 1f);
            }
            if (flashTimer <= 0f && sr != null) sr.color = Color.white;
        }

        // Патруль влево-вправо между границами (если заданы).
        if (patrolMax > patrolMin)
        {
            Vector3 p = transform.position;
            p.x += dir * speed * Time.deltaTime;
            if (p.x >= patrolMax) { p.x = patrolMax; dir = -1; }
            else if (p.x <= patrolMin) { p.x = patrolMin; dir = 1; }
            transform.position = p;
        }

        // Периодический бросок снаряда в сторону игрока.
        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            fireTimer = fireInterval;
            FireAtPlayer();
        }
    }

    void FireAtPlayer()
    {
        // Направление — к игроку (по горизонтали с лёгким понижением),
        // если игрока нет — просто влево.
        Vector2 dirToPlayer = new Vector2(-1f, -0.15f);
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            Vector3 d = player.transform.position - transform.position;
            dirToPlayer = new Vector2(d.x, d.y);
        }

        // Стартовая точка — чуть ниже центра босса, чтобы снаряд шёл по арене.
        Vector3 spawn = transform.position + new Vector3(0f, -0.3f, 0f);
        Projectile.Spawn(spawn, dirToPlayer, ProjectileTeam.Enemy,
            projectileSpeed, projectileLife, projectileDist, 1,
            new Color(0.5f, 0.1f, 0.6f), 0.5f); // тёмно-фиолетовый вражеский сгусток

        Sfx.Hit();
    }

    // Публичный урон по боссу: вызывается из Projectile (светошар/ядро) и из
    // PlayerController (стомп/рывок). Один хит = 1 HP, мигание и отскок.
    public void Damage(int amount)
    {
        if (dead) return;
        hp -= Mathf.Max(1, amount);
        flashTimer = 0.2f;
        Sfx.Stomp();
        // Вспышка попадания по боссу (фиолетово-белые искры).
        Fx.Burst(transform.position, new Color(0.9f, 0.5f, 1f), 10);

        if (hp <= 0)
        {
            hp = 0;
            Die();
        }
    }

    void Die()
    {
        if (dead) return;
        dead = true;
        Sfx.Finish();
        // Крупный разлёт на смерть босса (эффектная развязка).
        Fx.Burst(transform.position, new Color(0.9f, 0.5f, 1f), 28, 5f, 0.6f);
        Fx.Burst(transform.position, new Color(1f, 0.85f, 0.3f), 20, 4f, 0.55f);
        // Победа над боссом завершает уровень (на ур.10 → экран Victory).
        if (GameManager.I != null) GameManager.I.Complete();
        Destroy(gameObject);
    }
}
