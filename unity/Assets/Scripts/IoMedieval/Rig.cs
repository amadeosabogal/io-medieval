using System.Collections.Generic;
using UnityEngine;

[System.Serializable] public class RigPart { public string n; public float x, y, w, h; }
[System.Serializable] public class RigChar
{
    public string name;
    public float W, H;
    public float[] shL, shR, hipL, hipR, neck, fistL, fistR;
    public RigPart[] parts;
    public RigPart Part(string n) { foreach (var p in parts) if (p.n == n) return p; return null; }
}
[System.Serializable] class RigFile { public RigChar[] chars; }

/// <summary>Datos de las piezas articuladas (cabeza, torso, brazos, piernas) leídos de Resources/IoMedieval/rig.json.</summary>
public static class RigData
{
    static Dictionary<string, RigChar> dict;

    public static RigChar Get(string name)
    {
        if (dict == null)
        {
            dict = new Dictionary<string, RigChar>();
            var ta = Resources.Load<TextAsset>("IoMedieval/rig");
            if (ta != null)
            {
                var f = JsonUtility.FromJson<RigFile>(ta.text);
                if (f != null && f.chars != null) foreach (var c in f.chars) dict[c.name] = c;
            }
        }
        RigChar r;
        return dict.TryGetValue(name, out r) ? r : null;
    }
}
