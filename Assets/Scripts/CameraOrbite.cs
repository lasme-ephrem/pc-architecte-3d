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
        public float lacetMin = float.NaN;   // sans valeur : l'oppose de lacetMax (vue symetrique)
        public bool verrou;                  // la souris deplace autre chose (un objet du setup) : la vue ne bouge pas
        float LacetMin => float.IsNaN(lacetMin) ? -lacetMax : lacetMin;
        public float tangageMin = 3f;
        public float tangageMax = 55f;
        public float sensibilite = 0.25f;
        public bool orbiteAuto;       // ecran titre : la camera tourne seule, lentement

        float lacetVise, tangageVise, distanceVisee;
        bool glisse;
        Vector2 appuiVue;
        // Vrai tant que le joueur fait tourner la vue en glissant la souris (le pointeur change alors de forme).
        public bool EnRotation { get; private set; }
        // Regard porte un instant sur un geste : la camera s'en approche, puis revient d'elle-meme.
        Vector3 pointRegarde;
        float finRegard, partRegard;

        public void Regarder(Vector3 point, float duree)
        {
            pointRegarde = point;
            finRegard = Time.unscaledTime + duree;
        }

        void Awake()
        {
            lacetVise = lacet;
            tangageVise = tangage;
            distanceVisee = distance;
            Placer();
        }

        // Vise un angle et une distance precis (vue eclatee).
        public void Viser(float lacetCible, float tangageCible, float distanceCible)
        {
            lacetVise = Mathf.Clamp(lacetCible, LacetMin, lacetMax);
            tangageVise = Mathf.Clamp(tangageCible, tangageMin, tangageMax);
            distanceVisee = Mathf.Clamp(distanceCible, distanceMin, distanceMax);
        }

        // Mode photo : on peut faire le tour du PC et s'en approcher davantage.
        public void LimitesPhoto(bool libre)
        {
            lacetMax = libre ? 175f : 75f;
            tangageMin = libre ? -4f : 3f;
            tangageMax = libre ? 70f : 55f;
            distanceMin = libre ? 2.5f : 4f;
            lacetVise = Mathf.Clamp(lacetVise, LacetMin, lacetMax);
            tangageVise = Mathf.Clamp(tangageVise, tangageMin, tangageMax);
            distanceVisee = Mathf.Clamp(distanceVisee, distanceMin, distanceMax);
        }

        // Place la camera tout de suite sur ce qu'elle vise, sans glissement (changement de lieu).
        public void Sauter()
        {
            lacet = lacetVise;
            tangage = tangageVise;
            distance = distanceVisee;
            partRegard = 0f;
            finRegard = 0f;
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
                distanceVisee = 13.5f;
            }
            else if (souris != null)
            {
                Vector2 pos = souris.position.ReadValue();
                if (souris.leftButton.wasPressedThisFrame || souris.rightButton.wasPressedThisFrame)
                {
                    glisse = !InterfaceAtelier.PointeurSurInterface(pos);
                    appuiVue = pos;
                }
                if (verrou) glisse = false;
                if (!souris.leftButton.isPressed && !souris.rightButton.isPressed) glisse = false;
                if (!glisse) EnRotation = false;
                else if ((pos - appuiVue).sqrMagnitude > 36f) EnRotation = true;

                if (glisse)
                {
                    Vector2 d = souris.delta.ReadValue();
                    lacetVise = Mathf.Clamp(lacetVise + d.x * sensibilite, LacetMin, lacetMax);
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
                if (clavier.leftArrowKey.isPressed) lacetVise = Mathf.Clamp(lacetVise + pas, LacetMin, lacetMax);
                if (clavier.rightArrowKey.isPressed) lacetVise = Mathf.Clamp(lacetVise - pas, LacetMin, lacetMax);
                if (clavier.upArrowKey.isPressed) tangageVise = Mathf.Clamp(tangageVise + pas, tangageMin, tangageMax);
                if (clavier.downArrowKey.isPressed) tangageVise = Mathf.Clamp(tangageVise - pas, tangageMin, tangageMax);
                if (clavier.pageUpKey.isPressed) distanceVisee = Mathf.Clamp(distanceVisee - 6f * Time.unscaledDeltaTime, distanceMin, distanceMax);
                if (clavier.pageDownKey.isPressed) distanceVisee = Mathf.Clamp(distanceVisee + 6f * Time.unscaledDeltaTime, distanceMin, distanceMax);
            }

            // A la manette : stick droit pour tourner, gachettes pour zoomer.
            var manette = Gamepad.current;
            if (manette != null && !orbiteAuto)
            {
                float dt = Time.unscaledDeltaTime;
                Vector2 stick = manette.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.02f)
                {
                    lacetVise = Mathf.Clamp(lacetVise - stick.x * 90f * dt, LacetMin, lacetMax);
                    tangageVise = Mathf.Clamp(tangageVise - stick.y * 70f * dt, tangageMin, tangageMax);
                }
                float zoom = manette.rightTrigger.ReadValue() - manette.leftTrigger.ReadValue();
                if (Mathf.Abs(zoom) > 0.05f) distanceVisee = Mathf.Clamp(distanceVisee - zoom * 6f * dt, distanceMin, distanceMax);
            }

            // Si le joueur prend la camera en main, le regard automatique lui rend aussitot la main.
            if (glisse) finRegard = 0f;
            partRegard = Mathf.Lerp(partRegard, !orbiteAuto && Time.unscaledTime < finRegard ? 1f : 0f, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            lacet = Mathf.Lerp(lacet, lacetVise, k);
            tangage = Mathf.Lerp(tangage, tangageVise, k);
            distance = Mathf.Lerp(distance, distanceVisee, k);
            Placer();
        }

        void Placer()
        {
            var rotation = Quaternion.Euler(tangage, lacet, 0);
            // Sur l'ecran titre, on vise a gauche du PC pour qu'il laisse la place au titre.
            Vector3 visee = orbiteAuto ? cible - rotation * Vector3.right * 0.55f : Vector3.Lerp(cible, pointRegarde, partRegard * 0.75f);
            float recul = distance * (1f - 0.42f * partRegard);
            transform.position = visee - rotation * Vector3.forward * recul;
            transform.rotation = rotation;
        }
    }
}
