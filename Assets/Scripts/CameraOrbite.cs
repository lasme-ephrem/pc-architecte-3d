using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    public enum AngleCamera { TroisQuarts, FaceVitre, ZoomCpuRam, ZoomGpu, ArriereCables, Dessus, Cinematique }

    // Camera qui tourne autour du PC : glisser pour tourner, molette pour zoomer, presets 1 clic fluides.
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
        public float tangageMin = 3f;
        public float tangageMax = 55f;
        public float sensibilite = 0.25f;
        public bool orbiteAuto;       // ecran titre : la camera tourne seule, lentement
        public bool modeIntro;        // introduction cinematique : travelling lent face au PC vitrine centre
        float debutIntro;

        public AngleCamera AngleActuel { get; private set; } = AngleCamera.TroisQuarts;
        public event Action<AngleCamera> PresetChange;

        float lacetVise, tangageVise, distanceVisee;
        Vector3 cibleLisse;
        float lacetMaxPreset, tangageMaxPreset;
        bool modeCinematique;
        bool glisse;
        Vector2 appuiVue;

        float LacetMaxEffectif => Mathf.Max(lacetMax, lacetMaxPreset);
        float LacetMinEffectif => float.IsNaN(lacetMin) ? -LacetMaxEffectif : Mathf.Min(lacetMin, -lacetMaxPreset);
        float TangageMaxEffectif => Mathf.Max(tangageMax, tangageMaxPreset);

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
            cibleLisse = cible;
            Placer();
        }

        // Vise un angle et une distance precis (vue eclatee).
        public void Viser(float lacetCible, float tangageCible, float distanceCible)
        {
            modeCinematique = false;
            lacetVise = Mathf.Clamp(lacetCible, LacetMinEffectif, LacetMaxEffectif);
            tangageVise = Mathf.Clamp(tangageCible, tangageMin, TangageMaxEffectif);
            distanceVisee = Mathf.Clamp(distanceCible, distanceMin, distanceMax);
        }

        // Preset camera 1 clic avec amortissement soyeux sur cible, angle et distance.
        public void AllerPreset(AngleCamera angle, bool instantane = false)
        {
            AngleActuel = angle;
            orbiteAuto = false;
            modeCinematique = angle == AngleCamera.Cinematique;
            finRegard = 0f;
            lacetMaxPreset = 0f;
            tangageMaxPreset = 0f;

            switch (angle)
            {
                case AngleCamera.TroisQuarts:
                    cible = new Vector3(0.38f, 1.15f, 0f);
                    lacetVise = 18f;
                    tangageVise = 11f;
                    distanceVisee = 14.0f;
                    break;
                case AngleCamera.FaceVitre:
                    cible = new Vector3(0.0f, 2.25f, 0f);
                    lacetVise = 0f;
                    tangageVise = 5f;
                    distanceVisee = 9.8f;
                    break;
                case AngleCamera.ZoomCpuRam:
                    cible = new Vector3(-0.55f, 3.15f, 0.45f);
                    lacetVise = 12f;
                    tangageVise = 8f;
                    distanceVisee = Mathf.Max(distanceMin, 5.1f);
                    break;
                case AngleCamera.ZoomGpu:
                    cible = new Vector3(-0.65f, 1.85f, -0.15f);
                    lacetVise = -14f;
                    tangageVise = 10f;
                    distanceVisee = Mathf.Max(distanceMin, 5.4f);
                    break;
                case AngleCamera.ArriereCables:
                    lacetMaxPreset = 175f;
                    cible = new Vector3(-0.15f, 1.65f, 0.45f);
                    lacetVise = 148f;
                    tangageVise = 15f;
                    distanceVisee = 10.6f;
                    break;
                case AngleCamera.Dessus:
                    tangageMaxPreset = 64f;
                    cible = new Vector3(0.0f, 2.4f, 0.0f);
                    lacetVise = 14f;
                    tangageVise = 58f;
                    distanceVisee = 10.8f;
                    break;
                case AngleCamera.Cinematique:
                    cible = new Vector3(0.0f, 2.15f, 0.0f);
                    tangageVise = 13f;
                    distanceVisee = 10.4f;
                    break;
            }

            lacetVise = Mathf.Clamp(lacetVise, LacetMinEffectif, LacetMaxEffectif);
            tangageVise = Mathf.Clamp(tangageVise, tangageMin, TangageMaxEffectif);
            distanceVisee = Mathf.Clamp(distanceVisee, distanceMin, distanceMax);
            if (instantane) Sauter();
            PresetChange?.Invoke(AngleActuel);
        }

        // Mode photo : on peut faire le tour du PC et s'en approcher davantage.
        public void LimitesPhoto(bool libre)
        {
            lacetMax = libre ? 175f : 75f;
            tangageMin = libre ? -4f : 3f;
            tangageMax = libre ? 70f : 55f;
            distanceMin = libre ? 2.5f : 4f;
            if (!libre) { lacetMaxPreset = 0f; tangageMaxPreset = 0f; }
            lacetVise = Mathf.Clamp(lacetVise, LacetMinEffectif, LacetMaxEffectif);
            tangageVise = Mathf.Clamp(tangageVise, tangageMin, TangageMaxEffectif);
            distanceVisee = Mathf.Clamp(distanceVisee, distanceMin, distanceMax);
        }

        // Place la camera tout de suite sur ce qu'elle vise, sans glissement (changement de lieu).
        public void Sauter()
        {
            lacet = lacetVise;
            tangage = tangageVise;
            distance = distanceVisee;
            cibleLisse = cible;
            partRegard = 0f;
            finRegard = 0f;
            Placer();
        }

        // Lance le travelling cinematique d'ouverture (dolly-out progressif + balayage lent 4.5 deg/s).
        public void DemarrerIntro()
        {
            modeIntro = true;
            orbiteAuto = false;
            modeCinematique = false;
            debutIntro = Time.unscaledTime;
            cible = new Vector3(0.0f, 2.22f, 0f);
            lacet = lacetVise = -16f;
            tangage = tangageVise = 14f;
            distance = distanceVisee = 8.4f;
            Sauter();
        }

        // Revient a la vue de face (en quittant l'ecran titre).
        public void VueDeFace()
        {
            modeIntro = false;
            modeCinematique = false;
            lacetMaxPreset = 0f;
            tangageMaxPreset = 0f;
            cible = new Vector3(0.38f, 1.15f, 0f);
            lacetVise = 16f;
            tangageVise = 10f;
            distanceVisee = 14.6f;
            AngleActuel = AngleCamera.TroisQuarts;
        }

        void Update()
        {
            var souris = Mouse.current;
            if (modeIntro)
            {
                modeCinematique = false;
                float t = Mathf.Max(0f, Time.unscaledTime - debutIntro);
                float recul = Mathf.SmoothStep(8.4f, 11.4f, Mathf.Clamp01(t / 5.2f));
                lacetVise = -16f + 34f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 6.5f)) + 6f * Mathf.Sin(t * 0.22f);
                tangageVise = Mathf.Lerp(14f, 9.5f, Mathf.Clamp01(t / 5.0f));
                distanceVisee = recul;
                cible = new Vector3(0.0f, 2.22f, 0f);
            }
            else if (orbiteAuto)
            {
                modeCinematique = false;
                lacetVise = 17f + 7f * Mathf.Sin(Time.unscaledTime * 0.16f);
                tangageVise = 9f;
                distanceVisee = 11.2f;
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
                    modeCinematique = false;
                    Vector2 d = souris.delta.ReadValue();
                    lacetVise = Mathf.Clamp(lacetVise + d.x * sensibilite, LacetMinEffectif, LacetMaxEffectif);
                    tangageVise = Mathf.Clamp(tangageVise - d.y * sensibilite, tangageMin, TangageMaxEffectif);
                }

                float molette = souris.scroll.ReadValue().y;
                if (Mathf.Abs(molette) > 0.01f && !InterfaceAtelier.PointeurSurInterface(pos))
                {
                    modeCinematique = false;
                    distanceVisee = Mathf.Clamp(distanceVisee - Mathf.Sign(molette) * 0.9f, distanceMin, distanceMax);
                }
            }

            if (modeCinematique && !orbiteAuto)
            {
                lacetVise = 28f * Mathf.Sin(Time.unscaledTime * 0.32f);
                tangageVise = 13f + 5f * Mathf.Sin(Time.unscaledTime * 0.21f);
                distanceVisee = 10.2f + 0.9f * Mathf.Cos(Time.unscaledTime * 0.18f);
            }

            // Au clavier : fleches pour tourner, Page haut et bas pour zoomer (sauf pendant une saisie de texte).
            var clavier = Keyboard.current;
            if (clavier != null && !orbiteAuto && !modeIntro && !InterfaceAtelier.SaisieEnCours)
            {
                float pas = 70f * Time.unscaledDeltaTime;
                if (clavier.leftArrowKey.isPressed) { modeCinematique = false; lacetVise = Mathf.Clamp(lacetVise + pas, LacetMinEffectif, LacetMaxEffectif); }
                if (clavier.rightArrowKey.isPressed) { modeCinematique = false; lacetVise = Mathf.Clamp(lacetVise - pas, LacetMinEffectif, LacetMaxEffectif); }
                if (clavier.upArrowKey.isPressed) { modeCinematique = false; tangageVise = Mathf.Clamp(tangageVise + pas, tangageMin, TangageMaxEffectif); }
                if (clavier.downArrowKey.isPressed) { modeCinematique = false; tangageVise = Mathf.Clamp(tangageVise - pas, tangageMin, TangageMaxEffectif); }
                if (clavier.pageUpKey.isPressed) { modeCinematique = false; distanceVisee = Mathf.Clamp(distanceVisee - 6f * Time.unscaledDeltaTime, distanceMin, distanceMax); }
                if (clavier.pageDownKey.isPressed) { modeCinematique = false; distanceVisee = Mathf.Clamp(distanceVisee + 6f * Time.unscaledDeltaTime, distanceMin, distanceMax); }
            }

            // A la manette : stick droit pour tourner, gachettes pour zoomer.
            var manette = Gamepad.current;
            if (manette != null && !orbiteAuto && !modeIntro)
            {
                float dt = Time.unscaledDeltaTime;
                Vector2 stick = manette.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.02f)
                {
                    modeCinematique = false;
                    lacetVise = Mathf.Clamp(lacetVise - stick.x * 90f * dt, LacetMinEffectif, LacetMaxEffectif);
                    tangageVise = Mathf.Clamp(tangageVise - stick.y * 70f * dt, tangageMin, TangageMaxEffectif);
                }
                float zoom = manette.rightTrigger.ReadValue() - manette.leftTrigger.ReadValue();
                if (Mathf.Abs(zoom) > 0.05f) { modeCinematique = false; distanceVisee = Mathf.Clamp(distanceVisee - zoom * 6f * dt, distanceMin, distanceMax); }
            }

            // Si le joueur prend la camera en main, le regard automatique lui rend aussitot la main.
            if (glisse) finRegard = 0f;
            partRegard = Mathf.Lerp(partRegard, !orbiteAuto && !modeIntro && Time.unscaledTime < finRegard ? 1f : 0f, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            float k = 1f - Mathf.Exp(-(modeIntro ? 3.2f : 9.5f) * Time.unscaledDeltaTime);
            lacet = Mathf.Lerp(lacet, lacetVise, k);
            tangage = Mathf.Lerp(tangage, tangageVise, k);
            distance = Mathf.Lerp(distance, distanceVisee, k);
            cibleLisse = Vector3.Lerp(cibleLisse, cible, k);
            Placer();
        }

        void Placer()
        {
            var rotation = Quaternion.Euler(tangage, lacet, 0);
            // En intro, on centre la machine vitrine ; sur l'ecran titre, on decale a gauche pour laisser place au menu.
            Vector3 visee = modeIntro
                ? cibleLisse
                : orbiteAuto
                    ? new Vector3(0, 2.28f, 0) - rotation * Vector3.right * (1.47f * Mathf.Clamp(Screen.width / (float)Screen.height, 1.3f, 2.4f))
                    : Vector3.Lerp(cibleLisse, pointRegarde, partRegard * 0.75f);
            float recul = distance * (1f - 0.42f * partRegard);
            transform.position = visee - rotation * Vector3.forward * recul;
            transform.rotation = rotation;
            Decor.AdapterPourCamera(transform.position);
        }
    }
}
