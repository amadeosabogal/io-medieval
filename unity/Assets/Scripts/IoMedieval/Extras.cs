using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using static GameConfig;

/// <summary>Minimapa: una textura pequeña que se redibuja unas 8 veces por segundo.</summary>
public class Minimap : MonoBehaviour
{
    const int N = 110;
    BattleManager bm;
    Texture2D tex;
    Color32[] px = new Color32[N * N];
    float t;

    public static Minimap Create(Transform parent, BattleManager bm)
    {
        var go = new GameObject("Minimapa", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-14f, -14f);
        rt.sizeDelta = new Vector2(130f, 130f);
        var frame = go.AddComponent<Image>();
        frame.color = new Color(0f, 0f, 0f, 0.55f);
        frame.raycastTarget = false;
        var rawGO = new GameObject("mapa", typeof(RectTransform));
        rawGO.transform.SetParent(go.transform, false);
        var rr = (RectTransform)rawGO.transform;
        rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one;
        rr.offsetMin = new Vector2(4f, 4f); rr.offsetMax = new Vector2(-4f, -4f);
        var raw = rawGO.AddComponent<RawImage>();
        raw.raycastTarget = false;
        var m = go.AddComponent<Minimap>();
        m.bm = bm;
        m.tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        m.tex.filterMode = FilterMode.Point;
        m.tex.wrapMode = TextureWrapMode.Clamp;
        raw.texture = m.tex;
        return m;
    }

    void Dot(int cx, int cy, int r, Color32 c)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (x >= 0 && y >= 0 && x < N && y < N) px[y * N + x] = c;
    }

    static int P(float v) { return Mathf.Clamp((int)(v / W * N), 0, N - 1); }
    static int PY(float v) { return Mathf.Clamp(N - 1 - (int)(v / H * N), 0, N - 1); }   // la simulación va con y hacia abajo

    void Update()
    {
        if (bm == null) return;
        t -= Time.unscaledDeltaTime;
        if (t > 0f) return;
        t = 0.125f;

        var bg = new Color32(24, 58, 32, 255);
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        // zona segura: borde blanco
        float zr = bm.State == BattleManager.GameState.Menu ? 1700f : bm.ZoneR(bm.T);
        float pr = zr / W * N;
        float c0 = N * 0.5f;
        for (int a = 0; a < 360; a += 2)
        {
            float rad = a * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(c0 + Mathf.Cos(rad) * pr), y = Mathf.RoundToInt(c0 + Mathf.Sin(rad) * pr);
            if (x >= 0 && y >= 0 && x < N && y < N) px[y * N + x] = new Color32(240, 240, 240, 255);
        }

        // estructuras
        for (int i = 0; i < Structures.Length; i++)
        {
            var s = Structures[i];
            Color32 col = s.kind == StructKind.Fort ? new Color32(143, 180, 255, 255) : s.kind == StructKind.Heal ? new Color32(88, 211, 106, 255) : new Color32(255, 138, 60, 255);
            int x0 = P(s.x - s.w / 2f), x1 = P(s.x + s.w / 2f), y0 = PY(s.y + s.h / 2f), y1 = PY(s.y - s.h / 2f);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) px[y * N + x] = col;
        }

        // aldeas
        for (int i = 0; i < bm.VillageList.Count; i++)
        {
            var v = bm.VillageList[i];
            Color32 c = v.owner >= 0 ? (Color32)TeamColor[v.owner] : new Color32(200, 200, 200, 255);
            Dot(P(v.x), PY(v.y), 2, new Color32(20, 20, 20, 255));
            Dot(P(v.x), PY(v.y), 1, c);
        }

        // unidades
        for (int i = 0; i < bm.Units.Count; i++)
        {
            var u = bm.Units[i];
            if (u.hp <= 0f || u.team >= NEU) continue;
            Color32 c = TeamColor[u.team];
            if (u.kind == 1) Dot(P(u.x), PY(u.y), 2, c);
            else px[PY(u.y) * N + P(u.x)] = c;
        }

        // el jugador parpadea
        if (bm.Player != null && bm.Player.hp > 0f && ((int)(Time.unscaledTime * 3f) & 1) == 0)
            Dot(P(bm.Player.x), PY(bm.Player.y), 2, new Color32(255, 255, 255, 255));

        tex.SetPixels32(px);
        tex.Apply(false);
    }
}

/// <summary>Sonidos generados por código (sin archivos). Se disparan mirando el estado del juego.</summary>
public class GameAudio : MonoBehaviour
{
    BattleManager bm;
    AudioSource src;
    AudioClip hit, die, ability, ding, ping;
    int lastUnits;
    float lastAb;
    string lastToast = "";
    float hitGate;
    bool muted;

    public static GameAudio Create(Transform parent, BattleManager bm)
    {
        var go = new GameObject("Audio");
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<GameAudio>();
        a.bm = bm;
        a.src = go.AddComponent<AudioSource>();
        a.src.spatialBlend = 0f;
        a.Make();
        if (Object.FindFirstObjectByType<AudioListener>() == null && Camera.main != null) Camera.main.gameObject.AddComponent<AudioListener>();
        return a;
    }

    const int SR = 22050;

    static AudioClip Clip(string name, float sec, System.Func<float, float> f)
    {
        int n = (int)(sec * SR);
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    void Make()
    {
        var rnd = new System.Random(5);
        hit = Clip("golpe", 0.09f, t => ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 55f) * 0.45f + Mathf.Sin(t * 2f * Mathf.PI * 170f) * Mathf.Exp(-t * 40f) * 0.4f);
        die = Clip("caida", 0.28f, t => Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(330f, 90f, t / 0.28f)) * Mathf.Exp(-t * 9f) * 0.5f);
        ability = Clip("grito", 0.6f, t => (Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(180f, 420f, t / 0.6f)) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(270f, 630f, t / 0.6f))) * Mathf.Min(1f, t * 20f) * Mathf.Exp(-t * 3.2f) * 0.35f);
        ding = Clip("ding", 0.5f, t => (Mathf.Sin(t * 2f * Mathf.PI * 660f) + Mathf.Sin(t * 2f * Mathf.PI * 990f) * (t > 0.12f ? 1f : 0f)) * Mathf.Exp(-t * 6f) * 0.3f);
        ping = Clip("alerta", 0.3f, t => Mathf.Sin(t * 2f * Mathf.PI * 300f) * Mathf.Exp(-t * 8f) * 0.4f);
        lastAb = 0f;
    }

    void Update()
    {
        if (bm == null || src == null) return;
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.mKey.wasPressedThisFrame) muted = !muted;
#else
        if (Input.GetKeyDown(KeyCode.M)) muted = !muted;
#endif
        if (muted || bm.State != BattleManager.GameState.Play) { lastUnits = bm.Units.Count; lastAb = bm.AbCd[0]; return; }

        hitGate -= Time.unscaledDeltaTime;
        // golpes: solo cerca del jugador y como mucho ~12 por segundo
        if (hitGate <= 0f && bm.Player != null)
        {
            int n = 0;
            for (int i = 0; i < bm.Units.Count && n < 1; i++)
            {
                var u = bm.Units[i];
                if (u.sw > 0.2f && Mathf.Abs(u.x - bm.Player.x) < 380f && Mathf.Abs(u.y - bm.Player.y) < 380f) n++;
            }
            if (n > 0) { src.PlayOneShot(hit, 0.35f); hitGate = 0.08f; }
        }
        // bajas
        int cnt = bm.Units.Count;
        if (cnt < lastUnits) src.PlayOneShot(die, 0.3f);
        lastUnits = cnt;
        // habilidad
        float ab = bm.AbCd[0];
        if (ab > lastAb + 0.5f) src.PlayOneShot(ability, 0.6f);
        lastAb = ab;
        // avisos (captura, comandante eliminado...)
        if (bm.ToastMsg != lastToast && bm.ToastT > 0f)
        {
            lastToast = bm.ToastMsg;
            if (!lastToast.EndsWith("!") || lastToast.Contains("capturada") || lastToast.Contains("ganada")) src.PlayOneShot(ding, 0.55f);
        }
    }
}
