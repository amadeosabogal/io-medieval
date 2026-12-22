using UnityEngine;

/// <summary>
/// Arranque automático: al dar Play en CUALQUIER escena se crea todo el juego por código.
/// No hay que arrastrar nada en el editor.
/// </summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (GameObject.Find("iO medieval") != null) return;
        var go = new GameObject("iO medieval");
        var bm = go.AddComponent<BattleManager>();
        var ui = go.AddComponent<GameUI>();
        ui.Init(bm);
    }
}
