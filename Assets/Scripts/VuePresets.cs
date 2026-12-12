using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Galerie 2026 V5 : 10 configurations d'exposition pretes a l'emploi, explicitees piece par piece,
    // avec filtre par usage, chargement 1-clic dans l'atelier (avec preset RGB) ou comparaison directe avec son PC !
    public static class VuePresets
    {
        static int filtre; // 0 = Tous, 1 = Gaming, 2 = IA & Creation, 3 = Style & Compact
        static string selectionId;

        public static void Remplir(VisualElement p, Atelier a)
        {
            var enTete = Ui.EnTete("galerie", Tr.T("Galerie 2026 · {0} PC d'exposition", Presets.Liste.Count), () => a.Ouvrir(Outil.Aucun),
                Tr.T("Des configurations 2026 réelles et équilibrées : étudie chaque choix d'ingénieur, charge-les en 1 clic ou compare-les à ton PC."));
            enTete.style.flexShrink = 0;
            p.Add(enTete);

            var barre = Ui.OngletsPills(
                new[] { Tr.T("Tous (10)"), Tr.T("Gaming"), Tr.T("IA & Création"), Tr.T("Style, Silence & SFF") },
                filtre, i => { filtre = i; a.RafraichirInterface(); }, null, Palette.AccentIA);
            barre.style.flexShrink = 0;
            barre.style.marginBottom = 10;
            p.Add(barre);

            var scroll = Ui.Defilement();
            scroll.style.flexGrow = 1;
            scroll.style.flexBasis = 0;
            scroll.style.minHeight = 0;
            p.Add(scroll);
            var grille = Ui.GrilleSouple(10);
            scroll.contentContainer.Add(grille);

            foreach (var m in Presets.Liste)
            {
                if (!PasseFiltre(m)) continue;
                grille.Add(CartePreset(m, a));
            }
        }

        static bool PasseFiltre(ModelePC m)
        {
            switch (filtre)
            {
                case 1: return m.categorie == CategoriePreset.Esport || m.categorie == CategoriePreset.SweetSpot1440p || m.categorie == CategoriePreset.PathTracing4K || m.categorie == CategoriePreset.BudgetMalin || m.categorie == CategoriePreset.ExtremeUltime;
                case 2: return m.categorie == CategoriePreset.IALocaleDualGpu || m.categorie == CategoriePreset.Createur8K;
                case 3: return m.categorie == CategoriePreset.StationSilencieuse || m.categorie == CategoriePreset.MiniSff || m.categorie == CategoriePreset.VitrineBlanche;
                default: return true;
            }
        }

        static VisualElement CartePreset(ModelePC m, Atelier a)
        {
            var modele = m;
            bool ouvert = selectionId == modele.id;
            Color cCat = Presets.CouleurCategorie(modele.categorie);
            int prix = Presets.PrixEstime(modele);

            var carte = Ui.CarteVitree(cCat, true);
            carte.style.width = Length.Percent(48.8f);
            carte.style.minWidth = 340;
            carte.style.marginRight = Length.Percent(1.2f);
            carte.style.marginBottom = 10;

            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            tete.Add(Ui.Badge(modele.badgeCategorie, cCat, modele.objectif == Objectif.IA ? "ia" : "galerie"));
            tete.Add(Ui.Texte(Tr.Prix(prix), 20, Palette.OrAccent, true));
            carte.Add(tete);

            var titre = Ui.Texte(modele.nom, 18, Palette.Texte, true);
            titre.style.marginTop = 5;
            carte.Add(titre);
            var accroche = Ui.SansTroncature(Ui.Paragraphe(modele.accroche, 13, Palette.TexteDoux));
            accroche.style.marginTop = 2;
            carte.Add(accroche);

            // Pieces cles (CPU / GPU / RAM / Boitier)
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 6;
            if (modele.pieces != null)
            {
                foreach (var id in modele.pieces)
                {
                    var piece = Catalogue.Trouver(id);
                    if (piece == null) continue;
                    if (piece.emplacement == Emplacement.Processeur || piece.emplacement == Emplacement.CarteGraphique || piece.emplacement == Emplacement.Memoire || piece.emplacement == Emplacement.Boitier)
                        puces.Add(Ui.Puce(piece.genre, piece.emplacement == Emplacement.CarteGraphique ? cCat : Palette.TexteDoux));
                }
            }
            if (!string.IsNullOrEmpty(modele.secondeCarte))
                puces.Add(Ui.Puce(Tr.T("Dual-GPU"), Palette.AccentIA, true));
            if (!string.IsNullOrEmpty(modele.presetRgb))
                puces.Add(Ui.Puce("RGB : " + Tr.T(modele.presetRgb), Palette.Accent));
            carte.Add(puces);

            // Explications pedagogiques depliees
            if (ouvert)
            {
                var box = new VisualElement();
                box.style.marginTop = 8;
                box.style.paddingTop = 8;
                box.style.borderTopWidth = 1;
                box.style.borderTopColor = Ui.Trait;
                box.Add(Ui.SansTroncature(Ui.Paragraphe(modele.description, 12, Palette.Texte)));
                if (modele.explications != null)
                {
                    var tPourquoi = Ui.TitreSection(Tr.T("Pourquoi ces choix ?"), cCat);
                    tPourquoi.style.marginTop = 6;
                    box.Add(tPourquoi);
                    foreach (var ex in modele.explications)
                        box.Add(Ui.LignePoint(ex, cCat, Palette.TexteDoux));
                }
                carte.Add(box);
            }

            var actions = Ui.Ligne();
            actions.style.marginTop = 9;
            actions.style.flexWrap = Wrap.Wrap;
            var charger = Ui.BoutonPicto("jouer", Tr.T("Charger dans l'atelier"), () => a.ChargerPreset(modele), true, 14);
            charger.style.marginRight = 7;
            charger.style.marginBottom = 4;
            actions.Add(charger);
            var comparer = Ui.BoutonPicto("comparer", Tr.T("Comparer"), () => VueOutils.ComparerAvecPreset(modele, a), false, 14);
            comparer.style.marginRight = 7;
            comparer.style.marginBottom = 4;
            actions.Add(comparer);
            actions.Add(Ui.Ressort());
            actions.Add(VueMontage.Lien(ouvert ? Tr.T("Masquer") : Tr.T("Analyse"), () => { selectionId = ouvert ? null : modele.id; a.RafraichirInterface(); }));
            carte.Add(actions);
            return carte;
        }
    }
}
