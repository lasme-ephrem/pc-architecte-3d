using UnityEngine;

namespace PCArchitecte
{
    // Silhouette d'emplacement libre : son opacite respire doucement pour attirer l'oeil.
    public class Pulsation : MonoBehaviour
    {
        public Material matiere;
        public float fond = 0.22f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Update()
        {
            if (matiere == null) return;
            Color c = matiere.GetColor(BaseColor);
            c.a = fond + 0.1f * Mathf.Sin(Time.unscaledTime * 3f);
            matiere.SetColor(BaseColor, c);
        }
    }
}
