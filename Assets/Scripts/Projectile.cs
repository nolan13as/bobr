using UnityEngine;

// Команда снаряда: чей он и кого бьёт.
// Player  — снаряд игрока (светошар Светляка, ядро Танка): бьёт врагов и босса.
// Enemy   — вражеский снаряд (бросок босса): бьёт игрока.
public enum ProjectileTeam
{
    Player,
    Enemy,
}

// Летящий снаряд (создаётся ТОЛЬКО кодом через Projectile.Spawn):
// простой триггер-коллайдер + SpriteRenderer, летит по direction со speed,
// живёт lifeTime секунд или до max пройденной дистанции, затем сам-Destroy.
// Урон зависит от команды:
//   Player → Enemy: Destroy врага + звук; Boss: boss.Damage(damage).
//   Enemy  → PlayerController: игрок умирает (Die через публичный Hit).
// Снаряд НЕ вредит своей команде (снаряд игрока не бьёт игрока).
public class Projectile : MonoBehaviour
{
    public ProjectileTeam team = ProjectileTeam.Player;
    public Vector2 direction = Vector2.right; // нормализованное направление полёта
    public float speed = 12f;                 // юнитов в секунду
    public float lifeTime = 2.5f;             // максимальное время жизни, с
    public float maxDistance = 20f;           // максимальная дистанция, юнитов
    public int damage = 1;                    // урон боссу (врага просто убивает)

    float aliveTimer;      // прожитое время
    float travelled;       // пройденная дистанция

    // Фабрика: создать снаряд кодом. Вызывается из PlayerController и Boss.
    // pos — стартовая позиция, dir — направление (будет нормализовано),
    // color/size — визуал квадратного спрайта.
    public static Projectile Spawn(Vector3 pos, Vector2 dir, ProjectileTeam team,
        float speed, float lifeTime, float maxDistance, int damage,
        Color color, float size)
    {
        var go = new GameObject(team == ProjectileTeam.Player ? "PlayerProjectile" : "EnemyProjectile");
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size, size, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        // Общий белый спрайт + цвет через color (без новой текстуры на снаряд).
        sr.sprite = SpriteUtil.White();
        sr.color = color;
        sr.sortingOrder = 6; // поверх игрока/врагов, чтобы снаряд был виден

        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;

        // Кинематический Rigidbody2D нужен, чтобы триггер-события срабатывали
        // против ТРИГГЕРНЫХ врагов/босса (у которых своего RB нет): в 2D-физике
        // хотя бы у одного из участников контакта должен быть Rigidbody2D.
        // Kinematic + gravityScale=0 — снаряд не падает и не толкается физикой,
        // движение по-прежнему идёт вручную через transform в Update.
        var prb = go.AddComponent<Rigidbody2D>();
        prb.bodyType = RigidbodyType2D.Kinematic;
        prb.gravityScale = 0f;

        var p = go.AddComponent<Projectile>();
        p.team = team;
        // Нормализуем направление (защита от нулевого вектора).
        float len = Mathf.Max(0.0001f, Mathf.Sqrt(dir.x * dir.x + dir.y * dir.y));
        p.direction = new Vector2(dir.x / len, dir.y / len);
        p.speed = speed;
        p.lifeTime = lifeTime;
        p.maxDistance = maxDistance;
        p.damage = damage;
        return p;
    }

    void Update()
    {
        // Вне Playing снаряды замирают (как остальной геймплей).
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;

        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);

        travelled += step;
        aliveTimer += Time.deltaTime;

        // Истекло время или дистанция — само-уничтожение.
        if (aliveTimer >= lifeTime || travelled >= maxDistance)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;

        if (team == ProjectileTeam.Player)
        {
            // Снаряд игрока: сперва босс (Damage), затем обычный враг (Destroy).
            var boss = other.GetComponent<Boss>();
            if (boss != null)
            {
                boss.Damage(damage);
                Destroy(gameObject);
                return;
            }

            var e = other.GetComponent<Enemy>();
            if (e != null)
            {
                Fx.Burst(e.transform.position, new Color(0.9f, 0.2f, 0.2f), 10);
                Destroy(e.gameObject);
                Sfx.Stomp();
                Destroy(gameObject);
                return;
            }
            // По своей команде (игрок) снаряд не реагирует — пролетает сквозь.
        }
        else
        {
            // Вражеский снаряд: бьёт только игрока.
            var player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.HitByProjectile();
                Destroy(gameObject);
                return;
            }
        }
    }
}
