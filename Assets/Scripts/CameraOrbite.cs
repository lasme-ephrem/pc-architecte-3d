using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Camera qui tourne autour du PC : glisser pour tourner, molette pour zoomer.
    public class CameraOrbite : MonoBehaviour
    {
        public Vector3 cible = new Vector3(0.2f, 1.8f, 0);
        public float distance = 12f;
        public float distanceMin = 4f;
        public float distanceMax = 15f;
        public float lacet = 18f;     // degres, 0 = face a l'ouverture du boitier
        public float tangage = 12f;
        public float lacetMax = 75f;
        public float tangageMin = 3f;
        public float tangageMax = 55f;
        public float sensibilite = 0.25f;

        float lacetVise, tangageVise, distanceVisee;
        bool glisse;

        void Awake()
        {
            lacetVise = lacet;
            tangageVise = tangage;
            distanceVisee = distance;
            Placer();
        }

        void Update()
        {
            var souris = Mouse.current;
            if (souris != null)
            {
                Vector2 pos = souris.position.ReadValue();
                if (souris.leftButton.wasPressedThisFrame || souris.rightButton.wasPressedThisFrame)
                    glisse = !InterfaceAtelier.PointeurSurInterface(pos);
                if (!souris.leftButton.isPressed && !souris.rightButton.isPressed) glisse = false;

                if (glisse)
                {
                    Vector2 d = souris.delta.ReadValue();
                    lacetVise = Mathf.Clamp(lacetVise + d.x * sensibilite, -lacetMax, lacetMax);
                    tangageVise = Mathf.Clamp(tangageVise - d.y * sensibilite, tangageMin, tangageMax);
                }

                float molette = souris.scroll.ReadValue().y;
                if (Mathf.Abs(molette) > 0.01f && !InterfaceAtelier.PointeurSurInterface(pos))
                    distanceVisee = Mathf.Clamp(distanceVisee - Mathf.Sign(molette) * 0.9f, distanceMin, distanceMax);
            }

            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            lacet = Mathf.Lerp(lacet, lacetVise, k);
            tangage = Mathf.Lerp(tangage, tangageVise, k);
            distance = Mathf.Lerp(distance, distanceVisee, k);
            Placer();
        }

        void Placer()
        {
            var rotation = Quaternion.Euler(tangage, lacet, 0);
            transform.position = cible - rotation * Vector3.forward * distance;
            transform.rotation = rotation;
        }
    }
}
