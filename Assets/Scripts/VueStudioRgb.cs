using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Studio Esthetique RGB & Vitre V5 : panneau flottant compact qui laisse le PC 3D parfaitement visible
    // pour observer en direct les couleurs, effets RGB, luminosite, vitre laterale et presets esthetiques !
    public static class VueStudioRgb
    {
        static readonly (string nom, Color couleur)[] Nuancier =
        {
            ("Menthe", Palette.Hex("#63F5D0")),
            ("Cyan", Palette.Hex("#38BDF8")),
            ("Violet IA", Palette.Hex("#9E7BFF")),
            ("Magenta", Palette.Hex("#F472B6")),
            ("Ambre", Palette.Hex("#F59E0B")),
            ("Corail", Palette.Hex("#FF5E5B")),
            ("Émeraude", Palette.Hex("#34D399")),
            ("Glacier", Palette.Hex("#F1F5F9")),
        };

        public static void Remplir(VisualElement p, Atelier a)
        {
            var studio = a.StudioRgb;
            if (studio == null) return;

            p.Add(Ui.EnTete("rgb", Tr.T("Studio Esthétique RGB & Vitre"), () => a.Ouvrir(Outil.Aucun),
                Tr.T("Personnalise l'éclairage des ventilateurs, AIO, RAM, GPU, bureau et la vitre latérale en direct.")));

            // Ligne 1 : 6 Presets esthetiques 1-clic
            p.Add(Ui.TitreSection(Tr.T("Presets d'ambiance")));
            var presetsRow = Ui.Ligne();
            presetsRow.style.flexWrap = Wrap.Wrap;
            presetsRow.style.marginTop = 5;
            presetsRow.style.marginBottom = 8;
            foreach (var pr in StudioEsthetique.Presets)
            {
                var preset = pr;
                bool actif = string.Equals(studio.PresetActuel, preset.nom, StringComparison.OrdinalIgnoreCase);
                var b = new Button(() =>
                {
                    studio.AppliquerPreset(preset.nom);
                    if (a.Sons) a.Sons.Jouer(Sons.Type.RgbClic);
                    Succes.Debloquer("rgb-artiste", a);
                });
                Ui.Nettoyer(b);
                b.style.flexDirection = FlexDirection.Row;
                b.style.alignItems = Align.Center;
                Ui.Remplissage(b, 9, 5);
                Ui.Arrondir(b, 16);
                b.style.marginRight = 6;
                b.style.marginBottom = 5;
                b.style.backgroundColor = actif ? Palette.Alpha(preset.principale, 0.22f) : Ui.FondCarte;
                Ui.Border(b, actif ? 2 : 1, actif ? preset.principale : Ui.Trait);
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.style.width = dot.style.height = 11;
                dot.style.marginRight = 6;
                Ui.Arrondir(dot, 6);
                dot.style.backgroundColor = preset.mode == ModeRgb.Eteint ? Palette.Graphite : preset.principale;
                b.Add(dot);
                var lbl = Ui.Texte(Tr.T(preset.nom), 12, actif ? Palette.Texte : Palette.TexteDoux, true);
                lbl.pickingMode = PickingMode.Ignore;
                b.Add(lbl);
                presetsRow.Add(b);
            }
            p.Add(presetsRow);

            // Ligne 2 : Effet RGB + Vitre laterale
            var milieu = Ui.Ligne();
            milieu.style.flexWrap = Wrap.Wrap;
            milieu.style.marginBottom = 8;

            var blocMode = new VisualElement();
            blocMode.style.marginRight = 16;
            blocMode.style.marginBottom = 6;
            blocMode.Add(Ui.TitreSection(Tr.T("Effet lumineux")));
            var modes = Ui.Onglets(
                new[] { Tr.T("Fixe"), Tr.T("Respiration"), Tr.T("Arc-en-ciel"), Tr.T("Thermique"), Tr.T("Impulsion"), Tr.T("Éteint") },
                (int)studio.Mode, i =>
                {
                    studio.DefinirMode((ModeRgb)i);
                    if (a.Sons) a.Sons.Jouer(Sons.Type.RgbClic);
                    Succes.Debloquer("rgb-artiste", a);
                });
            modes.style.marginTop = 4;
            blocMode.Add(modes);
            milieu.Add(blocMode);

            var blocVitre = new VisualElement();
            blocVitre.style.marginBottom = 6;
            blocVitre.Add(Ui.TitreSection(Tr.T("Vitre latérale")));
            var vitres = Ui.Onglets(
                new[] { Tr.T("Claire"), Tr.T("Fumée"), Tr.T("Retirée") },
                (int)studio.Vitre, i =>
                {
                    studio.DefinirVitre((EtatVitre)i);
                    if (a.Sons) a.Sons.Jouer(Sons.Type.RgbClic);
                    Succes.Debloquer("vitre-ouverte", a);
                });
            vitres.style.marginTop = 4;
            blocVitre.Add(vitres);
            milieu.Add(blocVitre);
            p.Add(milieu);

            // Ligne 3 : Pastilles de couleurs principale / secondaire + curseur luminosite
            var bas = Ui.Ligne();
            bas.style.flexWrap = Wrap.Wrap;
            bas.style.alignItems = Align.Center;

            var col1 = new VisualElement();
            col1.style.marginRight = 14;
            col1.Add(Ui.TitreSection(Tr.T("Couleur principale")));
            var sw1 = Ui.Ligne();
            sw1.style.marginTop = 4;
            foreach (var (nomC, col) in Nuancier)
            {
                var c = col;
                bool sel = Vector4.Distance(c, studio.CouleurPrincipale) < 0.08f;
                var b = new Button(() =>
                {
                    studio.DefinirCouleurPrincipale(c);
                    if (a.Sons) a.Sons.Jouer(Sons.Type.RgbClic);
                    Succes.Debloquer("rgb-artiste", a);
                });
                Ui.Nettoyer(b);
                b.tooltip = Tr.T(nomC);
                b.style.width = b.style.height = 24;
                b.style.marginRight = 5;
                Ui.Arrondir(b, 12);
                b.style.backgroundColor = c;
                Ui.Border(b, sel ? 3 : 1, sel ? Palette.Texte : Ui.Trait);
                sw1.Add(b);
            }
            col1.Add(sw1);
            bas.Add(col1);

            var colLum = new VisualElement();
            colLum.style.flexGrow = 1;
            colLum.style.minWidth = 180;
            var teteLum = Ui.Ligne();
            teteLum.style.justifyContent = Justify.SpaceBetween;
            teteLum.Add(Ui.TitreSection(Tr.T("Luminosité LED")));
            var valLum = Ui.Texte(Mathf.RoundToInt(studio.Luminosite * 100f) + " %", 12, Palette.Accent, true);
            teteLum.Add(valLum);
            colLum.Add(teteLum);
            var slider = new Slider(0f, 1.4f) { value = studio.Luminosite };
            slider.style.marginTop = 2;
            slider.RegisterValueChangedCallback(evt =>
            {
                valLum.text = Mathf.RoundToInt(evt.newValue * 100f) + " %";
                studio.DefinirLuminosite(evt.newValue);
            });
            colLum.Add(slider);
            bas.Add(colLum);

            p.Add(bas);
        }
    }
}
