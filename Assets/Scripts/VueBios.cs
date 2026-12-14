using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Ecran du micrologiciel (BIOS/UEFI) V5 : garde l'esthetique UEFI iconique + resume OC/Undervolt + lien vers le Labo Overclock.
    public static class VueBios
    {
        static readonly Color Fond = new Color(0.03f, 0.09f, 0.2f, 0.97f);
        static readonly Color Cadre = new Color(0.35f, 0.6f, 0.95f, 0.55f);
        static FontAsset police;
        static bool policeCherchee;

        public static void Police(VisualElement e)
        {
            if (!policeCherchee)
            {
                policeCherchee = true;
                police = Resources.Load<FontAsset>("Polices/RobotoMono-SDF");
                if (police == null)
                    police = Ui.CreerPolice("Consolas", "Regular", "consola.ttf", "lucon.ttf", "cour.ttf", "DejaVuSansMono.ttf");
            }
            if (police != null) e.style.unityFontDefinition = new FontDefinition { fontAsset = police };
        }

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
            enTete.Add(Ui.Texte(Tr.T("Micrologiciel UEFI  ·  {0}", carte != null ? Tr.T(carte.nom) : "?"), 19, new Color(0.75f, 0.88f, 1f), true));
            enTete.Add(Ui.PetitBouton(Tr.T("Fermer"), fermer ?? (() => a.Ouvrir(Outil.Aucun))));
            p.Add(enTete);
            var infos = Ui.SansTroncature(Ui.Paragraphe(Tr.T("CPU : {0}  ·  RAM : {1} Go à {2} MHz", cpu != null ? cpu.nom : "?", ram != null ? ram.capaciteGo : 0, ReglagesBios.FrequenceReelle(ram, b))
                + (b.EstOverclocke ? "  ·  " + Tr.T("OC actif ({0:+#;-#;0} MHz / {1:+#;-#;0} mV / GPU {2}%)", b.cpuOffsetMhz, b.cpuUndervoltMv, b.gpuPowerLimitPct) : ""),
                13, b.EstOverclocke ? Palette.OrAccent : new Color(0.7f, 0.8f, 0.92f)));
            infos.style.marginBottom = 6;
            p.Add(infos);

            string profil = cpu != null && cpu.marque == "Intel" ? "XMP" : "EXPO";
            Rangee(p, Tr.T("Profil mémoire ({0})", profil),
                Tr.T("Sans ce profil, la DDR5 démarre à 4800 MHz au lieu de {0} MHz.", ram != null ? ram.frequence : 6000),
                new[] { Tr.T("Désactivé"), Tr.T("Activé") }, b.profilMemoire ? 1 : 0, i => a.ChangerBios(x => x.profilMemoire = i == 1));
            Rangee(p, Tr.T("Courbe des ventilateurs"),
                Tr.T("Silencieuse : calme. Performance : frais et plus audible."),
                new[] { Tr.T("Silencieuse"), Tr.T("Équilibrée"), Tr.T("Performance") }, Mathf.Clamp(b.courbe, 0, 2), i => a.ChangerBios(x => { x.courbe = i; x.courbeVentiloAgressive = false; }));
            bool second = c.Obtenir(Emplacement.StockageSecondaire) != null;
            Rangee(p, Tr.T("Disque de démarrage"),
                second ? Tr.T("Le système est sur le SSD. Chercher d'abord sur le second disque bloque le démarrage.")
                       : Tr.T("Le système est installé sur le SSD principal."),
                second ? new[] { Tr.T("SSD"), Tr.T("Second disque") } : new[] { Tr.T("SSD") }, Mathf.Min(b.disqueDemarrage, second ? 1 : 0), i => a.ChangerBios(x => x.disqueDemarrage = i));
            Rangee(p, Tr.T("Mode économie du processeur"),
                Tr.T("Limite le CPU à 60 % : moins de chaleur et de watts."),
                new[] { Tr.T("Non"), Tr.T("Oui") }, b.eco ? 1 : 0, i => a.ChangerBios(x => x.eco = i == 1));

            var bas = Ui.Ligne();
            bas.style.flexWrap = Wrap.Wrap;
            bas.style.marginTop = 8;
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

            if (redemarrer == null)
            {
                var ocBtn = Ui.BoutonPicto("overclock", Tr.T("Réglage fin OC / Undervolt"), () => a.Ouvrir(Outil.Overclock), false, 15);
                ocBtn.style.marginRight = 8;
                bas.Add(ocBtn);
            }

            var defaut = Ui.Bouton(Tr.T("Valeurs d'usine"), () => a.ChangerBios(x => { x.profilMemoire = true; x.courbe = 1; x.disqueDemarrage = 0; x.eco = false; x.ReinitialiserOC(); }));
            defaut.SetEnabled(!b.ParDefaut);
            bas.Add(defaut);
            p.Add(bas);
        }

        static void Rangee(VisualElement p, string titre, string aide, string[] options, int actuel, Action<int> choisir)
        {
            var rangee = new VisualElement();
            rangee.style.flexDirection = FlexDirection.Row;
            rangee.style.alignItems = Align.Center;
            rangee.style.paddingTop = rangee.style.paddingBottom = 6;
            rangee.style.borderBottomWidth = 1;
            rangee.style.borderBottomColor = new Color(0.35f, 0.6f, 0.95f, 0.22f);
            var textes = new VisualElement();
            textes.style.flexGrow = 1;
            textes.style.flexShrink = 1;
            textes.style.flexBasis = 0;
            textes.style.marginRight = 10;
            textes.Add(Ui.SansTroncature(Ui.Paragraphe(titre, 14, Color.white, true)));
            var detail = Ui.SansTroncature(Ui.Paragraphe(aide, 12, new Color(0.7f, 0.8f, 0.92f)));
            detail.style.marginTop = 1;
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
