using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Reglages du jeu, affiches dans le menu de pause.
    public static class VueReglages
    {
        public static void Ajouter(VisualElement contenu, Atelier atelier, Action rafraichir)
        {
            var r = Sauvegardes.Reglages;
            var sons = atelier.GetComponent<Sons>();

            contenu.Add(InterfaceMenus.Intertitre(Tr.T("Son")));
            contenu.Add(Curseur(Tr.T("Effets sonores"), r.volumeSons, v =>
            {
                r.volumeSons = v;
                sons.AppliquerVolumes();
            }, () => sons.Jouer(Sons.Type.Pose)));
            contenu.Add(Curseur(Tr.T("Musique d'ambiance"), r.volumeMusique, v =>
            {
                r.volumeMusique = v;
                sons.AppliquerVolumes();
            }, null));

            Choix(contenu, Tr.T("Langue"), new[] { "Français", "English" }, r.langue == "en" ? 1 : 0, i =>
            {
                Reglages.ChoisirLangue(i == 1 ? "en" : "fr");
                atelier.LangueChangee();
                rafraichir();
            });

            int taille = Mathf.Max(0, Array.IndexOf(Reglages.TaillesTexte, r.tailleTexte));
            Choix(contenu, Tr.T("Taille du texte"), new[] { Tr.T("Petit"), Tr.T("Normal"), Tr.T("Grand"), Tr.T("Très grand") }, taille, i =>
            {
                r.tailleTexte = Reglages.TaillesTexte[i];
                Sauvegardes.EnregistrerReglages();
                Reglages.AppliquerTexte();
                rafraichir();
            });

            Choix(contenu, Tr.T("Qualité de l'image"), new[] { Tr.T("Légère"), Tr.T("Équilibrée"), Tr.T("Belle") }, r.qualite, i =>
            {
                r.qualite = i;
                Sauvegardes.EnregistrerReglages();
                Reglages.AppliquerQualite();
                rafraichir();
            });

            Choix(contenu, Tr.T("Affichage"), new[] { Tr.T("Plein écran"), Tr.T("Fenêtre") }, r.pleinEcran ? 0 : 1, i =>
            {
                if ((i == 0) != r.pleinEcran) Reglages.BasculerPleinEcran();
                rafraichir();
            });

            Choix(contenu, Tr.T("Distinguer les flux par leur forme (utile si l'on confond les couleurs)"), new[] { Tr.T("Non"), Tr.T("Oui") }, r.formesRenforcees ? 1 : 0, i =>
            {
                r.formesRenforcees = i == 1;
                Sauvegardes.EnregistrerReglages();
                atelier.Comprendre.Redessiner();
                rafraichir();
            });

            // Couleur des lumieres du PC : cinq pastilles
            contenu.Add(InterfaceMenus.Intertitre(Tr.T("Couleur des lumières du PC")));
            var pastilles = Ui.Ligne();
            string[] noms = { Tr.T("Bleu"), Tr.T("Vert"), Tr.T("Ambre"), Tr.T("Corail"), Tr.T("Blanc") };
            for (int i = 0; i < Reglages.CouleursEclairage.Length; i++)
            {
                int index = i;
                bool choisie = r.couleurEclairage == i;
                var b = Ui.PetitBouton(noms[i], () =>
                {
                    Reglages.ChoisirCouleurEclairage(index, atelier);
                    rafraichir();
                }, false);
                b.style.marginRight = 6;
                b.style.borderBottomWidth = 5;
                b.style.borderBottomColor = Reglages.CouleursEclairage[i];
                if (choisie)
                {
                    b.style.backgroundColor = Reglages.CouleursEclairage[i];
                    b.style.color = Palette.Ombre;
                }
                pastilles.Add(b);
            }
            contenu.Add(pastilles);

            contenu.Add(InterfaceMenus.Intertitre(Tr.T("Raccourcis du clavier")));
            contenu.Add(Ui.Paragraphe(Tr.T("Tab : passer d'un bouton à l'autre  ·  Entrée : appuyer  ·  1 et 2 : Monter et Comprendre  ·  Flèches : tourner la vue  ·  Page haut et bas : zoomer  ·  Échap : ce menu"), 14, Palette.TexteDoux));
        }

        static void Choix(VisualElement contenu, string titre, string[] options, int actuel, Action<int> choisir)
        {
            contenu.Add(InterfaceMenus.Intertitre(titre));
            contenu.Add(Ui.Onglets(options, actuel, choisir));
        }

        static VisualElement Curseur(string nom, float valeur, Action<float> changer, Action essayer)
        {
            var ligne = Ui.Ligne();
            ligne.style.marginBottom = 6;
            var etiquette = Ui.Texte(nom, 15, Palette.Texte);
            etiquette.style.width = 200;
            ligne.Add(etiquette);
            var curseur = new Slider(0f, 1f) { value = valeur };
            curseur.style.flexGrow = 1;
            curseur.style.marginLeft = curseur.style.marginRight = 0;
            var pourcentage = Ui.Texte(Mathf.RoundToInt(valeur * 100f) + " %", 15, Palette.TexteDoux, true);
            pourcentage.style.width = 64;
            pourcentage.style.unityTextAlign = TextAnchor.MiddleRight;
            curseur.RegisterValueChangedCallback(evt =>
            {
                changer(evt.newValue);
                pourcentage.text = Mathf.RoundToInt(evt.newValue * 100f) + " %";
            });
            // On n'ecrit sur le disque et on ne fait entendre un essai qu'au relachement du curseur.
            curseur.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                Sauvegardes.EnregistrerReglages();
                essayer?.Invoke();
            });
            ligne.Add(curseur);
            ligne.Add(pourcentage);
            return ligne;
        }
    }
}
