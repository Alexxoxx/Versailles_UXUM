using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace VersaillesUXUM.Tests
{
    /// <summary>
    /// S4 — Arthur : tests PlayMode de la visite complète dans Assets/Scenes/Versailles_Domaine.unity.
    /// Window › General › Test Runner › PlayMode › Run All (ou en ligne de commande, voir LISEZMOI du kit S4).
    ///   - 12 fontaines numérotées 1..12, chacune avec sa vanne ;
    ///   - ACTIVATE sur les 12 vannes → GRANDES EAUX (12 / 12) et événement Completed ;
    ///   - bascule 1re / 3e personne (touche V) ;
    ///   - escalier d'honneur du Château (0 → 6,4 m) et Degrés de Latone (0 → -6 m) praticables ;
    ///   - finale déclenchée à 12 / 12 (FinaleController d'Alex, S4 : test ignoré tant qu'il n'est pas fusionné).
    /// </summary>
    public class VisiteTests
    {
        const string Scene = "Versailles_Domaine";

        [UnitySetUp]
        public IEnumerator ChargerLaScene()
        {
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            yield return null;
            GrandesEauxManager.Refresh();
        }

        [Test]
        public void Douze_fontaines_numerotees_avec_leur_vanne()
        {
            Assert.AreEqual(GrandesEauxManager.Target, GrandesEauxManager.Total, "Nombre de FountainSlot dans la scène");
            CollectionAssert.AreEqual(Enumerable.Range(1, 12), GrandesEauxManager.Slots.Select(s => s.index), "Numéros 1..12 uniques");
            var valves = UnityEngine.Object.FindObjectsByType<FountainValve>();
            Assert.AreEqual(12, valves.Length, "Une vanne par fontaine");
            Assert.AreEqual(12, valves.Select(v => v.fountain).Where(f => f).Distinct().Count(), "Chaque vanne pilote une fontaine différente");
            Assert.IsTrue(GrandesEauxManager.Slots.All(s => !s.IsRunning), "Les fontaines sont sèches au départ");
        }

        [UnityTest]
        public IEnumerator Ouvrir_les_12_vannes_lance_les_Grandes_Eaux()
        {
            bool completed = false;
            Action onCompleted = () => completed = true;
            GrandesEauxManager.Completed += onCompleted;
            try
            {
                var valves = UnityEngine.Object.FindObjectsByType<FountainValve>();
                foreach (var v in valves) { Assert.IsTrue(v.CanInteract, v.displayName); v.Interact(); }
                float timeout = Time.time + 5f;
                while (valves.Any(v => v.IsTurning) && Time.time < timeout) yield return null;
                Assert.AreEqual(12, GrandesEauxManager.Running, "Fontaines en eau");
                Assert.IsTrue(completed, "GrandesEauxManager.Completed déclenché à 12 / 12");
                Assert.IsTrue(valves.All(v => v.IsOpen && !v.CanInteract), "Vannes verrouillées ouvertes après la finale");
            }
            finally { GrandesEauxManager.Completed -= onCompleted; }
        }

        [UnityTest]
        public IEnumerator Bascule_premiere_et_troisieme_personne()
        {
            var rig = UnityEngine.Object.FindAnyObjectByType<PlayerCameraRig>();
            Assert.IsNotNull(rig, "PlayerCameraRig (Player_Visitor, S1 Alex)");
            Assert.AreEqual(PlayerCameraRig.ViewMode.FirstPerson, rig.Mode);
            rig.Toggle();
            yield return new WaitForSeconds(rig.transitionSmoothTime + 0.4f);
            Assert.AreEqual(PlayerCameraRig.ViewMode.ThirdPerson, rig.Mode);
            float dist = Vector3.Distance(rig.viewCamera.transform.position, rig.cameraPivot.position);
            Assert.Greater(dist, 1.5f, "Caméra reculée derrière l'avatar");
            rig.Toggle();
            yield return new WaitForSeconds(rig.transitionSmoothTime + 0.4f);
            Assert.AreEqual(PlayerCameraRig.ViewMode.FirstPerson, rig.Mode);
            Assert.Less(Vector3.Distance(rig.viewCamera.transform.position, rig.cameraPivot.position), 0.3f, "Caméra revenue dans la tête");
        }

        [UnityTest]
        public IEnumerator Escalier_d_honneur_mene_a_la_Galerie_des_Glaces()
        {
            var cc = Player();
            yield return Teleport(cc, new Vector3(5f, 0.1f, -17f));
            yield return Walk(cc, Vector3.right, 4f, 7f, () => cc.transform.position.x > 24f);
            Assert.Greater(cc.transform.position.y, 6f, $"Arrivé à l'étage noble (y = {cc.transform.position.y:0.00})");
            yield return Walk(cc, new Vector3(1f, 0f, 0.9f).normalized, 4f, 4f, () => cc.transform.position.x > 35f);
            yield return Walk(cc, Vector3.forward, 4f, 4f, () => cc.transform.position.z > -6f);
            yield return Walk(cc, Vector3.left, 4f, 4f, () => cc.transform.position.x < 30f);
            Assert.Greater(cc.transform.position.y, 6f, "Toujours à l'étage");
            Assert.Less(cc.transform.position.x, 31f, $"Entré dans la Galerie des Glaces par le Salon de la Guerre (x = {cc.transform.position.x:0.0})");
        }

        [UnityTest]
        public IEnumerator Degres_de_Latone_descendent_au_palier_bas()
        {
            var cc = Player();
            yield return Teleport(cc, new Vector3(0f, 0.1f, 74f));
            yield return Walk(cc, Vector3.forward, 5f, 8f, () => cc.transform.position.z > 104f);
            Assert.Less(cc.transform.position.y, -5.5f, $"Palier de Latone atteint (position {cc.transform.position})");
            Assert.Greater(cc.transform.position.y, -6.5f, "Pas de chute sous le sol");
        }

        [UnityTest]
        public IEnumerator Finale_declenchee_a_12_sur_12()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("VersaillesUXUM.FinaleController", false)).FirstOrDefault(t => t != null);
            if (type == null) Assert.Ignore("FinaleController (S4 Alex) pas encore fusionné.");
            var finale = UnityEngine.Object.FindAnyObjectByType(type) as MonoBehaviour;
            Assert.IsNotNull(finale, "Prefab Finale_GrandesEaux présent dans la scène");

            foreach (var slot in GrandesEauxManager.Slots.ToArray()) GrandesEauxManager.SetRunning(slot, true);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue((bool)type.GetProperty("IsPlaying").GetValue(finale), "Finale en cours");
            Assert.IsTrue((bool)type.GetProperty("IsFlying").GetValue(finale), "Survol panoramique en cours");
            type.GetMethod("SkipFlyover").Invoke(finale, null);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse((bool)type.GetProperty("IsFlying").GetValue(finale), "Survol passé");
            Assert.IsTrue(Camera.main && Camera.main.enabled, "Caméra du visiteur rendue");
        }

        // ------------------------------------------------------------------ helpers

        static CharacterController Player()
        {
            var cc = UnityEngine.Object.FindAnyObjectByType<CharacterController>();
            Assert.IsNotNull(cc, "Visiteur (CharacterController)");
            return cc;
        }

        static IEnumerator Teleport(CharacterController cc, Vector3 pos)
        {
            cc.enabled = false;
            cc.transform.position = pos;
            cc.enabled = true;
            yield return null;
            yield return new WaitForSeconds(0.2f);
        }

        /// <summary>Déplace le visiteur comme le ferait le joueur : marche + gravité (le contrôleur
        /// n'applique la gravité qu'à ses propres déplacements, pas aux appels Move du test).</summary>
        static IEnumerator Walk(CharacterController cc, Vector3 dir, float speed, float maxSeconds, Func<bool> done)
        {
            float end = Time.time + maxSeconds;
            float vy = 0f;
            while (Time.time < end && !done())
            {
                vy = cc.isGrounded ? -2f : vy - 9.81f * Time.deltaTime;
                cc.Move((dir * speed + Vector3.up * vy) * Time.deltaTime);
                yield return null;
            }
            for (int i = 0; i < 30 && !cc.isGrounded; i++)   // laisse le visiteur se poser
            {
                vy -= 9.81f * Time.deltaTime;
                cc.Move(Vector3.up * vy * Time.deltaTime);
                yield return null;
            }
        }
    }
}
