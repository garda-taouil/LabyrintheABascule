using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Zone de déclenchement placée SOUS un trou (ou sous tout le plateau pour la zone de chute).
    /// Quand la bille y entre, elle est replacée au dernier checkpoint par BallRespawn.
    /// Ce script détecte, il ne déplace rien lui-même : un rôle par script.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HoleTrigger : MonoBehaviour
    {
        private void Awake()
        {
            Collider zone = GetComponent<Collider>();
            if (!zone.isTrigger)
            {
                Debug.LogWarning($"[HoleTrigger] Le collider de « {name} » doit être un trigger (Is Trigger). Correction automatique.", this);
                zone.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // La bille est reconnue par son Rigidbody : pas de tag ni de recherche dans la scène.
            Rigidbody body = other.attachedRigidbody;
            if (body != null && body.TryGetComponent(out BallRespawn respawn))
                respawn.Respawn();
        }
    }
}
