using UnityEngine;

namespace Labyrinthe.Core
{
    /// <summary>
    /// Calculs d'inclinaison du plateau, en C# simple (aucun MonoBehaviour) :
    /// ces règles se testent sans appuyer sur Play (voir Tests/EditMode/TiltMathTests.cs).
    ///
    /// Conventions :
    /// - l'entrée du joueur est un Vector2 : x = droite (+) / gauche (-), y = avant (+) / arrière (-) ;
    /// - les angles sont un Vector2 en degrés : x = rotation autour de l'axe X (avant/arrière),
    ///   y = rotation autour de l'axe Z (gauche/droite).
    /// </summary>
    public static class TiltMath
    {
        /// <summary>Inclinaison maximale demandée par le cahier des charges (degrés).</summary>
        public const float DefaultMaxAngle = 15f;

        /// <summary>
        /// Borne chaque composante de l'entrée dans [-1 ; 1].
        /// Même si plusieurs commandes s'additionnent (clavier + manette + entrée simulée),
        /// l'entrée utilisée ne peut jamais dépasser 1 sur un axe.
        /// </summary>
        public static Vector2 ClampInput(Vector2 input)
        {
            float x = float.IsNaN(input.x) ? 0f : Mathf.Clamp(input.x, -1f, 1f);
            float y = float.IsNaN(input.y) ? 0f : Mathf.Clamp(input.y, -1f, 1f);
            return new Vector2(x, y);
        }

        /// <summary>
        /// Convertit l'entrée du joueur en angles cibles (degrés), limités à ±maxAngle.
        /// Avant (y &gt; 0) : le bord éloigné descend, donc rotation positive autour de X.
        /// Droite (x &gt; 0) : le bord droit descend, donc rotation négative autour de Z.
        /// </summary>
        public static Vector2 InputToTargetAngles(Vector2 input, float maxAngle)
        {
            Vector2 clamped = ClampInput(input);
            float limit = Mathf.Abs(maxAngle);
            return new Vector2(clamped.y * limit, -clamped.x * limit);
        }

        /// <summary>Borne chaque angle dans [-maxAngle ; +maxAngle].</summary>
        public static Vector2 ClampAngles(Vector2 angles, float maxAngle)
        {
            float limit = Mathf.Abs(maxAngle);
            return new Vector2(Mathf.Clamp(angles.x, -limit, limit), Mathf.Clamp(angles.y, -limit, limit));
        }

        /// <summary>
        /// Rapproche les angles actuels des angles cibles, d'au plus maxDelta degrés par axe.
        /// maxDelta = vitesse (°/s) × durée du pas : le mouvement est indépendant de la cadence d'images.
        /// </summary>
        public static Vector2 StepTowards(Vector2 current, Vector2 target, float maxDelta)
        {
            return new Vector2(
                Mathf.MoveTowards(current.x, target.x, maxDelta),
                Mathf.MoveTowards(current.y, target.y, maxDelta));
        }

        /// <summary>
        /// Convertit un angle d'Euler lu dans l'Inspector (0..360) en angle signé (-180..180).
        /// Exemple : 345° devient -15°.
        /// </summary>
        public static float ToSignedAngle(float eulerAngle)
        {
            return Mathf.DeltaAngle(0f, eulerAngle);
        }
    }
}
