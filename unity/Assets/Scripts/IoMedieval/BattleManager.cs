using System.Collections.Generic;
using UnityEngine;
using static GameConfig;

public struct TeamBuff { public float t, am, dm; public Color col; }

class Shot { public float x0, y0, x1, y1, t; public LineRenderer lr; }

/// <summary>Zona segura: anillo rojo hacia afuera + línea blanca en el borde.</summary>
class ZoneView
{
    const int N = 96;
    readonly Mesh mesh = new Mesh();
    readonly LineRenderer line;
    float lastR = -1f;

    public ZoneView(Transform parent)
    {
        var go = new GameObject("ZonaFuera");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = SpriteFactory.DefaultMat();
        mr.sortingOrder = 80;
        var lg = new GameObject("ZonaBorde");
        lg.transform.SetParent(parent, false);
        line = lg.AddComponent<LineRenderer>();
        line.sharedMaterial = SpriteFactory.DefaultMat();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = N;
        line.startWidth = line.endWidth = 0.14f;
        line.startColor = line.endColor = new Color(1f, 0.3f, 0.24f);
        line.sortingOrder = 81;
    }

    public void Set(float r)
    {
        if (Mathf.Abs(r - lastR) < 0.5f) return;
        lastR = r;
        var verts = new Vector3[(N + 1) * 2];
        var cols = new Color[(N + 1) * 2];
        var tris = new int[N * 6];
        float cx = ZC * S, cy = -ZC * S, rin = r * S, rout = 6000f * S;
        var red = new Color(0.78f, 0.12f, 0.12f, 0.30f);
        for (int i = 0; i <= N; i++)
        {
            float a = i * TAU / N, c = Mathf.Cos(a), s = Mathf.Sin(a);
            verts[i * 2] = new Vector3(cx + c * rin, cy + s * rin, 0f);
            verts[i * 2 + 1] = new Vector3(cx + c * rout, cy + s * rout, 0f);
            cols[i * 2] = red; cols[i * 2 + 1] = red;
            if (i < N)
            {
                int k = i * 6, v = i * 2;
                tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 2;
                tris[k + 3] = v + 2; tris[k + 4] = v + 1; tris[k + 5] = v + 3;
            }
        }
        mesh.Clear();
        mesh.vertices = verts; mesh.colors = cols; mesh.triangles = tris;
        mesh.RecalculateBounds();
        for (int i = 0; i < N; i++)
        {
            float a = i * TAU / N;
            line.SetPosition(i, new Vector3(cx + Mathf.Cos(a) * rin, cy + Mathf.Sin(a) * rin, 0f));
        }
    }
}

/// <summary>
/// Simulación completa de la partida (puerto del prototipo web): comandantes, ejércitos, IA, aldeas,
/// zona, estructuras, habilidades y modo de 4 jugadores. No usa Physics2D: las colisiones son propias
/// y baratas, con rejilla espacial, para poder mover 300+ unidades en un celular.
/// </summary>
public class BattleManager : MonoBehaviour
{
    public enum GameState { Menu, Play, Over }

    public GameState State = GameState.Menu;
    public int NT = 2, MyClass = 0, ReviveMode = 0, MaxTroops = 70;
    public bool MixStart = true, Aggro;
    public float T;
    public Vector2 InputDir;                           // y hacia arriba en pantalla
    public readonly List<Unit> Units = new List<Unit>();
    public readonly Unit[] Cmd = new Unit[4];
    public readonly bool[] Elim = new bool[4];
    public readonly int[] Cnt = new int[5];
    public readonly TeamBuff[] TB = new TeamBuff[4];
    public readonly float[] AbCd = new float[4];
    public readonly int[] ClassOf = new int[4];
    public readonly List<Village> VillageList = new List<Village>();
    public Unit Player { get { return Cmd[0]; } }
    public int StatPeak, StatCaps;
    public string ToastMsg = "";
    public float ToastT;
    public System.Action<bool, int> OnGameOver;

    Camera cam;
    World world;
    ZoneView zone;
    Transform unitRoot;
    List<Unit>[] grid;
    int nextId = 1;
    float aiT, camZ = 1f;
    readonly float[] lastCombat = new float[5];
    readonly float[] reviveT = new float[4];
    readonly List<int>[] fallen = new List<int>[4];
    readonly List<Shot> shots = new List<Shot>();
    readonly Stack<LineRenderer> shotPool = new Stack<LineRenderer>();

    // ------------------------------------------------------------------ arranque
    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.15f, 0.10f);
        cam.transform.position = new Vector3(Starts[0].x * S, -Starts[0].y * S, -10f);
        world = new World(transform);
        zone = new ZoneView(transform);
        unitRoot = new GameObject("Unidades").transform;
        unitRoot.SetParent(transform, false);
        grid = new List<Unit>[GW * GW];
        for (int i = 0; i < grid.Length; i++) grid[i] = new List<Unit>();
        for (int i = 0; i < 4; i++) fallen[i] = new List<int>();
        world.ClearVillages(VillageList);
        zone.Set(1700f);
    }

    public void StartGame(int nt, int myClass)
    {
        NT = nt; MyClass = myClass;
        Reset();
        State = GameState.Play;
    }

    public void BackToMenu()
    {
        State = GameState.Menu;
    }

    Unit Mk(int team, int kind, float x, float y, int st)
    {
        var u = new Unit { id = nextId++, team = team, kind = kind, x = x, y = y, cd = Random.value * 0.5f, face = Random.value * TAU, hx = x, hy = y, cls = (kind == 1 && team < 4) ? ClassOf[team] : 0 };
        if (kind == 0)
        {
            u.st = st; u.hp = u.maxhp = StHp[st]; u.dmg = StDmg[st]; u.cdmax = StCd[st]; u.reach = StReach[st]; u.aggro = StAggro[st];
        }
        else if (kind == 1)
        {
            u.hp = u.maxhp = NT > 2 ? CmdHp4p : CmdHp1v1; u.dmg = 1f; u.cdmax = 0.8f; u.reach = 22f; u.aggro = 26f;
        }
        else
        {
            u.hp = u.maxhp = 2f; u.dmg = 0.8f; u.cdmax = 1f; u.aggro = 85f;
        }
        u.BuildView(unitRoot);
        Units.Add(u);
        return u;
    }

    public int Troops(int team)
    {
        int n = 0;
        for (int i = 0; i < Units.Count; i++) if (Units[i].kind == 0 && Units[i].team == team && Units[i].hp > 0f) n++;
        return n;
    }

    Unit SpawnSoldier(int team, int st, float x, float y)
    {
        float a = Random.value * TAU, r = 8f + Random.value * 22f;
        return Mk(team, 0, x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, st);
    }

    int AddMix(int team, int[] mix, float x, float y)
    {
        int left = Mathf.Max(0, MaxTroops - Troops(team)), got = 0;
        for (int st = 0; st < 3; st++)
            for (int i = 0; i < mix[st] && left > 0; i++) { SpawnSoldier(team, st, x, y); left--; got++; }
        return got;
    }

    int AddRandom(int team, int n, float x, float y)
    {
        n = Mathf.Min(n, Mathf.Max(0, MaxTroops - Troops(team)));
        for (int i = 0; i < n; i++) { float q = Random.value; SpawnSoldier(team, q < 0.5f ? 0 : (q < 0.75f ? 1 : 2), x, y); }
        return n;
    }

    void Reset()
    {
        foreach (var u in Units) u.Kill();
        Units.Clear();
        foreach (var s in shots) if (s.lr != null) Destroy(s.lr.gameObject);
        shots.Clear();
        foreach (var pl in shotPool) if (pl != null) Destroy(pl.gameObject);
        shotPool.Clear();
        world.ClearVillages(VillageList);
        VillageList.Clear();
        nextId = 1; T = 0f; aiT = 0f; Aggro = false; ToastMsg = ""; ToastT = 0f; StatPeak = 2; StatCaps = 0;
        for (int i = 0; i < 5; i++) { lastCombat[i] = -99f; Cnt[i] = 0; }
        for (int i = 0; i < 4; i++) { fallen[i].Clear(); reviveT[i] = 5f; TB[i] = new TeamBuff { col = Color.white, am = 1f, dm = 1f }; AbCd[i] = 0f; Elim[i] = false; Cmd[i] = null; ClassOf[i] = i == 0 ? MyClass : Random.Range(0, 3); }

        int nv = NT == 4 ? Villages.Length : 4;
        for (int i = 0; i < nv; i++)
        {
            var d = Villages[i];
            int df = d.def; int[] mx = d.mix;
            if (NT == 4 && i < 4) { df = 3; mx = new[] { 4, 3, 3 }; }
            var v = new Village { i = i, x = d.x, y = d.y, mix = mx, defCount = df, def0 = df };
            world.BuildVillageView(v);
            VillageList.Add(v);
            for (int k = 0; k < df; k++)
            {
                float a = k * TAU / df + 0.6f;
                var u = Mk(NEU, 2, v.x + Mathf.Cos(a) * 48f, v.y + Mathf.Sin(a) * 48f, 0);
                u.village = i; u.hx = u.x; u.hy = u.y;
            }
        }
        for (int b = 0; b < NT; b++)
        {
            var c = Mk(b, 1, Starts[b].x, Starts[b].y, 0);
            c.px = c.x; c.py = c.y; c.tx = c.x; c.ty = c.y;
            Cmd[b] = c;
        }
        int[] sm = MixStart ? new[] { 2, 2, 2 } : new[] { 2, 0, 0 };
        int n0 = 0;
        for (int q = 0; q < 3; q++)
            for (int m = 0; m < sm[q]; m++) { n0++; for (int b = 0; b < NT; b++) SpawnSoldier(b, q, Cmd[b].x, Cmd[b].y); }
        for (int b = 0; b < NT; b++) Cnt[b] = n0;
        BuildGrid();
        SnapCamera();
    }

    // ------------------------------------------------------------------ zona
    public float ZoneR(float tt)
    {
        float prev = 1700f;
        for (int i = 0; i < Phases.GetLength(0); i++)
        {
            float ps = Phases[i, 0], d = Phases[i, 1], r = Phases[i, 2];
            if (tt >= ps)
            {
                if (tt < ps + d) return prev + (r - prev) * ((tt - ps) / d);
                prev = r;
            }
            else break;
        }
        return prev;
    }

    public string ZoneText()
    {
        for (int i = 0; i < Phases.GetLength(0); i++)
        {
            float ps = Phases[i, 0], d = Phases[i, 1];
            if (T < ps) return "Zona cierra en " + Mathf.CeilToInt(ps - T) + " s";
            if (T < ps + d) return "¡La zona se cierra!";
        }
        return "Zona final";
    }

    // ------------------------------------------------------------------ rejilla y consultas
    void BuildGrid()
    {
        for (int i = 0; i < grid.Length; i++) grid[i].Clear();
        for (int j = 0; j < Units.Count; j++) { var u = Units[j]; grid[World.Cidx(u.x, u.y)].Add(u); }
    }

    Unit NearestEnemy(Unit u, float r)
    {
        int x0 = Mathf.Clamp((int)((u.x - r) / CELL), 0, GW - 1), x1 = Mathf.Clamp((int)((u.x + r) / CELL), 0, GW - 1);
        int y0 = Mathf.Clamp((int)((u.y - r) / CELL), 0, GW - 1), y1 = Mathf.Clamp((int)((u.y + r) / CELL), 0, GW - 1);
        Unit best = null; float bd = r * r;
        for (int cy = y0; cy <= y1; cy++)
            for (int cx = x0; cx <= x1; cx++)
            {
                var cell = grid[cy * GW + cx];
                for (int i = 0; i < cell.Count; i++)
                {
                    var v = cell[i];
                    if (v.team == u.team || v.hp <= 0f) continue;
                    float dx = v.x - u.x, dy = v.y - u.y, d = dx * dx + dy * dy;
                    if (d < bd) { bd = d; best = v; }
                }
            }
        return best;
    }

    bool ArrowBlocked(float x0, float y0, float x1, float y1)
    {
        float dx = x1 - x0, dy = y1 - y0, d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d < 24f) return false;
        int n = Mathf.CeilToInt((d - 16f) / 6f);
        for (int s = 0; s <= n; s++)
        {
            float f = (8f + (d - 16f) * s / n) / d, x = x0 + dx * f, y = y0 + dy * f;
            var cell = world.ogrid[World.Cidx(x, y)];
            for (int i = 0; i < cell.Count; i++)
            {
                var o = cell[i];
                if (o.rect && Mathf.Abs(x - o.x) < o.w / 2f && Mathf.Abs(y - o.y) < o.h / 2f) return true;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ movimiento y combate
    float StepTo(Unit u, float tx, float ty, float sp, float dt)
    {
        float dx = tx - u.x, dy = ty - u.y, d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d < 0.01f) return 0f;
        float s = Mathf.Min(sp * dt, d);
        u.x += dx / d * s; u.y += dy / d * s; u.face = Mathf.Atan2(dy, dx);
        return d;
    }

    float Hit(Unit u, Unit tg, float reach)
    {
        float dx = tg.x - u.x, dy = tg.y - u.y, d = Mathf.Sqrt(dx * dx + dy * dy);
        u.face = Mathf.Atan2(dy, dx);
        if (d <= reach && u.cd <= 0f)
        {
            bool bow = u.kind == 0 && u.st == 2;
            if (bow && ArrowBlocked(u.x, u.y, tg.x, tg.y)) return reach * 2f;   // pared de por medio: se acerca a rodearla
            tg.hp -= u.dmg * u.am * tg.dm; tg.hit = 0.12f; u.cd = u.cdmax; u.sw = 0.22f;
            lastCombat[u.team] = T; lastCombat[tg.team] = T;
            if (bow) AddShot(u.x, u.y, tg.x, tg.y);
        }
        return d;
    }

    void AddShot(float x0, float y0, float x1, float y1)
    {
        LineRenderer lr;
        if (shotPool.Count > 0) { lr = shotPool.Pop(); lr.gameObject.SetActive(true); }
        else
        {
            var go = new GameObject("flecha");
            go.transform.SetParent(transform, false);
            lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = SpriteFactory.DefaultMat();
            lr.positionCount = 2; lr.startWidth = lr.endWidth = 0.05f; lr.sortingOrder = 50;
            lr.startColor = lr.endColor = new Color(1f, 0.95f, 0.69f);
        }
        lr.SetPosition(0, new Vector3(x0 * S, -y0 * S, 0f));
        lr.SetPosition(1, new Vector3(x1 * S, -y1 * S, 0f));
        shots.Add(new Shot { x0 = x0, y0 = y0, x1 = x1, y1 = y1, t = 0.18f, lr = lr });
    }

    void Collide(Unit u)
    {
        float r = u.kind == 1 ? 9f : 6.5f;
        u.x = Mathf.Clamp(u.x, 10f, W - 10f); u.y = Mathf.Clamp(u.y, 10f, H - 10f);
        for (int pass = 0; pass < 2; pass++)
        {
            var cell = world.ogrid[World.Cidx(u.x, u.y)];
            for (int i = 0; i < cell.Count; i++)
            {
                var o = cell[i];
                if (!o.rect)
                {
                    float dx = u.x - o.x, dy = u.y - o.y, d = Mathf.Sqrt(dx * dx + dy * dy), m = o.r + r;
                    if (d < m)
                    {
                        if (d < 0.001f) { dx = 1f; dy = 0f; d = 1f; }
                        u.x = o.x + dx / d * m; u.y = o.y + dy / d * m;
                    }
                }
                else
                {
                    float hx = o.w / 2f, hy = o.h / 2f;
                    float px = Mathf.Clamp(u.x, o.x - hx, o.x + hx), py = Mathf.Clamp(u.y, o.y - hy, o.y + hy);
                    float dx = u.x - px, dy = u.y - py, d2 = dx * dx + dy * dy;
                    if (d2 < r * r)
                    {
                        if (d2 > 1e-6f) { float d = Mathf.Sqrt(d2); u.x = px + dx / d * r; u.y = py + dy / d * r; }
                        else
                        {
                            float ox = hx - Mathf.Abs(u.x - o.x), oy = hy - Mathf.Abs(u.y - o.y);
                            if (ox < oy) u.x = o.x + (u.x >= o.x ? 1f : -1f) * (hx + r);
                            else u.y = o.y + (u.y >= o.y ? 1f : -1f) * (hy + r);
                        }
                    }
                }
            }
        }
    }

    void Separate(Unit u)
    {
        const float R = 13f;
        int x0 = Mathf.Clamp((int)((u.x - R) / CELL), 0, GW - 1), x1 = Mathf.Clamp((int)((u.x + R) / CELL), 0, GW - 1);
        int y0 = Mathf.Clamp((int)((u.y - R) / CELL), 0, GW - 1), y1 = Mathf.Clamp((int)((u.y + R) / CELL), 0, GW - 1);
        for (int cy = y0; cy <= y1; cy++)
            for (int cx = x0; cx <= x1; cx++)
            {
                var cell = grid[cy * GW + cx];
                for (int i = 0; i < cell.Count; i++)
                {
                    var v = cell[i];
                    if (v == u) continue;
                    float dx = u.x - v.x, dy = u.y - v.y, d2 = dx * dx + dy * dy;
                    if (d2 < R * R)
                    {
                        if (d2 < 0.0001f) { u.x += Random.value - 0.5f; u.y += Random.value - 0.5f; continue; }
                        float d = Mathf.Sqrt(d2), push = (R - d) * 0.5f;
                        u.x += dx / d * push; u.y += dy / d * push;
                    }
                }
            }
    }

    // ------------------------------------------------------------------ habilidades
    public bool UseAbility(int team)
    {
        var c = Cmd[team];
        if (State != GameState.Play || c == null || c.hp <= 0f || AbCd[team] > 0f) return false;
        int kd = ClassOf[team];
        AbCd[team] = CkCd[kd];
        if (kd == 0) TB[team] = new TeamBuff { t = CkDur[kd], am = 1.5f, dm = 1f, col = CkColor[kd] };
        else if (kd == 1) TB[team] = new TeamBuff { t = CkDur[kd], am = 1f, dm = 0.5f, col = CkColor[kd] };
        else
        {
            TB[team] = new TeamBuff { t = CkDur[kd], am = 1f, dm = 1f, col = CkColor[kd] };
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.team == team && u.hp > 0f && Mathf.Abs(u.x - c.x) < 240f && Mathf.Abs(u.y - c.y) < 240f && Mathf.Sqrt((u.x - c.x) * (u.x - c.x) + (u.y - c.y) * (u.y - c.y)) < 240f)
                    u.hp = u.kind == 1 ? Mathf.Min(u.maxhp, u.hp + 10f) : u.maxhp;
            }
        }
        if (team == 0) Toast(CkSkill[kd] + "!", 2f);
        return true;
    }

    void Toast(string msg, float sec) { ToastMsg = msg; ToastT = sec; }

    // ------------------------------------------------------------------ IA
    void AiOne(int b)
    {
        var e = Cmd[b];
        float zr = ZoneR(T), tx, ty;
        Unit p = null; float pd = 1e9f;
        for (int i = 0; i < NT; i++)
        {
            if (i == b || Cmd[i] == null || Cmd[i].hp <= 0f) continue;
            float dq = Mathf.Sqrt((e.x - Cmd[i].x) * (e.x - Cmd[i].x) + (e.y - Cmd[i].y) * (e.y - Cmd[i].y));
            if (dq < pd) { pd = dq; p = Cmd[i]; }
        }
        float moved = Mathf.Sqrt((e.x - e.px) * (e.x - e.px) + (e.y - e.py) * (e.y - e.py));
        e.px = e.x; e.py = e.y;
        float dc = Mathf.Sqrt((e.x - ZC) * (e.x - ZC) + (e.y - ZC) * (e.y - ZC));
        if (p == null || dc > zr - 120f) { tx = ZC; ty = ZC; }
        else
        {
            int ea = Troops(b), pa = Troops(p.team);
            if (Aggro || (pd < 300f && ea >= pa * 0.8f) || (NT > 2 && pd < 450f && ea >= pa * 1.3f)) { tx = p.x; ty = p.y; }
            else
            {
                Village best = null; float bd = 1e9f;
                for (int i = 0; i < VillageList.Count; i++)
                {
                    var v = VillageList[i];
                    if (v.owner >= 0) continue;
                    float d = Mathf.Sqrt((e.x - v.x) * (e.x - v.x) + (e.y - v.y) * (e.y - v.y)), sc = d;
                    if (NT > 2)
                        for (int r = 0; r < NT; r++)
                        {
                            var rc = Cmd[r];
                            if (r == b || rc == null || rc.hp <= 0f) continue;
                            if (Mathf.Sqrt((rc.x - v.x) * (rc.x - v.x) + (rc.y - v.y) * (rc.y - v.y)) < 260f && Troops(r) > ea * 1.2f) sc += 900f;
                        }
                    if (sc < bd) { bd = sc; best = v; }
                }
                if (best != null)
                {
                    bd = Mathf.Sqrt((e.x - best.x) * (e.x - best.x) + (e.y - best.y) * (e.y - best.y));
                    if (best.defCount > 0 && ea > 0 && bd < 170f)
                    {
                        float a = Mathf.Atan2(e.y - best.y, e.x - best.x);
                        tx = best.x + Mathf.Cos(a) * 82f; ty = best.y + Mathf.Sin(a) * 82f;
                    }
                    else { tx = best.x; ty = best.y; }
                }
                else { tx = p.x; ty = p.y; }
            }
        }
        if (NT > 2 && e.hp < e.maxhp * 0.35f)
        {
            var fe = NearestEnemy(e, 170f);
            if (fe != null)
            {
                float fd = Mathf.Max(0.001f, Mathf.Sqrt((e.x - fe.x) * (e.x - fe.x) + (e.y - fe.y) * (e.y - fe.y)));
                tx = Mathf.Clamp(e.x + (e.x - fe.x) / fd * 260f, 60f, W - 60f); ty = Mathf.Clamp(e.y + (e.y - fe.y) / fd * 260f, 60f, H - 60f);
            }
        }
        float dd = Mathf.Sqrt((tx - e.x) * (tx - e.x) + (ty - e.y) * (ty - e.y));
        if (e.detour > 0f) e.detour -= 0.35f;
        else if (moved < 9f && dd > 45f) { e.detour = 1.2f; e.dsign = Random.value < 0.5f ? -1 : 1; }
        if (e.detour > 0f && dd > 1f)
        {
            float ux = (tx - e.x) / dd, uy = (ty - e.y) / dd;
            tx = e.x + (-uy * e.dsign) * 140f + ux * 50f; ty = e.y + (ux * e.dsign) * 140f + uy * 50f;
        }
        e.tx = tx; e.ty = ty;
    }

    // ------------------------------------------------------------------ bucle principal
    void Update()
    {
        if (State == GameState.Play) Tick(Mathf.Min(Time.deltaTime, 0.05f));
        SyncViews(Time.deltaTime);
    }

    void Tick(float dt)
    {
        int i, j, b;
        T += dt;
        for (i = 0; i < 5; i++) Cnt[i] = 0;
        for (i = 0; i < VillageList.Count; i++) VillageList[i].defCount = 0;
        for (i = 0; i < Units.Count; i++)
        {
            var u0 = Units[i];
            if (u0.kind == 0) u0.slot = Cnt[u0.team]++;
            else if (u0.kind == 2 && u0.village >= 0) VillageList[u0.village].defCount++;
        }
        if (Cnt[0] > StatPeak) StatPeak = Cnt[0];
        BuildGrid();
        for (b = 0; b < NT; b++) { AbCd[b] = Mathf.Max(0f, AbCd[b] - dt); if (TB[b].t > 0f) TB[b].t -= dt; }
        aiT -= dt;
        if (aiT <= 0f) { aiT = 0.35f; for (b = 1; b < NT; b++) if (Cmd[b].hp > 0f) AiOne(b); }
        for (b = 1; b < NT; b++) if (Cmd[b].hp > 0f && AbCd[b] <= 0f && T - lastCombat[b] < 1f && Cnt[b] >= 3) UseAbility(b);
        float zr = ZoneR(T);

        // efectos: habilidades, estructuras y dispersión de ejércitos eliminados
        for (i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            u.cd -= dt; u.sw -= dt; u.hit -= dt; u.am = 1f; u.dm = 1f;
            if (u.team < NEU && TB[u.team].t > 0f) { u.am *= TB[u.team].am; u.dm *= TB[u.team].dm; }
            if (u.kind == 0 && u.team < NEU && Elim[u.team]) u.hp -= u.maxhp * dt / 3.5f;
            for (j = 0; j < world.structures.Count; j++)
            {
                var c = world.structures[j];
                if (c.kind == StructKind.Fort)
                {
                    if (Mathf.Abs(u.x - c.x) < c.w / 2f - TH && Mathf.Abs(u.y - c.y) < c.w / 2f - TH) u.dm *= 0.5f;
                }
                else if (c.kind == StructKind.Open)
                {
                    if (Mathf.Abs(u.y - c.y) < c.h / 2f - TH2 && Mathf.Abs(u.x - c.x) < c.w / 2f && (c.dir > 0 ? u.x > c.x - c.w / 2f + TH2 : u.x < c.x + c.w / 2f - TH2)) u.am *= 1.5f;
                }
                else if ((u.x - c.x) * (u.x - c.x) + (u.y - c.y) * (u.y - c.y) < AURA * AURA)
                    u.hp = Mathf.Min(u.maxhp, u.hp + (u.kind == 1 ? 2f : 1.2f) * dt);
            }
        }

        // comportamiento
        Vector2 iv = new Vector2(InputDir.x, -InputDir.y);
        for (i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (u.hp <= 0f) continue;
            if (u.kind == 1)
            {
                if (u == Cmd[0])
                {
                    u.x += iv.x * SPEED * dt; u.y += iv.y * SPEED * dt;
                    if (Mathf.Abs(iv.x) + Mathf.Abs(iv.y) > 0.1f) u.face = Mathf.Atan2(iv.y, iv.x);
                }
                else if ((u.tx - u.x) * (u.tx - u.x) + (u.ty - u.y) * (u.ty - u.y) > 100f) StepTo(u, u.tx, u.ty, SPEED * 0.95f, dt);
                var tg = NearestEnemy(u, 26f);
                if (tg != null) Hit(u, tg, 22f);
            }
            else if (u.kind == 0)
            {
                var cm = Cmd[u.team];
                float dc = Mathf.Sqrt((u.x - cm.x) * (u.x - cm.x) + (u.y - cm.y) * (u.y - cm.y));
                Unit tgt = null;
                if (dc > 420f) { float a0 = u.slot * 2.39996f; u.x = cm.x + Mathf.Cos(a0) * 30f; u.y = cm.y + Mathf.Sin(a0) * 30f; dc = 30f; }
                if (dc < LEASH) tgt = NearestEnemy(u, u.aggro);
                if (tgt != null)
                {
                    float d = Hit(u, tgt, u.reach);
                    if (d > u.reach * 0.9f) StepTo(u, tgt.x, tgt.y, SPEED, dt);
                }
                else
                {
                    float a = u.slot * 2.39996f, r = 16f + 8.5f * Mathf.Sqrt(u.slot);
                    float sx = cm.x + Mathf.Cos(a) * r, sy = cm.y + Mathf.Sin(a) * r;
                    float dsl = Mathf.Sqrt((sx - u.x) * (sx - u.x) + (sy - u.y) * (sy - u.y));
                    if (dsl > 5f) StepTo(u, sx, sy, SPEED * (dsl > 70f ? 1.3f : 1f), dt);
                }
            }
            else
            {
                Unit tgd = null;
                float dh = Mathf.Sqrt((u.x - u.hx) * (u.x - u.hx) + (u.y - u.hy) * (u.y - u.hy));
                if (dh < 170f) tgd = NearestEnemy(u, 85f);
                if (tgd != null)
                {
                    float dd = Hit(u, tgd, ATK_R);
                    if (dd > ATK_R) StepTo(u, tgd.x, tgd.y, 115f, dt);
                }
                else if (dh > 4f) StepTo(u, u.hx, u.hy, 100f, dt);
            }
        }
        for (i = 0; i < Units.Count; i++) Separate(Units[i]);
        for (i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            Collide(u);
            if ((u.x - ZC) * (u.x - ZC) + (u.y - ZC) * (u.y - ZC) > zr * zr) { u.hp -= 2f * dt; u.outZone = true; } else u.outZone = false;
        }

        // aldeas
        for (i = 0; i < VillageList.Count; i++)
        {
            var v = VillageList[i];
            if (v.owner >= 0) continue;
            if (v.defCount > 0) { v.prog = 0f; continue; }
            int who = -1, ncc = 0;
            for (b = 0; b < NT; b++)
            {
                var c = Cmd[b];
                if (c != null && c.hp > 0f && (c.x - v.x) * (c.x - v.x) + (c.y - v.y) * (c.y - v.y) < 75f * 75f) { ncc++; who = b; }
            }
            if (ncc != 1) who = -1;
            if (who >= 0)
            {
                int hostile = 0;
                for (j = 0; j < Units.Count; j++)
                {
                    var o = Units[j];
                    if (o.hp > 0f && o.team != who && o.team < NEU && (o.x - v.x) * (o.x - v.x) + (o.y - v.y) * (o.y - v.y) < 100f * 100f) hostile++;
                }
                if (hostile == 0)
                {
                    if (v.capTeam != who) { v.capTeam = who; v.prog = 0f; }
                    v.prog += dt / CAP_T;
                }
            }
            else v.prog = Mathf.Max(0f, v.prog - dt / CAP_T * 0.5f);
            if (v.prog >= 1f)
            {
                v.owner = v.capTeam; v.prog = 1f;
                world.MakeVillageSolid(v);                      // gris = obstáculo sólido que bloquea flechas
                int got = AddMix(v.owner, v.mix, v.x, v.y);
                if (v.owner == 0) { StatCaps++; Toast("¡Aldea capturada! +" + got + " soldados", 3f); }
                else Toast((NT > 2 ? TeamName[v.owner] : "El enemigo") + " capturó una aldea", 3f);
            }
        }

        for (i = shots.Count - 1; i >= 0; i--)
        {
            shots[i].t -= dt;
            if (shots[i].t <= 0f) { shots[i].lr.gameObject.SetActive(false); shotPool.Push(shots[i].lr); shots.RemoveAt(i); }
        }

        // bajas y revivir
        var alive = new List<Unit>(Units.Count);
        for (i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (u.hp > 0f) alive.Add(u);
            else
            {
                if (u.kind == 0 && u.team < NEU && fallen[u.team].Count < 150) fallen[u.team].Add(u.st);
                u.Kill();
            }
        }
        Units.Clear(); Units.AddRange(alive);
        for (b = 0; b < NT; b++)
        {
            var c = Cmd[b];
            if (c.hp <= 0f) continue;
            if (ReviveMode == 0)
            {
                if (fallen[b].Count > 0 && T - lastCombat[b] > 3f)
                {
                    int n = 0;
                    while (fallen[b].Count > 0 && Troops(b) < MaxTroops) { SpawnSoldier(b, fallen[b][0], c.x, c.y); fallen[b].RemoveAt(0); n++; }
                    if (n > 0 && b == 0) Toast("¡Batalla ganada! +" + n + " soldados regresan", 3f);
                }
            }
            else if (ReviveMode == 1)
            {
                if (fallen[b].Count > 0)
                {
                    reviveT[b] -= dt;
                    if (reviveT[b] <= 0f)
                    {
                        reviveT[b] = 5f;
                        if (Troops(b) < MaxTroops) { SpawnSoldier(b, fallen[b][0], c.x, c.y); fallen[b].RemoveAt(0); }
                    }
                }
                else reviveT[b] = 5f;
            }
        }

        if (ToastT > 0f) ToastT -= dt;

        // eliminaciones y fin de partida
        for (b = 1; b < NT; b++)
            if (!Elim[b] && Cmd[b].hp <= 0f)
            {
                Elim[b] = true; fallen[b].Clear();
                if (NT > 2) Toast("¡Comandante " + TeamName[b].ToLower() + " eliminado!", 3f);
            }
        int alv = 0;
        for (b = 1; b < NT; b++) if (Cmd[b].hp > 0f) alv++;
        if (Cmd[0].hp <= 0f) Finish(false, alv + 1);
        else if (alv == 0) Finish(true, 1);
    }

    void Finish(bool win, int rank)
    {
        if (State != GameState.Play) return;
        State = GameState.Over;
        InputDir = Vector2.zero;
        if (OnGameOver != null) OnGameOver(win, rank);
    }

    // ------------------------------------------------------------------ vista
    void SyncViews(float dt)
    {
        for (int i = 0; i < Units.Count; i++) Units[i].Sync();
        for (int i = 0; i < VillageList.Count; i++)
        {
            var v = VillageList[i];
            if (v.owner >= 0 && !v.grayShown) world.SetVillageGray(v);
            bool showBar = v.owner < 0 && v.prog > 0f;
            v.barBg.enabled = showBar; v.barFill.enabled = showBar;
            if (showBar)
            {
                v.barFill.color = TeamColor[Mathf.Max(0, v.capTeam)];
                v.barFill.transform.localScale = new Vector3(60f * S * Mathf.Clamp01(v.prog), 6f * S, 1f);
            }
        }
        zone.Set(State == GameState.Menu ? 1700f : ZoneR(T));

        // cámara: sigue al jugador, se aleja un poco cuando el ejército crece
        if (cam == null) return;
        float k = Mathf.Min(1f, Cnt[0] / 100f);
        float visMin = 560f / 1.3f / (1f - 0.28f * k);                               // unidades de simulación visibles en el lado corto
        float aspect = (float)Screen.height / Mathf.Min(Screen.width, Screen.height);
        float targetSize = visMin * S * 0.5f * aspect;
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, Mathf.Min(1f, 3f * dt));
        Vector2 fp = Starts[0];
        if (Cmd[0] != null) fp = new Vector2(Cmd[0].x, Cmd[0].y);
        var tp = new Vector3(fp.x * S, -fp.y * S, -10f);
        cam.transform.position = Vector3.Lerp(cam.transform.position, tp, Mathf.Min(1f, 8f * dt));
    }

    void SnapCamera()
    {
        if (cam == null) return;
        float aspect = (float)Screen.height / Mathf.Min(Screen.width, Screen.height);
        cam.orthographicSize = 560f / 1.3f * S * 0.5f * aspect / (1f - 0.28f * 0.05f);
        cam.transform.position = new Vector3(Cmd[0].x * S, -Cmd[0].y * S, -10f);
    }

    // ------------------------------------------------------------------ herramientas de prueba
    public void Stress()
    {
        if (State != GameState.Play) return;
        Aggro = true;
        for (int b = 0; b < NT; b++) AddRandom(b, MaxTroops, Cmd[b].x, Cmd[b].y);
        if (NT == 2) { Cmd[0].x = 1000f; Cmd[0].y = 1200f; Cmd[1].x = 1400f; Cmd[1].y = 1200f; }
        else for (int b = 0; b < NT; b++) { Cmd[b].x = ZC + Mathf.Cos(b * TAU / NT + 0.785f) * 250f; Cmd[b].y = ZC + Mathf.Sin(b * TAU / NT + 0.785f) * 250f; }
        for (int b = 1; b < NT; b++) { Cmd[b].px = Cmd[b].x; Cmd[b].py = Cmd[b].y; }
        for (int i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (u.kind != 0) continue;
            var c = Cmd[u.team];
            u.x = c.x + (Random.value - 0.5f) * 110f; u.y = c.y + (Random.value - 0.5f) * 110f;
        }
        Toast("Prueba de estrés: mira los FPS", 4f);
    }

    public void CycleRevive() { ReviveMode = (ReviveMode + 1) % 3; }
    public void ToggleMax() { MaxTroops = MaxTroops == 70 ? 100 : 70; }
}
