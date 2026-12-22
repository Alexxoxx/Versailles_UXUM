using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VersaillesUXUM
{
    /// <summary>
    /// Gestionnaire central des Grandes Eaux : suit les 12 fontaines (FountainSlot) et leur état sec / actif.
    ///
    /// API (stable pour S3–S4) :
    ///   GrandesEauxManager.SetRunning(slot, true)    // appelé par FountainValve
    ///   GrandesEauxManager.Running / Total / Target  // Target = 12 (objectif du cahier des charges)
    ///   GrandesEauxManager.Changed   += (slot) => …  // toute ouverture / fermeture (HUD, minimap)
    ///   GrandesEauxManager.Completed += () => …      // 12 / 12 atteint : animation finale (S4 Alex)
    /// </summary>
    public static class GrandesEauxManager
    {
        public const int Target = 12;

        static readonly List<FountainSlot> slots = new List<FountainSlot>();
        public static IReadOnlyList<FountainSlot> Slots => slots;

        public static event Action<FountainSlot> Changed;
        public static event Action Completed;

        public static bool IsCompleted { get; private set; }
        public static int Total => slots.Count;
        public static int Running
        {
            get { int n = 0; foreach (var s in slots) if (s && s.IsRunning) n++; return n; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            slots.Clear();
            Changed = null;
            Completed = null;
            IsCompleted = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) IsCompleted = false;
            Refresh();
        }

        /// <summary>Recense les fontaines de la scène (triées par numéro 1..12) et leur ajoute l'audio 3D de l'eau.</summary>
        public static void Refresh()
        {
            slots.Clear();
            foreach (var s in UnityEngine.Object.FindObjectsByType<FountainSlot>())
                if (s) slots.Add(s);
            slots.Sort((a, b) => a.index.CompareTo(b.index));
            foreach (var s in slots)
                if (!s.GetComponent<FountainAudio>()) s.gameObject.AddComponent<FountainAudio>();
            Changed?.Invoke(null);
        }

        public static void SetRunning(FountainSlot slot, bool running)
        {
            if (!slot) return;
            if (!slots.Contains(slot)) Refresh();
            slot.SetRunning(running);
            Changed?.Invoke(slot);
            if (!IsCompleted && Running >= Target)
            {
                IsCompleted = true;
                Completed?.Invoke();
            }
        }
    }
}
