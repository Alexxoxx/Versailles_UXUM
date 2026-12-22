using System.Collections.Generic;
using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>
    /// Icône visible UNIQUEMENT sur la minimap (ex. : état sec / actif des vannes) : le renderer est masqué pour toutes
    /// les caméras, et MinimapCamera le réaffiche le temps de son propre rendu. Aucun calque (layer) à configurer.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class MinimapIcon : MonoBehaviour
    {
        static readonly List<Renderer> all = new List<Renderer>();
        public static IReadOnlyList<Renderer> All => all;

        Renderer r;

        void OnEnable()
        {
            r = GetComponent<Renderer>();
            r.forceRenderingOff = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!all.Contains(r)) all.Add(r);
        }

        void OnDisable() => all.Remove(r);

        public static void SetVisible(bool visible)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (!all[i]) { all.RemoveAt(i); continue; }
                all[i].forceRenderingOff = !visible;
            }
        }
    }
}
