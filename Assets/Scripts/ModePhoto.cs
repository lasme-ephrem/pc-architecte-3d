using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCArchitecte
{
    // Mode photo : l'interface disparait, la camera tourne librement, Entree enregistre une image.
    public class ModePhoto : MonoBehaviour
    {
        public bool Actif { get; private set; }
        public bool Prise { get; private set; }      // vrai pendant l'image enregistree (l'aide se cache)
        public string Message { get; private set; }
        public event Action Change;

        Atelier atelier;

        void Awake() => atelier = GetComponent<Atelier>();

        public void Entrer()
        {
            if (Actif || atelier.Etat != EtatJeu.Atelier) return;
            atelier.Eclatee.Quitter();
            Actif = true;
            Message = null;
            atelier.Orbite?.LimitesPhoto(true);
            Change?.Invoke();
        }

        public void Quitter()
        {
            if (!Actif) return;
            Actif = false;
            atelier.Orbite?.LimitesPhoto(false);
            Change?.Invoke();
        }

        void Update()
        {
            if (!Actif || Prise) return;
            var clavier = Keyboard.current;
            var manette = Gamepad.current;
            bool declencher = (clavier != null && (clavier.enterKey.wasPressedThisFrame || clavier.spaceKey.wasPressedThisFrame || clavier.numpadEnterKey.wasPressedThisFrame))
                              || (manette != null && manette.buttonSouth.wasPressedThisFrame);
            if (declencher) StartCoroutine(Photographier());
            if (manette != null && manette.buttonEast.wasPressedThisFrame) Quitter();
        }

        IEnumerator Photographier()
        {
            Prise = true;
            Change?.Invoke();
            yield return null;
            yield return new WaitForEndOfFrame();
            string chemin = Path.Combine(Export.Dossier, "Photo PC Architecte " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
            ScreenCapture.CaptureScreenshot(chemin);
            yield return null;
            yield return null;
            Prise = false;
            Message = Tr.T("Photo enregistrée : {0}", chemin);
            Sauvegardes.Stats.photos++;
            Sauvegardes.EnregistrerStats();
            Succes.Debloquer("photographe", atelier);
            var sons = GetComponent<Sons>();
            if (sons) sons.Jouer(Sons.Type.Etoile);
            Change?.Invoke();
        }
    }
}
