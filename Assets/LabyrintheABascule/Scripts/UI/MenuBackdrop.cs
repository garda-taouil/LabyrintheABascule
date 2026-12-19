using UnityEngine;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Décor animé des menus : le plateau oscille doucement et une bille de démonstration
    /// peut rouler dessus. Purement visuel (aucune règle de jeu).
    /// </summary>
    public sealed class MenuBackdrop : MonoBehaviour
    {
        [SerializeField, Range(0f, 15f)] private float amplitude = 7f;
        [SerializeField, Range(0.05f, 2f)] private float frequency = 0.18f;

        private Quaternion baseRotation;
        private Rigidbody body;

        private void Awake()
        {
            baseRotation = transform.rotation;
            body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            float t = Time.time * frequency * Mathf.PI * 2f;
            Quaternion tilt = Quaternion.Euler(Mathf.Sin(t) * amplitude, 0f, Mathf.Sin(t * 0.73f + 1.3f) * amplitude);
            if (body != null && body.isKinematic)
                body.MoveRotation(baseRotation * tilt);
            else
                transform.rotation = baseRotation * tilt;
        }
    }
}
