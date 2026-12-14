using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Applique au jeu les reglages gardes dans les sauvegardes : langue, theme UI, taille du texte, qualite, ecran, couleurs.
    public static class Reglages
    {
        public static readonly float[] TaillesTexte = { 0.9f, 1f, 1.12f, 1.25f };
        public static readonly Color[] CouleursEclairage = { Palette.Accent, Palette.Valide, Palette.Or, Palette.Erreur, Palette.BlancMateriau };

        static PanelSettings panneau;
        static UniversalRenderPipelineAsset rendu;

        // Vrai quand les flux doivent se distinguer par leur forme et pas seulement par leur couleur.
        public static bool FormesRenforcees => Sauvegardes.Reglages.formesRenforcees;

        public static ThemeUi ThemeActuel => (ThemeUi)Mathf.Clamp(Sauvegardes.Reglages.themeUi, 0, 3);

        // A appeler une fois au lancement, avant de construire l'interface.
        public static void Initialiser(UIDocument document)
        {
            // On travaille sur des copies : modifier les originaux les changerait pour de bon dans le projet.
            panneau = Object.Instantiate(document.panelSettings);
            document.panelSettings = panneau;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset origine)
            {
                rendu = Object.Instantiate(origine);
                QualitySettings.renderPipeline = rendu;
            }
            var r = Sauvegardes.Reglages;
            Tr.Choisir(r.langue);
            Palette.AppliquerTheme((ThemeUi)Mathf.Clamp(r.themeUi, 0, 3));
            Formes.CouleurEclairage = CouleursEclairage[Mathf.Clamp(r.couleurEclairage, 0, CouleursEclairage.Length - 1)];
            AppliquerTexte();
            AppliquerQualite();
            AppliquerAffichage();
        }

        public static void ChoisirTheme(ThemeUi theme)
        {
            Sauvegardes.Reglages.themeUi = (int)theme;
            Sauvegardes.EnregistrerReglages();
            Palette.AppliquerTheme(theme);
            InterfaceAtelier.ToutReconstruire();
            InterfaceMenus.ToutReconstruire();
        }

        public static void AppliquerTexte()
        {
            if (panneau == null) return;
            // Agrandir le texte revient a dire a l'interface que l'ecran est plus petit.
            float taille = Mathf.Clamp(Sauvegardes.Reglages.tailleTexte, 0.8f, 1.4f);
            // Garde les deux colonnes accessibles aussi en 4:3 et en fenetre etroite.
            panneau.screenMatchMode = PanelScreenMatchMode.Expand;
            panneau.referenceResolution = new Vector2Int(Mathf.RoundToInt(1920f / taille), Mathf.RoundToInt(1080f / taille));
        }

        public static void AppliquerQualite()
        {
            int niveau = Mathf.Clamp(Sauvegardes.Reglages.qualite, 0, 2);
            if (rendu != null)
            {
                rendu.renderScale = niveau == 0 ? 0.8f : 1f;
                rendu.shadowDistance = niveau == 0 ? 0f : niveau == 1 ? 25f : 50f;
            }
            Ambiance.AppliquerQualite(niveau);
            var cam = Camera.main;
            if (cam == null) return;
            var donnees = cam.GetUniversalAdditionalCameraData();
            donnees.renderPostProcessing = niveau > 0;
            donnees.antialiasing = niveau == 0 ? AntialiasingMode.None : niveau == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        public static void ChoisirLangue(string langue)
        {
            Sauvegardes.Reglages.langue = langue;
            Sauvegardes.EnregistrerReglages();
            Tr.Choisir(langue);
            // Les textes construits une fois pour toutes doivent l'etre a nouveau.
            Glossaire.Oublier();
            Defis.Oublier();
            Succes.Oublier();
            Carriere.Oublier();
            Presets.Oublier();
        }

        public static void ChoisirCouleurEclairage(int index, Atelier atelier)
        {
            int idx = Mathf.Clamp(index, 0, CouleursEclairage.Length - 1);
            Sauvegardes.Reglages.couleurEclairage = idx;
            Sauvegardes.EnregistrerReglages();
            Color c = CouleursEclairage[idx];
            Formes.CouleurEclairage = c;
            if (atelier != null && atelier.StudioRgb != null)
                atelier.StudioRgb.DefinirCouleurPrincipale(c);
            atelier?.RafraichirModeles();
        }

        // Applique le vrai plein ecran exclusif (ExclusiveFullScreen) ou le mode fenetre 1600x900.
        // Force aussi le mode au demarrage pour ecraser un eventuel mode fenetre sans bordure memorise par une version precedente.
        public static void AppliquerAffichage()
        {
            if (Application.isEditor || Application.isBatchMode || ControleVisuel.Demande) return;
            var r = Sauvegardes.Reglages;
            if (r.pleinEcran)
            {
                var info = Screen.mainWindowDisplayInfo;
                int w = info.width > 0 ? info.width : Screen.currentResolution.width;
                int h = info.height > 0 ? info.height : Screen.currentResolution.height;
                if (w <= 0 || h <= 0) { w = 1920; h = 1080; }
                if (info.refreshRate.denominator > 0)
                    Screen.SetResolution(w, h, FullScreenMode.ExclusiveFullScreen, info.refreshRate);
                else
                    Screen.SetResolution(w, h, FullScreenMode.ExclusiveFullScreen);
            }
            else
            {
                Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            }
        }

        public static void BasculerPleinEcran()
        {
            var r = Sauvegardes.Reglages;
            r.pleinEcran = !r.pleinEcran;
            Sauvegardes.EnregistrerReglages();
            AppliquerAffichage();
        }
    }
}
