using UnityEngine;

/// <summary>
/// Todos los números del diseño en un solo lugar. Las unidades de simulación son las mismas
/// del prototipo web (mapa de 2400 x 2400, y hacia abajo). Se convierten a unidades de Unity
/// con GameConfig.S solo al dibujar.
/// </summary>
public static class GameConfig
{
    public const float W = 2400f, H = 2400f, ZC = 1200f;
    public const float SPEED = 140f, CELL = 64f;
    public const int GW = 38;                       // ceil(2400 / 64)
    public const float CAP_T = 3.5f;                // segundos para capturar una aldea
    public const float LEASH = 240f, ATK_R = 15f, AGGRO = 95f;
    public const float AURA = 100f;                 // radio de las torres curativas
    public const float TH = 26f, GATE = 60f, TH2 = 18f;
    public const float S = 1f / 50f;                // simulación -> unidades de Unity
    public const float TAU = Mathf.PI * 2f;
    public const int NEU = 4;                       // equipo neutral (defensores de aldeas)

    // Soldados: 0 espada, 1 lanza, 2 arco.
    // Escala interna: 3 de vida = 100 de vida del documento (espada 100/12/1.0, lanza 120/14/1.2, arco 60/10/1.5).
    public static readonly string[] StName = { "Espada", "Lanza", "Arco" };
    public static readonly float[] StHp = { 3f, 3.6f, 1.8f };
    public static readonly float[] StDmg = { 1f, 1.17f, 0.83f };
    public static readonly float[] StCd = { 1.0f, 1.2f, 1.5f };
    public static readonly float[] StReach = { 15f, 27f, 115f };
    public static readonly float[] StAggro = { 95f, 105f, 135f };

    // Comandantes
    public static readonly string[] CkName = { "Rey guerrero", "Escudero", "Sanadora" };
    public static readonly string[] CkSkill = { "Grito de guerra", "Muralla", "Bendición" };
    public static readonly string[] CkDesc = { "+50% de daño", "Recibe la mitad de daño", "Cura al ejército" };
    public static readonly float[] CkCd = { 18f, 18f, 20f };
    public static readonly float[] CkDur = { 6f, 6f, 1.2f };
    public static readonly Color[] CkColor = { C(255, 179, 71), C(127, 196, 255), C(123, 224, 138) };
    public const float CmdHp1v1 = 30f, CmdHp4p = 60f;

    // Equipos
    public static readonly string[] TeamName = { "Tú", "Rojo", "Morado", "Celeste" };
    public static readonly Color[] TeamColor =
    {
        C(47, 125, 225), C(224, 68, 62), C(138, 79, 208), C(18, 181, 203), C(184, 138, 74)
    };
    public static readonly Vector2[] Starts =
    {
        new Vector2(380f, 1850f), new Vector2(2020f, 550f), new Vector2(380f, 550f), new Vector2(2020f, 1850f)
    };

    // Zona: { inicio, duración del cierre, radio final }. Radio inicial 1700.
    // Fase 1: 1:30 tranquilo. Fases 2 y 3: cierre rápido y círculo final de muerte súbita.
    public static readonly float[,] Phases = { { 90f, 40f, 900f }, { 170f, 40f, 420f }, { 250f, 50f, 80f } };

    // Aldeas: las 4 primeras se usan en 1 contra 1; las 8 en el modo de 4 jugadores.
    public class VDef { public float x, y; public int def; public int[] mix; public VDef(float x, float y, int def, int[] mix) { this.x = x; this.y = y; this.def = def; this.mix = mix; } }
    public static readonly VDef[] Villages =
    {
        new VDef(800, 1650, 2, new[] { 4, 4, 0 }),
        new VDef(1600, 750, 2, new[] { 4, 4, 0 }),
        new VDef(890, 810, 4, new[] { 4, 2, 8 }),
        new VDef(1510, 1590, 4, new[] { 4, 8, 2 }),
        new VDef(1200, 420, 4, new[] { 4, 2, 8 }),
        new VDef(1200, 1980, 4, new[] { 4, 8, 2 }),
        new VDef(420, 1200, 4, new[] { 4, 8, 2 }),
        new VDef(1980, 1200, 4, new[] { 4, 2, 8 })
    };
    public static readonly float[,] HouseOffsets = { { -26f, -12f }, { 24f, -16f }, { 0f, 22f } };

    public enum StructKind { Fort, Heal, Open }
    public class StructDef { public StructKind kind; public float x, y, w, h; public int dir; public StructDef(StructKind k, float x, float y, float w, float h, int dir) { kind = k; this.x = x; this.y = y; this.w = w; this.h = h; this.dir = dir; } }
    public static readonly StructDef[] Structures =
    {
        new StructDef(StructKind.Fort, 1200, 1200, 230, 230, 0),
        new StructDef(StructKind.Heal, 1000, 1500, 110, 84, 0),
        new StructDef(StructKind.Heal, 1400, 900, 110, 84, 0),
        new StructDef(StructKind.Open, 700, 1000, 150, 120, 1),
        new StructDef(StructKind.Open, 1700, 1400, 150, 120, -1),
        new StructDef(StructKind.Open, 1000, 1750, 150, 120, 1),
        new StructDef(StructKind.Open, 1400, 650, 150, 120, -1)
    };

    public static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }
}
