using System.Collections.Generic;
using UnityEngine;
using static GameConfig;

public class Obs
{
    public bool rect;
    public float x, y, r, w, h;
    public int cx0, cx1, cy0, cy1;
}

public class Village
{
    public int i;
    public float x, y;
    public int[] mix;
    public int owner = -1, capTeam = -1, defCount, def0;
    public float prog;
    public readonly List<Obs> houses = new List<Obs>();
    public readonly List<SpriteRenderer> tints = new List<SpriteRenderer>();
    public readonly List<Color> baseCols = new List<Color>();
    public SpriteRenderer barBg, barFill;
    public bool grayShown, art;
}

/// <summary>Mapa estático: árboles, castillos, torres, estructuras abiertas, y las colisiones de todo eso.</summary>
public class World
{
    public readonly List<Obs>[] ogrid = new List<Obs>[GW * GW];
    public readonly List<StructDef> structures = new List<StructDef>();
    public readonly Transform root;
    public Transform villageRoot;

    public World(Transform parent)
    {
        for (int i = 0; i < ogrid.Length; i++) ogrid[i] = new List<Obs>();
        root = new GameObject("Mundo").transform;
        root.SetParent(parent, false);
        Build();
    }

    public static int Cidx(float x, float y)
    {
        int cx = Mathf.Clamp((int)(x / CELL), 0, GW - 1), cy = Mathf.Clamp((int)(y / CELL), 0, GW - 1);
        return cy * GW + cx;
    }

    void AddToGrid(Obs o, float x0, float y0, float x1, float y1)
    {
        o.cx0 = Mathf.Clamp((int)(x0 / CELL), 0, GW - 1); o.cx1 = Mathf.Clamp((int)(x1 / CELL), 0, GW - 1);
        o.cy0 = Mathf.Clamp((int)(y0 / CELL), 0, GW - 1); o.cy1 = Mathf.Clamp((int)(y1 / CELL), 0, GW - 1);
        for (int cy = o.cy0; cy <= o.cy1; cy++)
            for (int cx = o.cx0; cx <= o.cx1; cx++) ogrid[cy * GW + cx].Add(o);
    }

    public Obs AddCircle(float x, float y, float r)
    {
        var o = new Obs { rect = false, x = x, y = y, r = r };
        AddToGrid(o, x - 19f, y - 19f, x + 19f, y + 19f);
        return o;
    }

    public Obs AddRect(float x, float y, float w, float h, float margin)
    {
        var o = new Obs { rect = true, x = x, y = y, w = w, h = h };
        AddToGrid(o, x - w / 2f - margin, y - h / 2f - margin, x + w / 2f + margin, y + h / 2f + margin);
        return o;
    }

    public void Remove(Obs o)
    {
        for (int cy = o.cy0; cy <= o.cy1; cy++)
            for (int cx = o.cx0; cx <= o.cx1; cx++) ogrid[cy * GW + cx].Remove(o);
    }

    void Wall(float x, float y, float w, float h)
    {
        AddRect(x, y, w, h, 12f);
        bool hor = w >= h;
        Sprite ws = hor ? SpriteFactory.LoadTiled("fort/muro_h", h / 40f) : SpriteFactory.LoadTiled("fort/muro_v", w / 40f);
        // sombra y borde oscuro
        SpriteFactory.Make("muroSombra", root, SpriteFactory.Square(), new Color(0f, 0f, 0f, 0.2f), -8, x + 5f, y + 7f, w, h);
        SpriteFactory.Make("muroBorde", root, SpriteFactory.Square(), new Color(0.17f, 0.19f, 0.22f), -7, x, y, w + 4f, h + 4f);
        if (ws != null) SpriteFactory.MakeTiledRect("muro", root, ws, -6, x, y, w, h);
        else SpriteFactory.Make("muro", root, SpriteFactory.Square(), new Color(0.62f, 0.66f, 0.72f), -6, x, y, w, h);
    }

    /// <summary>Torre redonda de piedra vista desde arriba. (px, py) es el centro de la base.</summary>
    void TowerArt(float px, float py, float wd)
    {
        Sprite ts = SpriteFactory.Load("fort/torre", 0.5f, 0.5f);
        if (ts == null) { SpriteFactory.Make("torreEsq", root, SpriteFactory.Circle(), new Color(0.55f, 0.58f, 0.63f), -4, px, py, 34f, 34f); return; }
        float h = wd * ts.rect.height / ts.rect.width;
        SpriteFactory.Make("torreSombra", root, SpriteFactory.Circle(), new Color(0f, 0f, 0f, 0.25f), -5, px + 3f, py + h * 0.2f, wd * 0.84f, wd * 0.4f);
        SpriteFactory.MakeArt("torreArte", root, ts, -4, px, py - h * 0.12f, h);
    }

    void Build()
    {
        // suelo: textura de pasto que se repite (o el verde liso si falta la imagen)
        Sprite grass = SpriteFactory.LoadTile("entorno/pasto", 384f);
        if (grass != null)
        {
            var g = new GameObject("suelo");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(ZC * S, -ZC * S, 0f);
            var gr = g.AddComponent<SpriteRenderer>();
            gr.sprite = grass; gr.sharedMaterial = SpriteFactory.DefaultMat(); gr.sortingOrder = -100;
            gr.drawMode = SpriteDrawMode.Tiled; gr.size = new Vector2(W * S, H * S);
        }
        else
        {
            SpriteFactory.Make("suelo", root, SpriteFactory.Square(), new Color(0.435f, 0.749f, 0.353f), -100, ZC, ZC, W, H);
            for (int ty = 0; ty < 12; ty++)
                for (int tx = 0; tx < 12; tx++)
                    if ((tx + ty) % 2 == 0)
                        SpriteFactory.Make("losa", root, SpriteFactory.Square(), new Color(0.40f, 0.71f, 0.32f), -99, tx * 200f + 100f, ty * 200f + 100f, 200f, 200f);
        }
        SpriteFactory.Make("borde", root, SpriteFactory.Square(), new Color(0.18f, 0.29f, 0.16f), -101, ZC, ZC, W + 90f, H + 90f);

        foreach (var s in Structures)
        {
            structures.Add(s);
            if (s.kind == StructKind.Fort) BuildFort(s);
            else if (s.kind == StructKind.Heal) BuildHeal(s);
            else BuildOpen(s);
        }
        BuildProps();
        BuildTrees();
    }

    void BuildFort(StructDef c)
    {
        float sz = c.w, x = c.x, y = c.y, pw = (sz - GATE) / 2f;
        FloorArt("fuerteSuelo", x, y, sz - 2f * TH, sz - 2f * TH, new Color(0.78f, 0.84f, 0.95f), new Color(0.27f, 0.51f, 1f, 0.16f));
        SpriteFactory.Make("puerta", root, SpriteFactory.Square(), new Color(0.76f, 0.62f, 0.4f), -19, x, y + sz / 2f - TH / 2f, GATE, TH);
        Wall(x, y - sz / 2f + TH / 2f, sz, TH);
        Wall(x - sz / 2f + TH / 2f, y, TH, sz);
        Wall(x + sz / 2f - TH / 2f, y, TH, sz);
        Wall(x - sz / 2f + pw / 2f, y + sz / 2f - TH / 2f, pw, TH);
        Wall(x + sz / 2f - pw / 2f, y + sz / 2f - TH / 2f, pw, TH);
        TowerArt(x - sz / 2f, y - sz / 2f, 62f); TowerArt(x + sz / 2f, y - sz / 2f, 62f);
        TowerArt(x - sz / 2f, y + sz / 2f, 62f); TowerArt(x + sz / 2f, y + sz / 2f, 62f);
        Sprite d0 = SpriteFactory.Load("fort/puerta0", 0.5f, 0.5f), d1 = SpriteFactory.Load("fort/puerta1", 0.5f, 0.5f);
        if (d0 != null && d1 != null)
        {
            float dh = TH + 30f, dw = dh * d0.rect.width / d0.rect.height, cy = y + sz / 2f - TH - 12f + dh / 2f;
            SpriteFactory.MakeArt("puertaI", root, d0, -4, x - GATE / 2f - dw / 2f + 4f, cy, dh);
            SpriteFactory.MakeArt("puertaD", root, d1, -4, x + GATE / 2f + dw / 2f - 4f, cy, dh);
        }
    }

    /// <summary>Piso de piedra repetido (o color liso si falta la imagen) con un velo de color encima.</summary>
    void FloorArt(string name, float x, float y, float w, float h, Color plain, Color veil)
    {
        Sprite fs = SpriteFactory.LoadTiled("fort/suelo", 88f / 160f);
        if (fs != null)
        {
            SpriteFactory.MakeTiledRect(name, root, fs, -20, x, y, w, h);
            SpriteFactory.Make(name + "Velo", root, SpriteFactory.Square(), veil, -19, x, y, w, h);
        }
        else SpriteFactory.Make(name, root, SpriteFactory.Square(), plain, -20, x, y, w, h);
    }

    void BuildHeal(StructDef c)
    {
        SpriteFactory.Make("aura", root, SpriteFactory.Circle(), new Color(0.35f, 0.83f, 0.42f, 0.16f), -30, c.x, c.y, AURA * 2f, AURA * 2f);
        AddRect(c.x, c.y, c.w, c.h, 12f);
        Sprite hs = SpriteFactory.Load("entorno/salud", 0.5f, 0.5f);
        if (hs != null)
        {
            float hw = 136f, hh = hw * hs.rect.height / hs.rect.width;
            SpriteFactory.Make("sombraSalud", root, SpriteFactory.Circle(), new Color(0f, 0f, 0f, 0.24f), -8, c.x, c.y + hh * 0.26f, hw * 0.8f, hh * 0.24f);
            SpriteFactory.MakeArt("salud", root, hs, -6, c.x, c.y - 12f, hh);
            return;
        }
        SpriteFactory.Make("torreSombra", root, SpriteFactory.Square(), new Color(0.29f, 0.33f, 0.38f), -7, c.x, c.y, c.w + 5f, c.h + 5f);
        SpriteFactory.Make("torre", root, SpriteFactory.Square(), new Color(0.84f, 0.86f, 0.88f), -6, c.x, c.y, c.w, c.h);
        SpriteFactory.Make("cruzA", root, SpriteFactory.Square(), new Color(0.2f, 0.75f, 0.33f), -5, c.x, c.y, 8f, 28f);
        SpriteFactory.Make("cruzB", root, SpriteFactory.Square(), new Color(0.2f, 0.75f, 0.33f), -5, c.x, c.y, 28f, 8f);
    }

    void BuildOpen(StructDef c)
    {
        float ix = c.dir > 0 ? c.x - c.w / 2f + TH2 : c.x - c.w / 2f, iw = c.w - TH2;
        FloorArt("abiertaSuelo", ix + iw / 2f, c.y, iw, c.h - 2f * TH2, new Color(0.96f, 0.78f, 0.7f), new Color(1f, 0.54f, 0.24f, 0.28f));
        Wall(c.x - c.dir * (c.w / 2f - TH2 / 2f), c.y, TH2, c.h);
        Wall(c.x, c.y - c.h / 2f + TH2 / 2f, c.w, TH2);
        Wall(c.x, c.y + c.h / 2f - TH2 / 2f, c.w, TH2);
        TowerArt(c.x - c.dir * c.w / 2f, c.y - c.h / 2f, 42f); TowerArt(c.x - c.dir * c.w / 2f, c.y + c.h / 2f, 42f);
        SpriteFactory.Make("bandera", root, SpriteFactory.Square(), new Color(1f, 0.54f, 0.24f), -4, c.x - c.dir * 20f, c.y, 12f, 12f);
    }


    static readonly float[] TreeW = { 2.5f, 1.9f, 2.5f, 2.1f, 2.0f, 1.6f };
    static readonly float[] PWT = { 0.30f, 0.42f, 0.50f, 0.58f, 0.64f, 0.74f, 0.88f, 1.0f };
    static readonly float[] PWW = { 24f, 26f, 26f, 26f, 28f, 20f, 28f, 40f };

    /// <summary>Matas, flores, piedras y parches de tierra repartidos por el suelo (solo decoración).</summary>
    void BuildProps()
    {
        var sprites = new Sprite[8];
        bool any = false;
        for (int i = 0; i < 8; i++) { sprites[i] = SpriteFactory.Load("entorno/prop" + i, 0.5f, 0.5f); if (sprites[i] != null) any = true; }
        if (!any) return;
        var rnd = new System.Random(77123);
        for (int k = 0; k < 650; k++)
        {
            float x = (float)rnd.NextDouble() * W, y = (float)rnd.NextDouble() * H, f = (float)rnd.NextDouble(), v = 0.85f + (float)rnd.NextDouble() * 0.35f;
            int kd = 7;
            for (int i = 0; i < 8; i++) if (f < PWT[i]) { kd = i; break; }
            if (sprites[kd] == null) continue;
            float w = PWW[kd] * v, hh = w * sprites[kd].rect.height / sprites[kd].rect.width;
            SpriteFactory.MakeArt("detalle", root, sprites[kd], -60, x, y, hh);
        }
    }

    void BuildTrees()
    {
        var rnd = new System.Random(20241221);
        var trees = new List<Vector2>();
        int tries = 0;
        while (trees.Count < 230 && tries < 8000)
        {
            tries++;
            float x = 70f + (float)rnd.NextDouble() * (W - 140f), y = 70f + (float)rnd.NextDouble() * (H - 140f);
            bool bad = false;
            foreach (var s in Starts) if (Mathf.Sqrt((x - s.x) * (x - s.x) + (y - s.y) * (y - s.y)) < 230f) { bad = true; break; }
            if (bad) continue;
            foreach (var v in Villages) if (Mathf.Sqrt((x - v.x) * (x - v.x) + (y - v.y) * (y - v.y)) < 170f) { bad = true; break; }
            if (bad) continue;
            foreach (var c in Structures) if (Mathf.Abs(x - c.x) < c.w / 2f + 50f && Mathf.Abs(y - c.y) < c.h / 2f + 50f) { bad = true; break; }
            if (bad) continue;
            foreach (var t in trees) if (Mathf.Sqrt((x - t.x) * (x - t.x) + (y - t.y) * (y - t.y)) < 70f) { bad = true; break; }
            if (bad) continue;
            trees.Add(new Vector2(x, y));
            float cr = 30f + (float)rnd.NextDouble() * 10f;
            AddCircle(x, y, 11f);
            float q = (float)rnd.NextDouble();
            int kd = q < 0.30f ? 0 : q < 0.55f ? 1 : q < 0.70f ? 2 : q < 0.85f ? 3 : q < 0.95f ? 4 : 5;
            Sprite ts = SpriteFactory.Load("entorno/arbol" + kd, 0.5f, 0f);
            if (ts != null)
            {
                float tw = cr * TreeW[kd], th = tw * ts.rect.height / ts.rect.width;
                SpriteFactory.Make("sombraArbol", root, SpriteFactory.Circle(), new Color(0f, 0f, 0f, 0.2f), -52, x + 3f, y + 5f, 26f, 16f);
                SpriteFactory.MakeArt("arbol", root, ts, -50, x, y + 14f, th);
            }
            else
            {
                SpriteFactory.Make("copa", root, SpriteFactory.Circle(), new Color(0.16f, 0.50f, 0.22f), -50, x, y, cr * 2f, cr * 2f);
                SpriteFactory.Make("copaLuz", root, SpriteFactory.Circle(), new Color(0.25f, 0.62f, 0.30f), -49, x - cr * 0.2f, y - cr * 0.2f, cr * 1.2f, cr * 1.2f);
                SpriteFactory.Make("tronco", root, SpriteFactory.Circle(), new Color(0.36f, 0.24f, 0.12f), -48, x, y, 16f, 16f);
            }
        }
    }

    // ---------------- aldeas (dinámicas: se recrean en cada partida) ----------------
    public void ClearVillages(List<Village> villages)
    {
        foreach (var v in villages) foreach (var o in v.houses) Remove(o);
        if (villageRoot != null) Object.Destroy(villageRoot.gameObject);
        villageRoot = new GameObject("Aldeas").transform;
        villageRoot.SetParent(root, false);
    }

    public void BuildVillageView(Village v)
    {
        var tan = new Color(0.79f, 0.67f, 0.43f, 0.38f);
        v.tints.Add(SpriteFactory.Make("anillo", villageRoot, SpriteFactory.Circle(), tan, -40, v.x, v.y, 140f, 140f)); v.baseCols.Add(tan);
        Sprite vs = SpriteFactory.Load("entorno/aldea", 0.5f, 0.5f);
        if (vs != null)
        {
            v.art = true;
            float w = 150f, h = w * vs.rect.height / vs.rect.width;
            SpriteFactory.Make("sombraAldea", villageRoot, SpriteFactory.Circle(), new Color(0f, 0f, 0f, 0.22f), -16, v.x, v.y + h * 0.30f, w * 0.84f, h * 0.26f);
            SpriteFactory.MakeArt("aldea", villageRoot, vs, -15, v.x, v.y - 4f, h);
            var pole0 = new Color(0.23f, 0.16f, 0.09f); var flag0 = new Color(0.9f, 0.9f, 0.9f);
            v.tints.Add(SpriteFactory.Make("mastil", villageRoot, SpriteFactory.Square(), pole0, -13, v.x + 4f, v.y - 22f, 2.5f, 48f)); v.baseCols.Add(pole0);
            v.tints.Add(SpriteFactory.Make("bandera", villageRoot, SpriteFactory.Square(), flag0, -12, v.x + 15f, v.y - 34f, 22f, 12f)); v.baseCols.Add(flag0);
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                float hx = v.x + HouseOffsets[i, 0], hy = v.y + HouseOffsets[i, 1];
                var wall = new Color(0.92f, 0.85f, 0.67f); var roof = new Color(0.71f, 0.28f, 0.18f);
                v.tints.Add(SpriteFactory.Make("casa", villageRoot, SpriteFactory.Square(), wall, -15, hx, hy + 2f, 22f, 16f)); v.baseCols.Add(wall);
                v.tints.Add(SpriteFactory.Make("techo", villageRoot, SpriteFactory.Square(), roof, -14, hx, hy - 8f, 28f, 10f)); v.baseCols.Add(roof);
            }
            var pole = new Color(0.29f, 0.21f, 0.13f); var flag = new Color(0.83f, 0.83f, 0.83f);
            v.tints.Add(SpriteFactory.Make("mastil", villageRoot, SpriteFactory.Square(), pole, -13, v.x, v.y - 13f, 2f, 34f)); v.baseCols.Add(pole);
            v.tints.Add(SpriteFactory.Make("bandera", villageRoot, SpriteFactory.Square(), flag, -12, v.x + 8f, v.y - 25f, 16f, 10f)); v.baseCols.Add(flag);
        }
        v.barBg = SpriteFactory.Make("capFondo", villageRoot, SpriteFactory.SquareLeft(), new Color(0f, 0f, 0f, 0.6f), 70, v.x - 31f, v.y - 80f, 62f, 8f);
        v.barFill = SpriteFactory.Make("capBarra", villageRoot, SpriteFactory.SquareLeft(), Color.white, 71, v.x - 30f, v.y - 80f, 0f, 6f);
        v.barBg.enabled = false; v.barFill.enabled = false;
    }

    public void SetVillageGray(Village v)
    {
        if (v.art && v.owner >= 0)
        {
            Color tc = TeamColor[v.owner];
            v.tints[0].color = new Color(tc.r, tc.g, tc.b, 0.45f);   // anillo
            v.tints[2].color = tc;                                    // bandera
            v.grayShown = true;
            return;
        }
        for (int i = 0; i < v.tints.Count; i++)
        {
            var b = v.baseCols[i];
            float g = (b.r + b.g + b.b) / 3f * 0.9f + 0.15f;
            v.tints[i].color = new Color(g, g, g * 1.03f, b.a);
        }
        v.grayShown = true;
    }

    public void MakeVillageSolid(Village v)
    {
        for (int i = 0; i < 3; i++) v.houses.Add(AddRect(v.x + HouseOffsets[i, 0], v.y + HouseOffsets[i, 1] - 4f, 26f, 26f, 25f));
    }
}
