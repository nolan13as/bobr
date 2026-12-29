using UnityEngine;

// Покадровая анимация: листает кадры Sprite[] с заданным fps и пишет в SpriteRenderer.
// Play(key, frames, fps, loop): если key совпадает с текущим — не перезапускает;
// иначе начинает новый. Незацикленные (loop=false, напр. удар) по завершении
// сами переключаются обратно на предыдущую зацикленную анимацию.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    SpriteRenderer sr;

    string currentKey;
    Sprite[] frames;
    float fps = 8f;
    bool loop = true;
    int frame;
    float timer;
    bool finished;

    // Куда вернуться после завершения незацикленной анимации.
    string prevKey;
    Sprite[] prevFrames;
    float prevFps;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Play(string key, Sprite[] newFrames, float newFps, bool newLoop)
    {
        if (newFrames == null || newFrames.Length == 0) return;

        // Повторный запрос той же ЗАЦИКЛЕННОЙ анимации — ничего не делаем.
        // Для НЕзацикленной (удар) повторный вызов перезапускает её с кадра 0
        // (частые клики не «залипают» на последнем кадре), но при этом НЕ теряем
        // ранее сохранённую зацикленную анимацию для возврата.
        if (key == currentKey && newLoop && !finished) return;

        // Запоминаем предыдущую зацикленную анимацию, чтобы вернуться после удара.
        // Перезапуск незацикленной поверх незацикленной (attack→attack) prevKey
        // НЕ перетирает (условие loop==true), так что возврат сохраняется.
        if (newLoop == false && loop && currentKey != null)
        {
            prevKey = currentKey;
            prevFrames = frames;
            prevFps = fps;
        }

        currentKey = key;
        frames = newFrames;
        fps = newFps > 0f ? newFps : 1f;
        loop = newLoop;
        frame = 0;
        timer = 0f;
        finished = false;

        if (sr != null) sr.sprite = frames[0];
    }

    void Update()
    {
        if (sr == null || frames == null || frames.Length == 0) return;

        if (finished)
        {
            // Незацикленная закончилась — вернуться на предыдущую зацикленную.
            if (prevFrames != null && prevFrames.Length > 0)
            {
                string k = prevKey;
                Sprite[] f = prevFrames;
                float fp = prevFps;
                prevFrames = null;
                prevKey = null;
                Play(k, f, fp, true);
            }
            return;
        }

        if (frames.Length == 1)
        {
            sr.sprite = frames[0];
            return;
        }

        timer += Time.deltaTime;
        float step = 1f / fps;
        while (timer >= step)
        {
            timer -= step;
            frame++;
            if (frame >= frames.Length)
            {
                if (loop)
                {
                    frame = 0;
                }
                else
                {
                    frame = frames.Length - 1;
                    finished = true;
                    break;
                }
            }
        }

        sr.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
    }
}
