using System.Collections;
using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Point de passage. Quand la bille le traverse, il prévient BallRespawn
    /// et change d'apparence (matériau + petite animation).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Checkpoint : MonoBehaviour
    {
        [Tooltip("Position dans le tableau Checkpoints de BallRespawn (1 = premier checkpoint).")]
        [SerializeField, Min(1)] private int index = 1;

        [Header("Apparence")]
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material activeMaterial;
        [SerializeField, Range(0.1f, 2f)] private float pulseDuration = 0.5f;

        private bool activated;

        public int Index => index;
        public bool IsActivated => activated;

        private void Awake()
        {
            Collider zone = GetComponent<Collider>();
            if (!zone.isTrigger)
            {
                Debug.LogWarning($"[Checkpoint] Le collider de « {name} » doit être un trigger. Correction automatique.", this);
                zone.isTrigger = true;
            }
            if (indicator == null)
                Debug.LogError($"[Checkpoint] « {name} » : le champ Indicator est vide.", this);
            if (activeMaterial == null)
                Debug.LogError($"[Checkpoint] « {name} » : le champ Active Material est vide.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out BallRespawn respawn))
                return;

            if (respawn.ReachCheckpoint(index))
                Activate();
        }

        private void Activate()
        {
            if (activated) return;
            activated = true;
            if (indicator != null && activeMaterial != null)
                indicator.sharedMaterial = activeMaterial;
            if (indicator != null)
                StartCoroutine(Pulse(indicator.transform));
        }

        /// <summary>Grossit puis revient à la taille normale ; durée indépendante de la cadence d'images.</summary>
        private IEnumerator Pulse(Transform target)
        {
            Vector3 baseScale = target.localScale;
            float t = 0f;
            while (t < pulseDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / pulseDuration) * Mathf.PI);
                target.localScale = new Vector3(baseScale.x * (1f + 0.35f * k), baseScale.y, baseScale.z * (1f + 0.35f * k));
                yield return null;
            }
            target.localScale = baseScale;
        }
    }
}
