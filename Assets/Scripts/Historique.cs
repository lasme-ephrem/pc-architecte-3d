using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // Annuler et retablir les changements du montage (Ctrl+Z, Ctrl+Y).
    // Chaque changement garde une photo du montage precedent.
    public class Historique : MonoBehaviour
    {
        const int Limite = 60;

        readonly List<ConfigurationSauvee> passe = new List<ConfigurationSauvee>();
        readonly List<ConfigurationSauvee> futur = new List<ConfigurationSauvee>();
        ConfigurationSauvee dernier;
        bool enCours;
        Atelier atelier;

        public event Action Change;
        public bool PeutAnnuler => passe.Count > 0;
        public bool PeutRetablir => futur.Count > 0;

        void Awake() => atelier = GetComponent<Atelier>();

        void Start()
        {
            dernier = Sauvegardes.Copier("", atelier.Config);
            atelier.Config.Changee += _ => Noter();
        }

        void Noter()
        {
            if (enCours) return;
            if (dernier != null)
            {
                passe.Add(dernier);
                if (passe.Count > Limite) passe.RemoveAt(0);
            }
            futur.Clear();
            dernier = Sauvegardes.Copier("", atelier.Config);
            Change?.Invoke();
        }

        // Oublie tout (debut d'un defi, d'un guide, changement de profil...).
        public void Vider()
        {
            passe.Clear();
            futur.Clear();
            if (atelier != null) dernier = Sauvegardes.Copier("", atelier.Config);
            Change?.Invoke();
        }

        public void Annuler() => Deplacer(passe, futur, Tr.T("Annulé."));

        public void Retablir() => Deplacer(futur, passe, Tr.T("Rétabli."));

        void Deplacer(List<ConfigurationSauvee> depuis, List<ConfigurationSauvee> vers, string message)
        {
            if (depuis.Count == 0 || atelier.Panne.Actif) return;
            vers.Add(Sauvegardes.Copier("", atelier.Config));
            var etat = depuis[depuis.Count - 1];
            depuis.RemoveAt(depuis.Count - 1);
            enCours = true;
            Sauvegardes.Appliquer(etat, atelier.Config);
            enCours = false;
            dernier = Sauvegardes.Copier("", atelier.Config);
            atelier.Dire(message, Niveau.Conseil);
            Change?.Invoke();
        }
    }
}
