using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Petite animation d'arrivée de la caméra au début du niveau :
    /// elle part plus haut et plus loin, puis se pose en douceur sur sa position finale.
    /// </summary>
    public sealed class CameraIntro : MonoBehaviour
    {
        [SerializeField] private Vector3 startOffset = new Vector3(0f, 6f, -4f);
        [SerializeField] private float startExtraPitch = 12f;
        [SerializeField, Range(0.1f, 4f)] private float duration = 1.6f;

        private Vector3 endPosition;
        private Quaternion endRotation;
        private float elapsed;
        private bool playing;

        private void Start()
        {
            endPosition = transform.position;
            endRotation = transform.rotation;
            transform.position = endPosition + startOffset;
            transform.rotation = Quaternion.Euler(startExtraPitch, 0f, 0f) * endRotation;
            elapsed = 0f;
            playing = true;
        }

        private void LateUpdate()
        {
            if (!playing) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // « ease out cubic »
            transform.position = Vector3.LerpUnclamped(endPosition + startOffset, endPosition, eased);
            transform.rotation = Quaternion.Slerp(Quaternion.Euler(startExtraPitch, 0f, 0f) * endRotation, endRotation, eased);

            if (t >= 1f)
                playing = false;
        }
    }
}
