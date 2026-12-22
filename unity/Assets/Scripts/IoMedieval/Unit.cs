using UnityEngine;
using static GameConfig;

/// <summary>Un soldado, comandante o defensor de aldea: datos de simulación + vista con arte (o círculos si falta el arte).</summary>
public class Unit
{
    // simulación
    public int id, team, kind, st, cls;          // kind: 0 soldado, 1 comandante, 2 defensor de aldea; cls: clase del comandante
    public float x, y, hp, maxhp, cd, sw, hit, face;
    public int slot, village = -1;
    public float hx, hy, dmg = 1f, cdmax = 0.7f, reach = ATK_R, aggro = AGGRO, am = 1f, dm = 1f;
    public bool outZone;
    // IA del comandante
    public float tx, ty, px, py, detour;
    public int dsign = 1;

    // vista
    public GameObject go;
    Transform tf, pivot, wpnTf, barRoot, root, shieldTf;
    SpriteRenderer body, barFill;
    Vector3 wpnBase, shieldBase;
    Color teamCol;
    float radius, halfH;
    bool art;                  // true = usa el sprite de una sola pieza (reserva)
    bool rig;                  // true = personaje articulado por piezas
    // --- personaje articulado
    RigChar rc; float rsc, rigH;
    string rigChar, wName, wDir, shName;
    bool handR; int wt; float wBa, wH, shH, shFx, shFy; Vector2 wPiv;
    Transform bodyT, jLegL, jLegR, jTor, jHead, jArmL, jArmR, jWpn, jShield;
    readonly System.Collections.Generic.List<SpriteRenderer> rend = new System.Collections.Generic.List<SpriteRenderer>();
    int wtype;                 // 0 espada, 1 lanza, 2 arco, 3 bastón
    float baseAng;
    bool faceRight = true;
    float walkPh, spd, lx, ly;
    bool seeded;

    public bool Alive { get { return hp > 0f; } }

    static readonly string[] TeamDir = { "azul", "rojo", "morado", "celeste", "neutro" };

    // ------------------------------------------------------------------ construcción
    public void BuildView(Transform parent)
    {
        radius = kind == 1 ? 10f : 6.5f;
        int order = kind == 2 ? 10 : (kind == 0 ? 20 : 30);
        teamCol = TeamColor[team];

        go = new GameObject(kind == 1 ? "Comandante" : (kind == 2 ? "Defensor" : "Soldado"));
        tf = go.transform;
        tf.SetParent(parent, false);
        pivot = new GameObject("pivot").transform;
        pivot.SetParent(tf, false);

        if (!BuildRig(order) && !BuildArt(order)) BuildCircles(order);
        lx = x; ly = y;
        Sync();
    }

    /// <summary>Define qué sprites usa cada tipo y dónde están las manos (en fracción de la imagen, desde arriba-izquierda).</summary>
    bool BuildArt(int order)
    {
        string dir = TeamDir[Mathf.Clamp(team, 0, 4)];
        string bodyName; float h;
        float wu, wv;                 // mano del arma
        string weapon = null, shield = null;
        string weaponDir = "armas/";
        float wh = 0f, sh = 0f, su = 0f, sv = 0f;
        Vector2 wpiv = new Vector2(0.5f, 0.2f);

        if (kind == 1)
        {
            if (cls == 0) { bodyName = "rey"; h = 42f; wu = 0.69f; wv = 0.53f; weapon = "espada_grande"; wh = 30f; wtype = 0; baseAng = -16f; }
            else if (cls == 1) { bodyName = "escudero"; h = 42f; wu = 0.81f; wv = 0.49f; weapon = "espada_corta"; wh = 22f; wtype = 0; baseAng = -12f; shield = "escudo_torre"; sh = 26f; su = 0.12f; sv = 0.58f; }
            else { bodyName = "sanadora"; h = 36f; wu = 0.20f; wv = 0.43f; weapon = "baston"; wh = 42f; wtype = 3; baseAng = 3f; wpiv = new Vector2(0.5f, 0.3f); }
        }
        else
        {
            int t = kind == 2 ? 0 : st;
            h = 30f;
            if (t == 1) { bodyName = "soldado"; wu = 0.71f; wv = 0.56f; weapon = "lanza"; wh = 48f; wtype = 1; baseAng = -4f; weaponDir = dir + "/"; wpiv = new Vector2(0.23f, 0.3f); }
            else if (t == 2) { bodyName = "arquero"; wu = 0.34f; wv = 0.40f; weapon = "arco"; wh = 25f; wtype = 2; baseAng = 0f; wpiv = new Vector2(0.85f, 0.5f); }
            else { bodyName = "soldado"; wu = 0.71f; wv = 0.56f; weapon = "espada_corta"; wh = 17f; wtype = 0; baseAng = -14f; shield = "escudo_redondo"; sh = 14f; su = 0.24f; sv = 0.57f; }
        }

        Sprite bs = SpriteFactory.Load(dir + "/" + bodyName, 0.5f, 0.5f);
        if (bs == null) return false;
        halfH = h / 2f;
        float w = h * bs.rect.width / bs.rect.height;

        root = new GameObject("arte").transform;
        root.SetParent(tf, false);

        // sombra en el suelo
        SpriteFactory.Make("sombra", tf, SpriteFactory.Circle(), new Color(0f, 0f, 0f, 0.28f), order - 1, 0f, halfH - 1f, w * 0.85f, h * 0.2f);
        body = SpriteFactory.MakeArt("cuerpo", root, bs, order, 0f, 0f, h);

        if (weapon != null)
        {
            string path = (weaponDir == "armas/" ? "armas/" : weaponDir) + weapon;
            Sprite ws = SpriteFactory.Load(path, wpiv.x, wpiv.y);
            if (ws != null)
            {
                var wr = SpriteFactory.MakeArt("arma", root, ws, order + 1, (wu - 0.5f) * w, (wv - 0.5f) * h, wh);
                wpnTf = wr.transform;
                wpnBase = wpnTf.localPosition;
            }
        }
        if (shield != null)
        {
            Sprite ss = SpriteFactory.Load(dir + "/" + shield, 0.5f, 0.5f);
            if (ss != null)
            {
                var sr = SpriteFactory.MakeArt("escudo", root, ss, order + 2, (su - 0.5f) * w, (sv - 0.5f) * h, sh);
                shieldTf = sr.transform;
                shieldBase = shieldTf.localPosition;
            }
        }
        art = true;
        return true;
    }


    // ------------------------------------------------------------------ personaje articulado
    Vector3 P2L(float[] p) { return new Vector3((p[0] - rc.W / 2f) * rsc * S, -(p[1] - rc.H / 2f) * rsc * S, 0f); }
    Vector3 P2L(float x, float yy) { return new Vector3((x - rc.W / 2f) * rsc * S, -(yy - rc.H / 2f) * rsc * S, 0f); }

    Transform Joint(string part, float[] pv, int order, string dir)
    {
        var p = rc.Part(part);
        if (p == null) return null;
        Sprite sp = SpriteFactory.Load(dir + "/rig/" + rigChar + "_" + part, (pv[0] - p.x) / p.w, 1f - (pv[1] - p.y) / p.h);
        if (sp == null) return null;
        var j = new GameObject(part).transform;
        j.SetParent(bodyT, false);
        j.localPosition = P2L(pv);
        rend.Add(SpriteFactory.MakeArt("img", j, sp, order, 0f, 0f, p.h * rsc));
        return j;
    }

    bool BuildRig(int order)
    {
        string dir = TeamDir[Mathf.Clamp(team, 0, 4)];
        wDir = "armas/"; shName = null; shH = 0f; wPiv = new Vector2(0.5f, 0.2f);
        if (kind == 1)
        {
            if (cls == 0) { rigChar = "rey"; rigH = 42f; handR = true; wName = "espada_grande"; wH = 30f; wt = 0; wBa = -16f; }
            else if (cls == 1) { rigChar = "escudero"; rigH = 42f; handR = true; wName = "espada_corta"; wH = 22f; wt = 0; wBa = -12f; shName = "escudo_torre"; shH = 26f; shFx = 0.12f; shFy = 0.58f; }
            else { rigChar = "sanadora"; rigH = 36f; handR = false; wName = "baston"; wH = 42f; wt = 3; wBa = 3f; wPiv = new Vector2(0.5f, 0.3f); }
        }
        else
        {
            int t = kind == 2 ? 0 : st;
            rigH = 30f;
            if (t == 1) { rigChar = "soldado"; handR = true; wName = "lanza"; wH = 48f; wt = 1; wBa = -4f; wDir = dir + "/"; wPiv = new Vector2(0.23f, 0.3f); }
            else if (t == 2) { rigChar = "arquero"; handR = false; wName = "arco"; wH = 25f; wt = 2; wBa = 0f; wPiv = new Vector2(0.85f, 0.5f); }
            else { rigChar = "soldado"; handR = true; wName = "espada_corta"; wH = 17f; wt = 0; wBa = -14f; shName = "escudo_redondo"; shH = 14f; shFx = 0.24f; shFy = 0.57f; }
        }
        rc = RigData.Get(rigChar);
        if (rc == null || rc.Part("torso") == null) return false;
        if (Resources.Load<Texture2D>("IoMedieval/" + dir + "/rig/" + rigChar + "_torso") == null) return false;

        rsc = rigH / rc.H;
        halfH = rigH / 2f;
        float w = rigH * rc.W / rc.H;
        root = new GameObject("arte").transform;
        root.SetParent(tf, false);
        SpriteFactory.Make("sombra", tf, SpriteFactory.Circle(), new Color(0f, 0f, 0f, 0.28f), order - 1, 0f, halfH - 1f, w * 0.85f, rigH * 0.2f);
        bodyT = new GameObject("cuerpo").transform;
        bodyT.SetParent(root, false);

        float[] hipM = { (rc.hipL[0] + rc.hipR[0]) / 2f, (rc.hipL[1] + rc.hipR[1]) / 2f };
        jLegL = Joint("legL", rc.hipL, order, dir);
        jLegR = Joint("legR", rc.hipR, order, dir);
        jTor = Joint("torso", hipM, order + 1, dir);
        jHead = Joint("head", rc.neck, order + 2, dir);
        jArmL = Joint("armL", rc.shL, order + 3, dir);
        jArmR = Joint("armR", rc.shR, order + 5, dir);

        if (shName != null)
        {
            Sprite ss = SpriteFactory.Load(dir + "/" + shName, 0.5f, 0.5f);
            if (ss != null)
            {
                jShield = new GameObject("escudo").transform; jShield.SetParent(bodyT, false);
                rend.Add(SpriteFactory.MakeArt("img", jShield, ss, order + 4, 0f, 0f, shH));
            }
        }
        Sprite ws = SpriteFactory.Load(wDir + wName, wPiv.x, wPiv.y);
        if (ws != null)
        {
            jWpn = new GameObject("arma").transform; jWpn.SetParent(bodyT, false);
            rend.Add(SpriteFactory.MakeArt("img", jWpn, ws, order + 6, 0f, 0f, wH));
        }
        rig = true;
        return true;
    }

    static float Ease(float p) { return p * p * (3f - 2f * p); }
    static Vector2 RotAround(float[] sh, float[] fist, float ang)
    {
        float vx = fist[0] - sh[0], vy = fist[1] - sh[1], ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
        return new Vector2(sh[0] + vx * ca - vy * sa, sh[1] + vx * sa + vy * ca);
    }
    static Quaternion Z(float rad) { return Quaternion.Euler(0f, 0f, -rad * Mathf.Rad2Deg); }

    void SyncRig()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        if (!seeded) { lx = x; ly = y; seeded = true; }
        float dist = Mathf.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly));
        lx = x; ly = y;
        spd = Mathf.Lerp(spd, Mathf.Min(dist / dt, 120f), 0.25f);
        float mv = Mathf.Clamp01(spd / 40f);
        walkPh += dist * 0.2f;
        float sn = Mathf.Sin(walkPh) * mv;

        float c = Mathf.Cos(face);
        if (c > 0.25f) faceRight = true; else if (c < -0.25f) faceRight = false;
        root.localScale = new Vector3(faceRight ? 1f : -1f, 1f, 1f);

        float h = rigH;
        float bob = Mathf.Abs(Mathf.Sin(walkPh)) * 0.04f * h * mv;
        float br2 = Mathf.Sin(Time.time * 2.4f + id) * 0.006f * h;
        float p = sw > 0f ? 1f - sw / 0.22f : -1f;
        float pk = p >= 0f ? Mathf.Sin(p * Mathf.PI) : 0f;

        float legL = sn * 0.5f, legR = -sn * 0.5f;
        float liftL = -Mathf.Max(0f, sn) * 0.05f * h, liftR = -Mathf.Max(0f, -sn) * 0.05f * h;
        float tor = sn * 0.03f + 0.04f * pk, head = -sn * 0.03f - 0.05f * pk;
        float armL = -sn * 0.5f, armR = sn * 0.5f;
        float wang = wBa + Mathf.Sin(walkPh + 1f) * 2f * mv;
        if (mv < 0.05f) { armL = Mathf.Sin(Time.time * 2.2f + id) * 0.03f; armR = -armL; }

        float[] shd = handR ? rc.shR : rc.shL, fist = handR ? rc.fistR : rc.fistL;
        if (p >= 0f)
        {
            float H0 = rc.H, tx = 0f, ty = 0f;
            if (wt == 0)
            {
                float a1 = p < 0.4f ? Ease(p / 0.4f) : 1f, a2 = p < 0.4f ? 0f : Ease((p - 0.4f) / 0.6f);
                tx = H0 * (0.02f * a1 + 0.16f * a2); ty = H0 * (-0.40f * a1 + 0.38f * a2);
                wang = Mathf.Lerp(60f, -115f, Ease(p));
            }
            else if (wt == 1) { tx = H0 * 0.10f * pk; ty = -H0 * 0.06f * pk; wang = Mathf.Lerp(wBa, -82f, pk); }
            else if (wt == 2) { tx = H0 * 0.08f * pk; ty = -H0 * 0.04f * pk; wang = wBa - 7f * pk; armR = -0.35f * pk; }
            else { ty = -H0 * 0.16f * pk; wang = wBa + 10f * pk; }
            float bas = Mathf.Atan2(fist[1] - shd[1], fist[0] - shd[0]);
            float tgt = Mathf.Atan2(fist[1] + ty - shd[1], fist[0] + tx - shd[0]);
            if (handR) armR = tgt - bas; else armL = tgt - bas;
        }

        bodyT.localPosition = new Vector3(0f, bob * S, 0f);
        if (jLegL != null) { jLegL.localPosition = P2L(rc.hipL) + new Vector3(0f, -liftL * S, 0f); jLegL.localRotation = Z(legL); }
        if (jLegR != null) { jLegR.localPosition = P2L(rc.hipR) + new Vector3(0f, -liftR * S, 0f); jLegR.localRotation = Z(legR); }
        if (jTor != null) jTor.localRotation = Z(tor);
        if (jHead != null) { jHead.localPosition = P2L(rc.neck) + new Vector3(0.01f * h * pk * S, -br2 * S, 0f); jHead.localRotation = Z(head); }
        if (jArmL != null) jArmL.localRotation = Z(armL);
        if (jArmR != null) jArmR.localRotation = Z(armR);

        Vector2 hand = RotAround(shd, fist, handR ? armR : armL);
        if (jWpn != null) { jWpn.localPosition = P2L(hand.x, hand.y); jWpn.localRotation = Quaternion.Euler(0f, 0f, wang); }
        if (jShield != null)
        {
            Vector2 hl = RotAround(rc.shL, rc.fistL, armL);
            jShield.localPosition = P2L(hl.x + shFx * rc.W - rc.fistL[0], hl.y + shFy * rc.H - rc.fistL[1]);
            jShield.localRotation = Z(armL * 0.3f);
        }
        Color col = hit > 0f ? new Color(1f, 0.55f, 0.55f) : Color.white;
        for (int i = 0; i < rend.Count; i++) rend[i].color = col;
    }

    /// <summary>Vista de reserva (círculos) por si faltan los PNG en Resources.</summary>
    void BuildCircles(int order)
    {
        float r = radius * 1.12f;
        halfH = radius;
        body = SpriteFactory.Make("cuerpo", tf, SpriteFactory.Circle(), teamCol, order, 0, 0, r * 2.1f, r * 2.1f);
        Color metal = kind == 2 ? new Color(0.71f, 0.60f, 0.45f) : (kind == 0 && st == 2 ? new Color(0.35f, 0.65f, 0.35f) : new Color(0.79f, 0.82f, 0.85f));
        if (kind == 1) SpriteFactory.Make("corona", pivot, SpriteFactory.Circle(), new Color(1f, 0.82f, 0.24f), order + 1, r * 0.1f, 0, r * 2f, r * 2f);
        SpriteFactory.Make("casco", pivot, SpriteFactory.Circle(), metal, order + 2, r * 0.2f, 0, r * 1.5f, r * 1.5f);
        SpriteFactory.Make("cara", pivot, SpriteFactory.Circle(), new Color(0.94f, 0.78f, 0.62f), order + 3, r * 0.75f, 0, r * 0.65f, r * 0.65f);
        SpriteFactory.Make("ojoA", pivot, SpriteFactory.Circle(), new Color(0.1f, 0.1f, 0.1f), order + 4, r * 0.95f, r * 0.17f, r * 0.17f, r * 0.17f);
        SpriteFactory.Make("ojoB", pivot, SpriteFactory.Circle(), new Color(0.1f, 0.1f, 0.1f), order + 4, r * 0.95f, -r * 0.17f, r * 0.17f, r * 0.17f);
        SpriteRenderer w;
        if (kind == 0 && st == 1) w = SpriteFactory.Make("lanza", pivot, SpriteFactory.Square(), new Color(0.54f, 0.35f, 0.17f), order - 1, r + 9f, 0, 20f, 1.8f);
        else if (kind == 0 && st == 2) w = SpriteFactory.Make("arco", pivot, SpriteFactory.Square(), new Color(0.48f, 0.29f, 0.12f), order - 1, r + 2f, 0, 1.8f, 12f);
        else w = SpriteFactory.Make("espada", pivot, SpriteFactory.Square(), kind == 2 ? new Color(0.8f, 0.76f, 0.63f) : new Color(0.93f, 0.95f, 0.97f), order - 1, r + (kind == 1 ? 7f : 5f), 0, kind == 1 ? 14f : 10f, kind == 1 ? 2.8f : 2f);
        wpnTf = w.transform;
        wpnBase = wpnTf.localPosition;
    }

    void EnsureBar()
    {
        if (barRoot != null) return;
        barRoot = new GameObject("barra").transform;
        barRoot.SetParent(tf, false);
        float bw = kind == 1 ? 34f : 14f;
        float yOff = halfH + (kind == 1 ? 8f : 5f);
        var bg = SpriteFactory.Make("fondo", barRoot, SpriteFactory.SquareLeft(), new Color(0f, 0f, 0f, 0.6f), 60, -bw / 2f - 1f, -yOff, bw + 2f, 5f);
        barFill = SpriteFactory.Make("vida", barRoot, SpriteFactory.SquareLeft(), kind == 1 ? teamCol : new Color(0.42f, 0.83f, 0.42f), 61, -bw / 2f, -yOff, bw, 3f);
        barFill.transform.localScale = new Vector3(bw * S, 3f * S, 1f);
        barFill.gameObject.name = "vida";
        bg.gameObject.name = "fondo";
    }

    // ------------------------------------------------------------------ cada cuadro
    public void Sync()
    {
        if (go == null) return;
        tf.position = new Vector3(x * S, -y * S, 0f);
        if (rig) SyncRig(); else if (art) SyncArt(); else SyncCircles();

        if (kind == 1 || hp < maxhp)
        {
            EnsureBar();
            float bw = kind == 1 ? 34f : 14f;
            barRoot.gameObject.SetActive(hp > 0f);
            barFill.transform.localScale = new Vector3(bw * S * Mathf.Clamp01(hp / maxhp), 3f * S, 1f);
        }
    }

    void SyncCircles()
    {
        pivot.localRotation = Quaternion.Euler(0f, 0f, -face * Mathf.Rad2Deg);
        body.color = hit > 0f ? Color.white : teamCol;
        float ext = sw > 0f ? (sw / 0.22f) * 3f * S : 0f;
        wpnTf.localPosition = wpnBase + new Vector3(ext, 0f, 0f);
    }

    void SyncArt()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        if (!seeded) { lx = x; ly = y; seeded = true; }
        float dist = Mathf.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly));
        lx = x; ly = y;
        spd = Mathf.Lerp(spd, Mathf.Min(dist / dt, 120f), 0.25f);
        float mv = Mathf.Clamp01(spd / 40f);
        walkPh += dist * 0.5f;

        // mirar a izquierda o derecha (con margen para que no parpadee)
        float c = Mathf.Cos(face);
        if (c > 0.25f) faceRight = true; else if (c < -0.25f) faceRight = false;
        float sgn = faceRight ? 1f : -1f;
        root.localScale = new Vector3(sgn, 1f, 1f);

        // paso: rebote, inclinación y respiración
        float bob = Mathf.Abs(Mathf.Sin(walkPh)) * 1.7f * mv;
        float breathe = 1f + 0.012f * Mathf.Sin(Time.time * 3f + id);
        root.localPosition = new Vector3(0f, bob * S, 0f);
        root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walkPh) * 4.5f * mv * -sgn);
        body.transform.localScale = new Vector3(body.transform.localScale.x, Mathf.Abs(body.transform.localScale.x) * breathe, 1f);
        body.color = hit > 0f ? new Color(1f, 0.55f, 0.55f) : Color.white;

        // ataque
        float p = sw > 0f ? 1f - sw / 0.22f : -1f;
        float ang = baseAng + Mathf.Sin(walkPh + 1f) * 3f * mv;
        Vector3 off = Vector3.zero;
        if (p >= 0f)
        {
            float pk = Mathf.Sin(p * Mathf.PI);
            if (wtype == 0) ang = Mathf.Lerp(60f, -115f, p * p * (3f - 2f * p));
            else if (wtype == 1) { ang = Mathf.Lerp(baseAng, -82f, pk); off = new Vector3(9f * S * pk, 0f, 0f); }
            else if (wtype == 2) { ang = baseAng - 7f * pk; off = new Vector3(-2f * S * pk, 0f, 0f); }
            else { ang = baseAng + 10f * pk; off = new Vector3(0f, 5f * S * pk, 0f); }
        }
        if (wpnTf != null)
        {
            wpnTf.localPosition = wpnBase + off;
            wpnTf.localRotation = Quaternion.Euler(0f, 0f, ang);
        }
        if (shieldTf != null)
            shieldTf.localPosition = shieldBase + new Vector3(p >= 0f ? 2f * S * Mathf.Sin(p * Mathf.PI) : 0f, 0f, 0f);
    }

    public void Kill()
    {
        if (go != null) Object.Destroy(go);
        go = null;
    }
}
