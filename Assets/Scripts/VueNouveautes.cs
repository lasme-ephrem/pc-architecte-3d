using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Fenetre « Nouveautes de la version » affichee une seule fois apres une mise a jour,
    // et consultable a tout moment depuis l'accueil ou les Reglages.
    public static class VueNouveautes
    {
        public struct PointFort
        {
            public string picto;
            public string titre;
            public string detail;
            public Color couleur;
        }

        public static PointFort[] PointsFortsActuels() => new[]
        {
            new PointFort
            {
                picto = "jouer",
                titre = Tr.T("Introduction cinématique d'atelier"),
                detail = Tr.T("Travelling 3D sur la machine vitrine, signature sonore et écran d'entrée digne d'un vrai studio (toujours passable en un clic)."),
                couleur = Palette.Accent
            },
            new PointFort
            {
                picto = "profil",
                titre = Tr.T("Création de compte & Passeport d'Architecte"),
                detail = Tr.T("Accueil guidé à la première ouverture pour créer ton profil, choisir ta spécialité, ton thème et suivre ton temps passé à l'atelier."),
                couleur = Palette.OrAccent
            },
            new PointFort
            {
                picto = "telecharger",
                titre = Tr.T("Mises à jour automatiques intégrées"),
                detail = Tr.T("Détection en arrière-plan des nouvelles versions sur GitHub, téléchargement vérifié SHA-256 et installation avec redémarrage automatique."),
                couleur = Palette.Valide
            },
            new PointFort
            {
                picto = "son",
                titre = Tr.T("Nouvelle direction musicale douce & 14 ambiances"),
                detail = Tr.T("Musique par défaut « Atelier » entièrement recomposée (piano feutré, guitare douce, nappes velours) + 4 nouvelles ambiances calmes : Aurore Boréale, Brise d'Été, Nébuleuse Douce et Bibliothèque & Bois."),
                couleur = Palette.AccentIA
            }
        };

        public static VisualElement ConstruireModale(Action fermer)
        {
            var carte = Ui.CarteVitree(Palette.Accent);
            carte.style.width = 720;
            carte.style.maxWidth = Length.Percent(92);
            carte.style.maxHeight = Length.Percent(86);
            Ui.Remplissage(carte, 28, 24);
            Ui.Arrondir(carte, 16);

            var tete = Ui.Ligne();
            tete.style.justifyContent = Justify.SpaceBetween;
            var gauche = Ui.Ligne();
            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var crest = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                crest.style.width = crest.style.height = 44;
                crest.style.marginRight = 12;
                Ui.Arrondir(crest, 10);
                Ui.Border(crest, 1, Palette.Alpha(Palette.Accent, 0.5f));
                gauche.Add(crest);
            }
            var titres = Ui.Colonne();
            titres.Add(Ui.TitreSection(Tr.T("NOUVEAUTÉS · VERSION {0}", Application.version), Palette.Accent));
            titres.Add(Ui.Texte(Tr.T("Quoi de neuf dans PC Architecte ?"), 24, Palette.Texte, true));
            gauche.Add(titres);
            tete.Add(gauche);
            tete.Add(Ui.BoutonPicto("fermer", null, fermer, false, 15));
            carte.Add(tete);

            var def = Ui.Defilement();
            def.style.marginTop = 14;
            def.style.flexGrow = 1;
            foreach (var p in PointsFortsActuels())
            {
                var item = Ui.Carte(Color.clear);
                item.style.flexDirection = FlexDirection.Row;
                item.style.alignItems = Align.FlexStart;
                item.style.marginBottom = 8;
                Ui.Remplissage(item, 14, 12);
                var past = Ui.Pastille(p.picto, 40, Palette.Alpha(p.couleur, 0.18f), p.couleur);
                past.style.marginRight = 12;
                item.Add(past);
                var col = Ui.Colonne();
                col.style.flexGrow = 1;
                col.style.flexBasis = 0;
                col.Add(Ui.Texte(p.titre, 15, Palette.Texte, true));
                var d = Ui.SansTroncature(Ui.Paragraphe(p.detail, 13, Palette.TexteDoux));
                d.style.marginTop = 3;
                col.Add(d);
                item.Add(col);
                def.contentContainer.Add(item);
            }
            carte.Add(def);

            var pied = Ui.Ligne();
            pied.style.marginTop = 16;
            pied.style.justifyContent = Justify.SpaceBetween;
            pied.Add(Ui.Texte(Tr.T("Retrouve cet écran à tout moment dans Réglages > Système & MàJ."), 12, Palette.TexteDoux));
            pied.Add(Ui.BoutonPicto("valide", Tr.T("C'est parti !"), fermer, true, 15));
            carte.Add(pied);

            return carte;
        }
    }
}
