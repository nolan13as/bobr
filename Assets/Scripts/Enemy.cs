using UnityEngine;

// Враг: ходит влево-вправо между X-границами и разворачивается на краях.
// Двигается кинематически через transform.position (НЕ через физику),
// остаётся триггером — чтобы не ломать стомп игрока.
public class Enemy : MonoBehaviour
{
    public float speed = 2f;     // скорость патруля
    public float patrolMin = 0f; // левая граница по X
    public float patrolMax = 0f; // правая граница по X

    int dir = 1; // направление движения: 1 — вправо, -1 — влево

    void Start()
    {
        var anim = GetComponent<SpriteAnimator>();
        if (anim != null)
            anim.Play("bug_walk", GameArt.EnemyWalk(), 6f, true);
    }

    void Update()
    {
        // Вне Playing — замираем (как игрок)
        if (GameManager.I != null && GameManager.I.State != GameState.Playing) return;

        // Границы не заданы (max <= min) — стоим на месте (обратная совместимость)
        if (patrolMax <= patrolMin) return;

        Vector3 p = transform.position;
        p.x += dir * speed * Time.deltaTime;

        // У края — зажимаем и разворачиваемся
        if (p.x >= patrolMax) { p.x = patrolMax; dir = -1; }
        else if (p.x <= patrolMin) { p.x = patrolMin; dir = 1; }

        transform.position = p;

        // Флипаем визуал по направлению движения (как у игрока)
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * dir;
        transform.localScale = s;
    }
}
