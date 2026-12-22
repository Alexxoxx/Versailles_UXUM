using UnityEngine;

namespace VersaillesUXUM
{
    /// <summary>
    /// Son 3D de l'eau d'une fontaine : boucle procédurale qui monte en fondu quand la fontaine coule.
    /// Ajouté automatiquement à chaque FountainSlot par GrandesEauxManager.Refresh().
    /// </summary>
    [RequireComponent(typeof(FountainSlot))]
    public class FountainAudio : MonoBehaviour
    {
        public float volume = 0.55f;
        public float fadeSpeed = 0.8f;

        FountainSlot slot;
        AudioSource source;

        void Awake()
        {
            slot = GetComponent<FountainSlot>();
            source = gameObject.AddComponent<AudioSource>();
            source.clip = Sons.Eau;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 5f;
            source.maxDistance = 55f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
        }

        void Update()
        {
            float target = slot && slot.IsRunning ? volume : 0f;
            source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.deltaTime);
            if (source.volume > 0.001f && !source.isPlaying)
            {
                source.time = Random.Range(0f, source.clip.length * 0.9f); // désynchronise les fontaines
                source.Play();
            }
            else if (source.volume <= 0.001f && source.isPlaying) source.Stop();
        }
    }
}
