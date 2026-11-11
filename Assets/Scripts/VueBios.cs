using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Ecran du micrologiciel (BIOS/UEFI) : fond bleu nuit, police a chasse fixe, quatre reglages qui comptent vraiment.
    public static class VueBios
    {
        static readonly Color Fond = new Color(0.03f, 0.09f, 0.2f, 0.97f);
        static readonly Color Cadre = new Color(0.35f, 0.6f, 0.95f, 0.5f);
        static FontAsset police;
        static bool policeCherchee;

        public static void Police(VisualElement e)
        {
            if (!policeCherchee)
            {
                policeCherchee = true;
                try { police = FontAsset.CreateFontAsset("Consolas", "Regular"); } catch (Exception) { police = null; }
            }
            if (police != null) e.style.unityFontDefinition = new FontDefinition { fontAsset = police };
        }

        // « fermer » et « redemarrer » : ce que font les deux sorties du BIOS quand il est ouvert ailleurs que dans l'atelier
        // (devant l'ecran du PC). Sans eux, le BIOS se ferme dans l'atelier et relance le banc d'essai.
        public static void Remplir(VisualElement p, Atelier a, Action fermer = null, Action redemarrer = null)
        {
            var c = a.Config;
            var b = c.Bios;
            p.style.backgroundColor = Fond;
            p.style.borderLeftColor = p.style.borderRightColor = p.style.borderTopColor = p.style.borderBottomColor = Cadre;
            Police(p);

            var carte = c.Obtenir(Emplacement.CarteMere);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var ram = c.Obtenir(Emplacement.Memoire);
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Texte(Tr.T("Micrologiciel UEFI  ·  {0}", carte != null ? Tr.T(carte.nom) : "?"), 20, new Color(0.75f, 0.88f, 1f), true));
            enTete.Add(Ui.PetitBouton(Tr.T("Fermer sans rien changer"), fermer ?? (() => a.Ouvrir(Outil.Aucun))));
            p.Add(enTete);
            var infos = Ui.Paragraphe(Tr.T("Processeur : {0}   Mémoire : {1} Go à {2} MHz", cpu != null ? cpu.nom : "?", ram != null ? ram.capaciteGo : 0, ReglagesBios.FrequenceReelle(ram, b)), 14, new Color(0.7f, 0.8f, 0.92f));
            infos.style.marginBottom = 8;
            p.Add(infos);

            string profil = cpu != null && cpu.marque == "Intel" ? "XMP" : "EXPO";
            Rangee(p, Tr.T("Profil mémoire ({0})", profil),
                Tr.T("Sans ce profil, la mémoire DDR5 démarre prudemment à 4800 MHz au lieu de {0} MHz : un peu moins d'images par seconde. Sur un vrai PC neuf, il faut l'activer soi-même.", ram != null ? ram.frequence : 6000),
                new[] { Tr.T("Désactivé"), Tr.T("Activé") }, b.profilMemoire ? 1 : 0, i => a.ChangerBios(x => x.profilMemoire = i == 1));
            Rangee(p, Tr.T("Courbe des ventilateurs"),
                Tr.T("Silencieuse : moins de bruit, quelques degrés de plus. Performance : plus frais, mais on l'entend."),
                new[] { Tr.T("Silencieuse"), Tr.T("Équilibrée"), Tr.T("Performance") }, b.courbe, i => a.ChangerBios(x => x.courbe = i));
            bool second = c.Obtenir(Emplacement.StockageSecondaire) != null;
            Rangee(p, Tr.T("Disque de démarrage"),
                second ? Tr.T("Le système est installé sur le SSD. Si le BIOS cherche d'abord sur le second disque, il ne trouve rien à démarrer.")
                       : Tr.T("Le système est installé sur le SSD, le seul disque de ce PC."),
                second ? new[] { Tr.T("SSD"), Tr.T("Second disque") } : new[] { Tr.T("SSD") }, Mathf.Min(b.disqueDemarrage, second ? 1 : 0), i => a.ChangerBios(x => x.disqueDemarrage = i));
            Rangee(p, Tr.T("Mode économie du processeur"),
                Tr.T("Limite la puissance du processeur à 60 % : il chauffe et consomme bien moins, et ne perd que quelques pourcents en jeu (davantage en calcul)."),
                new[] { Tr.T("Non"), Tr.T("Oui") }, b.eco ? 1 : 0, i => a.ChangerBios(x => x.eco = i == 1));

            var bas = Ui.Ligne();
            bas.style.marginTop = 10;
            var sortir = Ui.Bouton(Tr.T("Enregistrer et redémarrer"), () =>
            {
                if (redemarrer != null)
                {
                    Succes.Debloquer("bios", a);
                    redemarrer();
                    return;
                }
                bool allume = a.Banc.Etat != EtatBanc.Eteint;
                a.Ouvrir(Outil.Aucun);
                Succes.Debloquer("bios", a);
                if (allume) { a.Banc.Eteindre(); a.Banc.Allumer(); }
                else a.Dire(Tr.T("Réglages du BIOS enregistrés. Allume le PC pour voir leur effet."), Niveau.Ok);
            }, true);
            sortir.style.marginRight = 8;
            bas.Add(sortir);
            var defaut = Ui.Bouton(Tr.T("Valeurs conseillées"), () => a.ChangerBios(x => { x.profilMemoire = true; x.courbe = 1; x.disqueDemarrage = 0; x.eco = false; }));
            defaut.SetEnabled(!b.ParDefaut);
            bas.Add(defaut);
            p.Add(bas);
        }

        static void Rangee(VisualElement p, string titre, string aide, string[] options, int actuel, Action<int> choisir)
        {
            var rangee = new VisualElement();
            rangee.style.flexDirection = FlexDirection.Row;
            rangee.style.alignItems = Align.Center;
            rangee.style.paddingTop = rangee.style.paddingBottom = 7;
            rangee.style.borderBottomWidth = 1;
            rangee.style.borderBottomColor = new Color(0.35f, 0.6f, 0.95f, 0.2f);
            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexShrink = 1;
            textes.style.flexBasis = 0;
            textes.style.marginRight = 12;
            textes.Add(Ui.Paragraphe(titre, 15, Color.white, true));
            var detail = Ui.Paragraphe(aide, 12, new Color(0.7f, 0.8f, 0.92f));
            detail.style.marginTop = 2;
            textes.Add(detail);
            rangee.Add(textes);
            var choix = Ui.Onglets(options, actuel, choisir);
            choix.style.flexShrink = 0;
            choix.style.flexWrap = Wrap.NoWrap;
            rangee.Add(choix);
            p.Add(rangee);
        }
    }
}
