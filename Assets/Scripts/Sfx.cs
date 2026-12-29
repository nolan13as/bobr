using UnityEngine;

// Процедурные звуки без ассетов: короткие клипы генерируются кодом
// через AudioClip.Create и проигрываются PlayClipAtPoint у камеры.
// Клипы кэшируются и создаются лениво при первом обращении.
public static class Sfx
{
    const int SampleRate = 44100;

    static AudioClip coinClip;
    static AudioClip jumpClip;
    static AudioClip hitClip;
    static AudioClip stompClip;
    static AudioClip finishClip;
    static AudioClip powerupClip;
    static AudioClip curvaClip;

    // Пользовательский множитель громкости звуков (0..1), из настроек/PlayerPrefs.
    // По умолчанию 1 — без настроек звуки звучат как раньше.
    static float sfxVolume = 1f;

    // Установить пользовательскую громкость звуков (0..1). Применяется ко всем
    // последующим вызовам PlayClipAtPoint как множитель громкости.
    public static void SetSfxVolume(float v)
    {
        if (v < 0f) v = 0f;
        if (v > 1f) v = 1f;
        sfxVolume = v;
    }

    // Монетка — короткий высокий «дзинь»
    public static void Coin()
    {
        if (coinClip == null) coinClip = MakeTone("sfx_coin", 1320f, 0.1f, 0.25f, false);
        Play(coinClip);
    }

    // Прыжок — короткий средний «туп»
    public static void Jump()
    {
        if (jumpClip == null) jumpClip = MakeTone("sfx_jump", 520f, 0.09f, 0.25f, true);
        Play(jumpClip);
    }

    // Удар дубиной — низкий квадратный «бам»
    public static void Hit()
    {
        if (hitClip == null) hitClip = MakeTone("sfx_hit", 180f, 0.12f, 0.3f, true);
        Play(hitClip);
    }

    // Стомп — глухой короткий «пум»
    public static void Stomp()
    {
        if (stompClip == null) stompClip = MakeTone("sfx_stomp", 260f, 0.1f, 0.3f, true);
        Play(stompClip);
    }

    // Финиш — чуть длиннее, яркий «дзиинь»
    public static void Finish()
    {
        if (finishClip == null) finishClip = MakeTone("sfx_finish", 880f, 0.2f, 0.3f, false);
        Play(finishClip);
    }

    // Трансформация (подбор пикапа формы) — яркий высокий «пиу-у»
    public static void Powerup()
    {
        if (powerupClip == null) powerupClip = MakeTone("sfx_powerup", 990f, 0.22f, 0.3f, false);
        Play(powerupClip);
    }

    // Крик «Курва!» при окончании формы — короткий грубый квадратный выкрик
    public static void Curva()
    {
        if (curvaClip == null) curvaClip = MakeTone("sfx_curva", 300f, 0.18f, 0.32f, true);
        Play(curvaClip);
    }

    // Проигрываем клип в позиции камеры (или в нуле, если камеры нет)
    static void Play(AudioClip clip)
    {
        if (clip == null) return;
        // При нулевой громкости звуков — не проигрываем вовсе.
        if (sfxVolume <= 0f) return;
        Vector3 pos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(clip, pos, sfxVolume);
    }

    // Генерация тона: синус или квадрат, с затуханием к концу (чтобы не щёлкало)
    static AudioClip MakeTone(string name, float freq, float duration, float volume, bool square)
    {
        int samples = Mathf.Max(1, (int)(SampleRate * duration));
        // Короткий attack в начале (несколько мс), чтобы амплитуда нарастала
        // с нуля и клип не «щёлкал» на старте. ~3 мс, но не длиннее четверти клипа.
        int attack = Mathf.Min((int)(SampleRate * 0.003f), samples / 4);
        if (attack < 1) attack = 1;
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float phase = Mathf.Sin(2f * Mathf.PI * freq * t);
            float v = square ? (phase >= 0f ? 1f : -1f) : phase;
            // линейное затухание до нуля к концу клипа
            float env = 1f - ((float)i / samples);
            // короткий фронт нарастания в начале (убирает щелчок на старте)
            if (i < attack) env *= (float)i / attack;
            data[i] = v * env * volume;
        }
        var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
