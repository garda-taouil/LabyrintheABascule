using Labyrinthe.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Incline le plateau selon l'action 2D « Tilt » (clavier, flèches, manette).
    ///
    /// - Le plateau porte un Rigidbody CINÉMATIQUE : il n'est pas soumis à la gravité,
    ///   mais il pousse correctement la bille quand il tourne.
    /// - La rotation est appliquée dans FixedUpdate avec Rigidbody.MoveRotation et un Quaternion.
    /// - Chaque axe est limité à ±maxTiltAngle (15° par défaut), même si plusieurs commandes
    ///   sont utilisées en même temps (voir TiltMath.ClampInput et TiltMath.ClampAngles).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public sealed class BoardTilt : MonoBehaviour
    {
        [Header("Entrée")]
        [Tooltip("Action 2D « Gameplay/Tilt » de l'asset LabyrintheControls.")]
        [SerializeField] private InputActionReference tiltAction;

        [Header("Inclinaison")]
        [Tooltip("Inclinaison maximale sur chaque axe, en degrés.")]
        [SerializeField, Range(1f, 30f)] private float maxTiltAngle = TiltMath.DefaultMaxAngle;

        [Tooltip("Vitesse de rotation du plateau, en degrés par seconde.")]
        [SerializeField, Range(10f, 180f)] private float tiltSpeed = 45f;

        [Tooltip("Vitesse de retour à plat quand on relâche les commandes, en degrés par seconde.")]
        [SerializeField, Range(10f, 180f)] private float returnSpeed = 35f;

        private Rigidbody body;
        private Quaternion baseRotation;
        private Vector2 currentAngles;   // x = autour de X (avant/arrière), y = autour de Z (gauche/droite)
        private Vector2 simulatedInput;  // entrée ajoutée par code (tests automatiques)
        private bool inputEnabled = true;

        /// <summary>Angles actuels en degrés (x = avant/arrière, y = gauche/droite).</summary>
        public Vector2 CurrentAngles => currentAngles;
        public float MaxTiltAngle => maxTiltAngle;
        public bool InputEnabled => inputEnabled;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();

            // Échouer bruyamment : une référence manquante est signalée avec l'objet et le champ.
            if (tiltAction == null)
                Debug.LogError($"[BoardTilt] Le champ « Tilt Action » est vide sur « {name} ». Glissez Gameplay/Tilt depuis LabyrintheControls.", this);

            if (!body.isKinematic)
            {
                Debug.LogWarning($"[BoardTilt] Le Rigidbody de « {name} » doit être cinématique (Is Kinematic). Correction automatique.", this);
                body.isKinematic = true;
            }

            body.useGravity = false;
            baseRotation = body.rotation;
        }

        private void OnEnable()
        {
            if (tiltAction != null && tiltAction.action != null)
                tiltAction.action.Enable();
        }

        private void OnDisable()
        {
            if (tiltAction != null && tiltAction.action != null)
                tiltAction.action.Disable();
        }

        private void FixedUpdate()
        {
            Vector2 input = Vector2.zero;
            if (inputEnabled)
            {
                if (tiltAction != null && tiltAction.action != null)
                    input = tiltAction.action.ReadValue<Vector2>();
                input += simulatedInput;
            }

            Vector2 target = TiltMath.InputToTargetAngles(input, maxTiltAngle);

            // Dans FixedUpdate, Time.deltaTime vaut Time.fixedDeltaTime (0,02 s par défaut).
            bool returningToFlat = target.sqrMagnitude < 0.0001f;
            float speed = returningToFlat ? returnSpeed : tiltSpeed;
            currentAngles = TiltMath.StepTowards(currentAngles, target, speed * Time.deltaTime);

            // Sécurité supplémentaire : on ne dépasse jamais la limite, quoi qu'il arrive.
            currentAngles = TiltMath.ClampAngles(currentAngles, maxTiltAngle);

            Quaternion tilt = Quaternion.Euler(currentAngles.x, 0f, currentAngles.y);
            body.MoveRotation(baseRotation * tilt);
        }

        /// <summary>Active ou bloque les commandes du joueur (compte à rebours, victoire…).</summary>
        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
        }

        /// <summary>
        /// Entrée supplémentaire fournie par code (utilisée par les tests automatiques).
        /// Elle s'ajoute à celle du joueur, puis le total est borné : la limite reste respectée.
        /// </summary>
        public void SetSimulatedInput(Vector2 value)
        {
            simulatedInput = value;
        }

        /// <summary>Remet immédiatement le plateau à plat (utilisé lors d'une réapparition).</summary>
        public void ResetTilt()
        {
            currentAngles = Vector2.zero;
            if (body == null)
                body = GetComponent<Rigidbody>();
            // Téléportation d'un corps cinématique : on règle la rotation du Rigidbody ET du Transform
            // pour que les enfants (checkpoints) soient à jour tout de suite.
            body.rotation = baseRotation;
            transform.rotation = baseRotation;
        }
    }
}
