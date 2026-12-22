using System.Collections.Generic;
using UnityEngine;

/// <summary>Sprites y materiales generados por código: el proyecto no necesita ningún arte importado.</summary>
public static class SpriteFactory
{
    static Sprite circle, square, squareLeft;
    static Material mat;

    public static Sprite Circle()
    {
        if (circle != null) return circle;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        float c = (n - 1) * 0.5f, r = n * 0.5f - 1f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(r - d + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);   // 1 unidad de diámetro
        return circle;
    }

    static Texture2D WhiteTex()
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    public static Sprite Square()
    {
        if (square == null) square = Sprite.Create(WhiteTex(), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        return square;
    }

    /// <summary>Cuadrado con el pivote a la izquierda (para barras de vida).</summary>
    public static Sprite SquareLeft()
    {
        if (squareLeft == null) squareLeft = Sprite.Create(WhiteTex(), new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4);
        return squareLeft;
    }

    /// <summary>Material sin iluminación: funciona igual en el render integrado y en URP 2D.</summary>
    public static Material DefaultMat()
    {
        if (mat == null)
        {
            var sh = Shader.Find("Sprites/Default");
            if (sh != null) mat = new Material(sh);
            else
            {
                var go = new GameObject("tmp");
                var sr = go.AddComponent<SpriteRenderer>();
                mat = sr.sharedMaterial;
                Object.Destroy(go);
            }
        }
        return mat;
    }

    /// <summary>Crea un sprite. Posición y tamaño en unidades de simulación (y hacia abajo).</summary>
    public static SpriteRenderer Make(string name, Transform parent, Sprite sprite, Color color, int order, float x, float y, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x * GameConfig.S, -y * GameConfig.S, 0f);
        go.transform.localScale = new Vector3(w * GameConfig.S, h * GameConfig.S, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = DefaultMat();
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// <summary>Carga un PNG de Resources/IoMedieval y lo convierte en sprite de 1 unidad de alto.
    /// pivote (px, py) en fracción desde abajo-izquierda. Devuelve null si el archivo no existe.</summary>
    public static Sprite Load(string path, float px, float py)
    {
        string key = path + "|" + px + "|" + py;
        Sprite sp;
        if (cache.TryGetValue(key, out sp)) return sp;
        var tex = Resources.Load<Texture2D>("IoMedieval/" + path);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(px, py), tex.height);
        }
        cache[key] = sp;
        return sp;
    }


    /// <summary>Textura que se repite (pasto). tileSim = tamaño de una repetición en unidades de simulación.</summary>
    public static Sprite LoadTile(string path, float tileSim)
    {
        string key = "tile|" + path;
        Sprite sp;
        if (cache.TryGetValue(key, out sp)) return sp;
        var tex = Resources.Load<Texture2D>("IoMedieval/" + path);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            float ppu = tex.width / (tileSim * GameConfig.S);
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        }
        cache[key] = sp;
        return sp;
    }

    /// <summary>Textura que se repite con un tamaño fijo: simPerPx = unidades de simulación que mide cada píxel.</summary>
    public static Sprite LoadTiled(string path, float simPerPx)
    {
        string key = "tiled|" + path + "|" + simPerPx;
        Sprite sp;
        if (cache.TryGetValue(key, out sp)) return sp;
        var tex = Resources.Load<Texture2D>("IoMedieval/" + path);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f / (simPerPx * GameConfig.S), 0, SpriteMeshType.FullRect);
        }
        cache[key] = sp;
        return sp;
    }

    /// <summary>Rectángulo (en unidades de simulación) relleno repitiendo el sprite.</summary>
    public static SpriteRenderer MakeTiledRect(string name, Transform parent, Sprite sprite, int order, float x, float y, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x * GameConfig.S, -y * GameConfig.S, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = DefaultMat();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(w * GameConfig.S, h * GameConfig.S);
        sr.color = Color.white;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>Sprite cuya altura es hSim unidades de simulación. Posición en unidades de simulación (y hacia abajo).</summary>
    public static SpriteRenderer MakeArt(string name, Transform parent, Sprite sprite, int order, float x, float y, float hSim)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x * GameConfig.S, -y * GameConfig.S, 0f);
        float k = hSim * GameConfig.S;
        go.transform.localScale = new Vector3(k, k, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = DefaultMat();
        sr.color = Color.white;
        sr.sortingOrder = order;
        return sr;
    }
}
