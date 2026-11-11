using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Camera qui tourne autour du PC : glisser pour tourner, molette pour zoomer.
    public class CameraOrbite : MonoBehaviour
    {
        public Vector3 cible = new Vector3(-0.5f, 1.9f, 0);
        public float distance = 13f;
        public float distanceMin = 4f;
        public float distanceMax = 15f;
        public float lacet = 18f;     // degres, 0 = face a l'ouverture du boitier
        public float tangage = 12f;
        public float lacetMax = 75f;
        public float tangageMin = 3f;
        public float tangageMax = 55f;
        public float sensibilite = 0.25f;
        public bool orbiteAuto;       // ecran titre : la camera tourne seule, lentement

        float lacetVise, tangageVise, distanceVisee;
        bool glisse;

        void Awake()
        {
            lacetVise = lacet;
            tangageVise = tangage;
            distanceVisee = distance;
            Placer();
        }

        // Revient a la vue de face (en quittant l'ecran titre).
        public void VueDeFace()
        {
            lacetVise = 18f;
            tangageVise = 12f;
            distanceVisee = 13f;
        }

        void Update()
        {
            var souris = Mouse.current;
            if (orbiteAuto)
            {
                // Va-et-vient de 22 degres de part et d'autre, a 4 ou 5 degres par seconde au plus.
                lacetVise = 12f + 22f * Mathf.Sin(Time.unscaledTime * 0.2f);
                tangageVise = 14f;
                distanceVisee = 12.5f;
            }
            else if (souris != null)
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

            // Au clavier : fleches pour tourner, Page haut et bas pour zoomer (sauf pendant une saisie de texte).
            var clavier = Keyboard.current;
            if (clavier != null && !orbiteAuto && !InterfaceAtelier.SaisieEnCours)
            {
                float pas = 70f * Time.unscaledDeltaTime;
                if (clavier.leftArrowKey.isPressed) lacetVise = Mathf.Clamp(lacetVise + pas, -lacetMax, lacetMax);
                if (clavier.rightArrowKey.isPressed) lacetVise = Mathf.Clamp(lacetVise - pas, -lacetMax, lacetMax);
                if (clavier.upArrowKey.isPressed) tangageVise = Mathf.Clamp(tangageVise + pas, tangageMin, tangageMax);
                if (clavier.downArrowKey.isPressed) tangageVise = Mathf.Clamp(tangageVise - pas, tangageMin, tangageMax);
                if (clavier.pageUpKey.isPressed) distanceVisee = Mathf.Clamp(distanceVisee - 6f * Time.unscaledDeltaTime, distanceMin, distanceMax);
                if (clavier.pageDownKey.isPressed) distanceVisee = Mathf.Clamp(distanceVisee + 6f * Time.unscaledDeltaTime, distanceMin, distanceMax);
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
            // Sur l'ecran titre, on vise a gauche du PC pour qu'il laisse la place au titre.
            Vector3 visee = orbiteAuto ? cible - rotation * Vector3.right * 1.3f : cible;
            transform.position = visee - rotation * Vector3.forward * distance;
            transform.rotation = rotation;
        }
    }
}
