using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GameConfig;

/// <summary>Joystick flotante: aparece donde tocas y se mueve con el dedo.</summary>
public class JoystickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform area, baseRT, knobRT;
    public Canvas canvas;
    public Vector2 Dir;
    bool active;
    Vector2 basePos;

    float Radius { get { return 62f * (canvas != null ? canvas.scaleFactor : 1f); } }

    public void OnPointerDown(PointerEventData e)
    {
        active = true;
        basePos = e.position;
        baseRT.gameObject.SetActive(true);
        knobRT.gameObject.SetActive(true);
        Place(e.position);
    }

    public void OnDrag(PointerEventData e)
    {
        if (!active) return;
        Vector2 d = e.position - basePos;
        float lim = Radius * 1.4f;
        if (d.magnitude > lim) { basePos = e.position - d.normalized * lim; d = e.position - basePos; }
        float m = d.magnitude;
        Dir = m > Radius * 0.12f ? Vector2.ClampMagnitude(d / Radius, 1f) : Vector2.zero;
        Place(e.position);
    }

    public void OnPointerUp(PointerEventData e)
    {
        active = false;
        Dir = Vector2.zero;
        baseRT.gameObject.SetActive(false);
        knobRT.gameObject.SetActive(false);
    }

    void Place(Vector2 knobScreen)
    {
        Vector2 lp;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, basePos, null, out lp);
        baseRT.anchoredPosition = lp;
        Vector2 d = Vector2.ClampMagnitude(knobScreen - basePos, Radius);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, basePos + d, null, out lp);
        knobRT.anchoredPosition = lp;
    }

    void OnDisable() { active = false; Dir = Vector2.zero; }
}

/// <summary>Menú, HUD táctil, botón de habilidad y pantalla final, todo creado por código con uGUI.</summary>
public class GameUI : MonoBehaviour
{
    BattleManager bm;
    Font font;
    Canvas canvas;
    RectTransform canvasRT;
    GameObject menuGO, endGO, hudGO;
    Text teamsTxt, zoneTxt, toastTxt, fpsTxt, abTxt, endTitle, endBody, devRev, devMax;
    Image abFill, abBase;
    JoystickPad pad;
    int selMode = 2, selClass = 0;
    readonly Image[] modeImgs = new Image[2], classImgs = new Image[3];
    float fps = 60f, hudT;
    int lastClassShown = -1;

    public void Init(BattleManager b)
    {
        bm = b;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
        var cg = new GameObject("Canvas");
        cg.transform.SetParent(transform, false);
        canvas = cg.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cg.AddComponent<CanvasScaler>();
        scaler = sc;
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(540f, 960f);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight = 0.5f;
        cg.AddComponent<GraphicRaycaster>();
        canvasRT = cg.GetComponent<RectTransform>();

        BuildPad();
        BuildHud();
        Minimap.Create(hudGO.transform, bm);
        GameAudio.Create(transform, bm);
        BuildMenu();
        BuildEnd();
        bm.OnGameOver = OnOver;
        RefreshSelection();
    }

    // ------------------------------------------------------------------ utilidades de UI
    RectTransform NewRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    RectTransform Stretch(string name, Transform parent)
    {
        var rt = NewRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    Text NewText(Transform parent, string name, string s, int size, TextAnchor al, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sz)
    {
        var rt = NewRect(name, parent, aMin, aMax, pivot, pos, sz);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font; t.text = s; t.fontSize = size; t.alignment = al; t.color = Color.white;
        t.supportRichText = true; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        var ol = rt.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.75f); ol.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    Image NewButton(Transform parent, string label, Vector2 pos, Vector2 size, int fs, Color bg, UnityEngine.Events.UnityAction act)
    {
        var rt = NewRect("btn_" + label, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = bg;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(act);
        var t = NewText(rt, "texto", label, fs, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        t.rectTransform.offsetMin = new Vector2(4f, 2f); t.rectTransform.offsetMax = new Vector2(-4f, -2f);
        t.color = Color.white;
        return img;
    }

    // ------------------------------------------------------------------ construcción
    void BuildPad()
    {
        var area = Stretch("Joystick", canvasRT);
        var img = area.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        var baseRT = NewRect("base", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
        var bi = baseRT.gameObject.AddComponent<Image>(); bi.sprite = SpriteFactory.Circle(); bi.color = new Color(1f, 1f, 1f, 0.14f); bi.raycastTarget = false;
        var knobRT = NewRect("knob", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        var ki = knobRT.gameObject.AddComponent<Image>(); ki.sprite = SpriteFactory.Circle(); ki.color = new Color(1f, 1f, 1f, 0.45f); ki.raycastTarget = false;
        baseRT.gameObject.SetActive(false); knobRT.gameObject.SetActive(false);
        pad = area.gameObject.AddComponent<JoystickPad>();
        pad.area = area; pad.baseRT = baseRT; pad.knobRT = knobRT; pad.canvas = canvas;
    }

    void BuildHud()
    {
        var hud = Stretch("HUD", canvasRT);
        hudGO = hud.gameObject;
        zoneTxt = NewText(hud, "zona", "", 26, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(420f, 40f));
        teamsTxt = NewText(hud, "equipos", "", 26, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -60f), new Vector2(260f, 170f));
        toastTxt = NewText(hud, "aviso", "", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 80f));
        toastTxt.color = new Color(1f, 0.89f, 0.48f);
        fpsTxt = NewText(hud, "fps", "", 18, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 12f), new Vector2(300f, 30f));

        // botón de habilidad (abajo a la derecha)
        var abRT = NewRect("habilidad", hud, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 150f), new Vector2(150f, 150f));
        abBase = abRT.gameObject.AddComponent<Image>(); abBase.sprite = SpriteFactory.Circle(); abBase.color = CkColor[0];
        var btn = abRT.gameObject.AddComponent<Button>(); btn.targetGraphic = abBase;
        btn.onClick.AddListener(delegate { bm.UseAbility(0); });
        var fillRT = Stretch("recarga", abRT);
        abFill = fillRT.gameObject.AddComponent<Image>(); abFill.sprite = SpriteFactory.Circle();
        abFill.type = Image.Type.Filled; abFill.fillMethod = Image.FillMethod.Radial360; abFill.fillOrigin = 2; abFill.fillClockwise = true;
        abFill.color = new Color(0.08f, 0.08f, 0.08f, 0.72f); abFill.raycastTarget = false; abFill.fillAmount = 0f;
        abTxt = NewText(abRT, "texto", "", 22, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        abTxt.rectTransform.offsetMin = new Vector2(6f, 6f); abTxt.rectTransform.offsetMax = new Vector2(-6f, -6f);

        // botones de prueba (abajo al centro)
        var dc = new Color(0.06f, 0.1f, 0.07f, 0.75f);
        NewButton(hud, "Estrés", new Vector2(-150f, -430f), new Vector2(120f, 46f), 18, dc, delegate { bm.Stress(); });
        devRev = null; devMax = null;
        var ir = NewButton(hud, "Revivir", new Vector2(-10f, -430f), new Vector2(150f, 46f), 16, dc, delegate { bm.CycleRevive(); });
        devRev = ir.GetComponentInChildren<Text>();
        var im = NewButton(hud, "Tope", new Vector2(140f, -430f), new Vector2(120f, 46f), 18, dc, delegate { bm.ToggleMax(); });
        devMax = im.GetComponentInChildren<Text>();
    }

    void BuildMenu()
    {
        var m = Stretch("Menu", canvasRT);
        menuGO = m.gameObject;
        var bg = menuGO.AddComponent<Image>(); bg.color = new Color(0.04f, 0.1f, 0.06f, 0.78f);
        NewText(m, "titulo", "iO medieval", 58, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(500f, 80f));
        NewText(m, "sub", "VERSIÓN UNITY · PRUEBA DE JUGABILIDAD", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 280f), new Vector2(500f, 30f));
        NewText(m, "ayuda", "Arrastra el dedo para mover a tu comandante azul. Tus soldados lo siguen y pelean solos. Captura aldeas, usa las torres verdes para curar, las estructuras naranjas para pegar más fuerte y el fuerte central para recibir menos daño. Gana el último comandante en pie.", 20, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 175f), new Vector2(470f, 150f));

        modeImgs[0] = NewButton(m, "1 contra 1\n<size=16>Tú contra 1 IA</size>", new Vector2(-125f, 70f), new Vector2(235f, 86f), 24, Color.gray, delegate { selMode = 2; RefreshSelection(); });
        modeImgs[1] = NewButton(m, "4 jugadores\n<size=16>Tú contra 3 IA</size>", new Vector2(125f, 70f), new Vector2(235f, 86f), 24, Color.gray, delegate { selMode = 4; RefreshSelection(); });
        for (int k = 0; k < 3; k++)
        {
            int kk = k;
            classImgs[k] = NewButton(m, CkName[k] + "\n<size=15>" + CkSkill[k] + ": " + CkDesc[k] + "</size>", new Vector2(-175f + 175f * k, -50f), new Vector2(168f, 120f), 22, Color.gray, delegate { selClass = kk; RefreshSelection(); });
        }
        NewButton(m, "Jugar", new Vector2(0f, -200f), new Vector2(280f, 96f), 38, new Color(1f, 0.79f, 0.24f), delegate { bm.StartGame(selMode, selClass); menuGO.SetActive(false); endGO.SetActive(false); });
        var pt = menuGO.transform.Find("btn_Jugar/texto").GetComponent<Text>(); pt.color = new Color(0.17f, 0.1f, 0f);
        NewText(m, "teclas", "En computadora: WASD o flechas para moverte, espacio o E para la habilidad.", 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(480f, 50f));
    }

    void BuildEnd()
    {
        var e = Stretch("Fin", canvasRT);
        endGO = e.gameObject;
        var bg = endGO.AddComponent<Image>(); bg.color = new Color(0.04f, 0.1f, 0.06f, 0.7f);
        endTitle = NewText(e, "titulo", "", 56, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(500f, 80f));
        endBody = NewText(e, "texto", "", 22, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(470f, 140f));
        NewButton(e, "Jugar otra vez", new Vector2(0f, -90f), new Vector2(320f, 84f), 30, new Color(1f, 0.79f, 0.24f), delegate { bm.StartGame(selMode, selClass); endGO.SetActive(false); });
        endGO.transform.Find("btn_Jugar otra vez/texto").GetComponent<Text>().color = new Color(0.17f, 0.1f, 0f);
        NewButton(e, "Menú", new Vector2(0f, -190f), new Vector2(220f, 66f), 26, new Color(0.35f, 0.42f, 0.38f), delegate { bm.BackToMenu(); endGO.SetActive(false); menuGO.SetActive(true); });
        endGO.SetActive(false);
    }

    void RefreshSelection()
    {
        var on = new Color(1f, 0.79f, 0.24f, 0.55f); var off = new Color(0.1f, 0.16f, 0.12f, 0.85f);
        modeImgs[0].color = selMode == 2 ? on : off;
        modeImgs[1].color = selMode == 4 ? on : off;
        for (int k = 0; k < 3; k++) classImgs[k].color = selClass == k ? on : off;
    }

    void OnOver(bool win, int rank)
    {
        int s = Mathf.RoundToInt(bm.T), nt = bm.NT;
        string lead;
        if (nt == 2) lead = win ? "Eliminaste al comandante enemigo. " : "Tu comandante cayó. ";
        else lead = win ? "¡Eliminaste a los " + (nt - 1) + " comandantes rivales! " : "Tu comandante cayó y quedaste en el puesto " + rank + " de " + nt + ". ";
        endTitle.text = win ? "¡Victoria!" : (nt == 2 ? "Derrota" : "Puesto " + rank + " de " + nt);
        endBody.text = lead + "Duró " + (s / 60) + ":" + (s % 60).ToString("00") + " · máx. " + bm.StatPeak + " soldados · " + bm.StatCaps + " de " + bm.VillageList.Count + " aldeas capturadas.";
        endGO.SetActive(true);
    }

    // ------------------------------------------------------------------ cada cuadro
    Vector2 ReadKeys()
    {
        float x = 0f, y = 0f;
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        }
#else
        x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
#endif
        var v = new Vector2(x, y);
        return v.sqrMagnitude > 1f ? v.normalized : v;
    }

    bool AbilityKey()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E);
#endif
    }

    CanvasScaler scaler;

    void Update()
    {
        if (scaler != null) scaler.matchWidthOrHeight = Screen.width > Screen.height ? 1f : 0f;
        if (bm == null) return;
        bool play = bm.State == BattleManager.GameState.Play;
        hudGO.SetActive(bm.State != BattleManager.GameState.Menu);
        if (play)
        {
            Vector2 k = ReadKeys();
            bm.InputDir = pad.Dir.sqrMagnitude > 0.0001f ? pad.Dir : k;
            if (AbilityKey()) bm.UseAbility(0);
        }
        else bm.InputDir = Vector2.zero;

        float dt = Time.unscaledDeltaTime;
        if (dt > 0f) fps = Mathf.Lerp(fps, 1f / dt, 0.05f);

        hudT -= dt;
        if (hudT > 0f) return;
        hudT = 0.12f;
        if (bm.State == BattleManager.GameState.Menu) return;

        // equipos
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < bm.NT; i++)
        {
            string col = ColorUtility.ToHtmlStringRGB(bm.Elim[i] ? new Color(0.5f, 0.5f, 0.5f) : TeamColor[i]);
            string name = bm.NT == 2 && i == 1 ? "Enemigo" : TeamName[i];
            string val = bm.Elim[i] ? "✕" : (bm.NT == 2 ? bm.Cnt[i] + "/" + bm.MaxTroops : bm.Cnt[i].ToString());
            sb.Append("<color=#").Append(col).Append(">●</color> ").Append(name).Append("  ").Append(val).Append('\n');
        }
        teamsTxt.text = sb.ToString();
        zoneTxt.text = bm.ZoneText();
        toastTxt.text = bm.ToastT > 0f ? bm.ToastMsg : "";
        fpsTxt.text = "FPS " + Mathf.RoundToInt(fps) + "  ·  " + bm.Units.Count + " unid.";
        fpsTxt.color = fps < 30f ? new Color(1f, 0.54f, 0.5f) : new Color(0.91f, 0.96f, 0.91f);
        devRev.text = new[] { "Revivir: tras batalla", "Revivir: 1 cada 5 s", "Revivir: no" }[bm.ReviveMode];
        devMax.text = "Tope: " + bm.MaxTroops;

        // habilidad
        int kd = bm.ClassOf[0];
        float cd = bm.AbCd[0];
        abBase.color = CkColor[kd];
        abFill.fillAmount = Mathf.Clamp01(cd / CkCd[kd]);
        abTxt.text = CkSkill[kd] + "\n" + (cd > 0f ? Mathf.CeilToInt(cd) + " s" : "¡Lista!");
    }
}
