using System;
using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Arrivée du labyrinthe. Annonce GoalReached une seule fois ;
    /// c'est LevelManager qui décide de la suite (chronomètre, record, niveau suivant).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class GoalTrigger : MonoBehaviour
    {
        [Tooltip("Effet de particules joué à l'arrivée (facultatif).")]
        [SerializeField] private ParticleSystem celebration;

        private bool reached;

        public event Action GoalReached;
        public bool IsReached => reached;

        private void Awake()
        {
            Collider zone = GetComponent<Collider>();
            if (!zone.isTrigger)
            {
                Debug.LogWarning($"[GoalTrigger] Le collider de « {name} » doit être un trigger. Correction automatique.", this);
                zone.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (reached) return;
            Rigidbody body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out BallController _))
                return;

            reached = true;
            if (celebration != null)
                celebration.Play();
            GoalReached?.Invoke();
        }
    }
}
