using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Réglages physiques de la bille et opérations de base (geler, relâcher, téléporter).
    /// La bille n'est jamais déplacée « à la main » pendant le jeu : c'est la gravité et
    /// l'inclinaison du plateau qui la font rouler.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    [DisallowMultipleComponent]
    public sealed class BallController : MonoBehaviour
    {
        [Tooltip("Vitesse linéaire maximale (m/s). Sert de garde-fou contre la traversée des murs.")]
        [SerializeField, Range(2f, 30f)] private float maxSpeed = 12f;

        [Tooltip("Vitesse de rotation maximale (rad/s). La valeur par défaut de Unity (7) empêche une petite bille de rouler vite.")]
        [SerializeField, Range(7f, 100f)] private float maxAngularSpeed = 60f;

        [Tooltip("Vitesse maximale à laquelle la physique sort la bille d'un mur (évite les éjections).")]
        [SerializeField, Range(0.5f, 10f)] private float maxDepenetrationSpeed = 3f;

        [Tooltip("Vitesse verticale maximale vers le haut (m/s). Quand le plateau bascule vite, le bord qui monte " +
                 "peut « lancer » la bille : à 1,5 m/s elle ne saute que d'une dizaine de centimètres, " +
                 "bien moins que la hauteur des murs (0,55 m), donc elle ne passe jamais par-dessus.")]
        [SerializeField, Range(0.5f, 5f)] private float maxUpwardSpeed = 1.5f;

        private Rigidbody body;
        private bool frozen;

        public Rigidbody Body => body;
        public bool IsFrozen => frozen;
        public float Speed => body != null ? body.linearVelocity.magnitude : 0f;
        public float MaxSpeed => maxSpeed;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();

            if (body.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
            {
                Debug.LogWarning($"[BallController] « {name} » : Collision Detection devrait être Continuous Dynamic. Correction automatique.", this);
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            if (GetComponent<SphereCollider>().sharedMaterial == null)
                Debug.LogError($"[BallController] Le SphereCollider de « {name} » n'a pas de PhysicsMaterial (champ Material vide).", this);

            // Ces valeurs n'apparaissent pas dans l'Inspector : on les règle par code.
            body.maxAngularVelocity = maxAngularSpeed;
            body.maxLinearVelocity = maxSpeed;
            body.maxDepenetrationVelocity = maxDepenetrationSpeed;
        }

        private void FixedUpdate()
        {
            if (frozen) return;
            Vector3 velocity = body.linearVelocity;
            if (velocity.y > maxUpwardSpeed)
            {
                velocity.y = maxUpwardSpeed;
                body.linearVelocity = velocity;
            }
        }

        /// <summary>Immobilise la bille (compte à rebours, victoire).</summary>
        public void Freeze()
        {
            if (frozen) return;
            frozen = true;
            // On remet les vitesses à zéro AVANT de passer en cinématique.
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }

        /// <summary>Rend la bille à la physique.</summary>
        public void Release()
        {
            if (!frozen) return;
            frozen = false;
            body.isKinematic = false;
            body.WakeUp();
        }

        /// <summary>Téléporte la bille sans vitesse résiduelle.</summary>
        public void TeleportTo(Vector3 worldPosition)
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.position = worldPosition;
            transform.position = worldPosition;
        }
    }
}
