using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Studio IA Locale V5 : 17 modeles modernes (LLM 4B-671B + Image/Audio/Video),
    // fenetre de contexte KV-Cache (4K-128K), quantification, barre VRAM empilee (Poids + KV-Cache + Surcharge + RAM),
    // Prefill/Generation/TTFT, streaming en direct, calculateur ROI Cloud vs Local et machines de reference.
    public static class VueIA
    {
        static int familleFiltre;   // 0 = Tous, 1..4 = FamilleModeleIA
        static string modeleId = "qwen3-32b";
        static int precision = 2;   // indice dans IA.Precisions (16, 8, 4)
        static int contexteIndex = 1; // indice dans IA.Contextes (4K, 16K, 32K, 64K, 128K)
        static UsageIA usage = UsageIA.Discuter;
        static int heures = 1;      // indice dans IA.HeuresParJour (2, 8, 24)
        static int cloudIndex = 1;  // 0=40€, 1=120€, 2=250€ / mois
        static readonly float[] BudgetsCloud = { 40f, 120f, 250f };

        const string Exemple = "Un PC, c'est une équipe. Le processeur orchestre, la mémoire vive garde le travail actif, et la carte graphique multiplie des milliards de poids en parallèle. Pour un modèle local, tout tient en deux chiffres : la capacité VRAM (poids + KV-Cache du contexte) et la bande passante mémoire qui fixe le rythme des jetons par seconde. ";

        public static void Remplir(VisualElement p, Atelier a)
        {
            var c = a.Config;
            var modele = IA.TrouverModele(modeleId) ?? IA.Modeles[0];
            modeleId = modele.id;
            int bits = IA.Precisions[Mathf.Clamp(precision, 0, IA.Precisions.Length - 1)];
            int ctxTokens = IA.Contextes[Mathf.Clamp(contexteIndex, 0, IA.Contextes.Length - 1)];
            int parJour = IA.HeuresParJour[Mathf.Clamp(heures, 0, IA.HeuresParJour.Length - 1)];

            var bilan = IA.EvaluerModele(c, modele, bits, ctxTokens, usage, parJour);
            var roi = IA.CalculerRoi(c, BudgetsCloud[cloudIndex], parJour);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var ram = c.Obtenir(Emplacement.Memoire);
            var cpu = c.Obtenir(Emplacement.Processeur);

            var enTete = Ui.EnTete("couches", Tr.T("Studio IA Locale ({0} modèles 2026)", IA.Modeles.Count), () => a.Ouvrir(Outil.Aucun),
                Tr.T("Simule VRAM, KV-Cache, vitesse de génération et rentabilité face au Cloud sur ton propre PC."));
            enTete.style.flexShrink = 0;
            p.Add(enTete);

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexBasis = 0;
            corps.style.minHeight = 0;
            corps.style.flexShrink = 1;
            p.Add(corps);

            // ---- Colonne gauche : bibliotheque des 17 modeles + parametres
            var gauche = new VisualElement();
            gauche.style.width = 320;
            gauche.style.flexShrink = 0;
            gauche.style.minHeight = 0;
            gauche.style.marginRight = 16;
            corps.Add(gauche);

            var filtres = Ui.OngletsPills(new[] { Tr.T("Tous"), "LLM", Tr.T("Image"), Tr.T("Audio"), Tr.T("Vidéo") },
                familleFiltre, i => { familleFiltre = i; a.RafraichirInterface(); }, null, Palette.AccentIA);
            filtres.style.flexShrink = 0;
            filtres.style.marginBottom = 8;
            gauche.Add(filtres);

            var scrollModeles = Ui.Defilement();
            scrollModeles.style.flexGrow = 1;
            scrollModeles.style.flexBasis = 0;
            scrollModeles.style.minHeight = 0;
            gauche.Add(scrollModeles);

            foreach (var m in IA.Modeles)
            {
                if (familleFiltre > 0 && (int)m.famille != familleFiltre - 1) continue;
                var mod = m;
                bool sel = mod.id == modele.id;
                var b = new Button(() => { modeleId = mod.id; a.RafraichirInterface(); });
                Ui.Nettoyer(b);
                b.style.flexDirection = FlexDirection.Column;
                b.style.alignItems = Align.FlexStart;
                b.style.marginBottom = 5;
                b.style.flexShrink = 0;
                Ui.Remplissage(b, 10, 7);
                Ui.Arrondir(b, 9);
                Ui.Douceur(b);
                Color repos = sel ? Palette.Alpha(Palette.AccentIA, 0.2f) : Ui.FondCarte;
                b.style.backgroundColor = repos;
                Ui.Border(b, sel ? 2 : 1, sel ? Palette.AccentIA : Ui.Trait);
                b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = Ui.FondSurvol);
                b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);

                var tete = Ui.Ligne();
                tete.pickingMode = PickingMode.Ignore;
                tete.style.alignSelf = Align.Stretch;
                tete.style.justifyContent = Justify.SpaceBetween;
                var nomM = Ui.Texte(mod.nom, 13, Palette.Texte, true);
                nomM.pickingMode = PickingMode.Ignore;
                tete.Add(nomM);
                var tag = Ui.Badge(mod.estMoE ? "MoE" : IA.NomFamille(mod.famille), mod.famille == FamilleModeleIA.LLM ? Palette.AccentIA : Palette.Accent);
                tag.pickingMode = PickingMode.Ignore;
                tete.Add(tag);
                b.Add(tete);
                var sub = Ui.SansTroncature(Ui.Paragraphe(mod.editeur + " · " + Tr.T(mod.casUsage), 11, Palette.TexteDoux));
                sub.pickingMode = PickingMode.Ignore;
                sub.style.marginTop = 2;
                b.Add(sub);
                scrollModeles.contentContainer.Add(b);
            }

            // ---- Colonne centrale : controles KV-Cache / Quantification + barre VRAM empilee + KPIs + Demo live
            var centre = Ui.Defilement();
            centre.style.flexGrow = 1;
            centre.style.flexBasis = 0;
            centre.style.marginRight = 16;
            corps.Add(centre);
            var vue = centre.contentContainer;

            // Carte modele selectionne + parametres
            var carteParam = Ui.CarteVitree(Palette.AccentIA);
            carteParam.style.marginBottom = 10;
            var teteMod = Ui.Ligne();
            teteMod.style.justifyContent = Justify.SpaceBetween;
            teteMod.Add(Ui.Texte(modele.nom, 20, Palette.Texte, true));
            teteMod.Add(Ui.Pilule(Tr.T("{0} Go requis", Go(bilan.besoinGo)), bilan.toutEnVideo ? Palette.Valide : bilan.seCharge ? Palette.Attention : Palette.Erreur, "memoire", true));
            carteParam.Add(teteMod);
            carteParam.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T(modele.resume), 13, Palette.TexteDoux)));

            var ligneCtrl = Ui.Ligne();
            ligneCtrl.style.flexWrap = Wrap.Wrap;
            ligneCtrl.style.marginTop = 8;

            void Groupe(string titreG, string[] opts, int act, Action<int> cb)
            {
                var g = new VisualElement();
                g.style.marginRight = 12;
                g.style.marginBottom = 6;
                g.Add(Ui.TitreSection(titreG));
                var o = Ui.Onglets(opts, act, i => { cb(i); a.RafraichirInterface(); });
                o.style.marginTop = 4;
                g.Add(o);
                ligneCtrl.Add(g);
            }
            Groupe(Tr.T("Quantification"), new[] { "16 bits", "8 bits", "4 bits" }, precision, i => precision = i);
            if (modele.famille == FamilleModeleIA.LLM)
            {
                Groupe(Tr.T("Contexte (KV-Cache)"), new[] { "4K", "16K", "32K", "64K", "128K" }, contexteIndex, i => contexteIndex = i);
                Groupe(Tr.T("Usage"), new[] { Tr.T("Discuter"), Tr.T("Ajuster"), Tr.T("Entraîner") }, (int)usage, i => usage = (UsageIA)i);
            }
            Groupe(Tr.T("Calcul / jour"), new[] { "2 h", "8 h", "24 h" }, heures, i => heures = i);
            carteParam.Add(ligneCtrl);
            vue.Add(carteParam);

            if (gpu == null)
                vue.Add(Ui.Avertissement(Tr.T("Monte d'abord une carte graphique : sans elle, tout le modèle tourne sur le processeur, très lentement."), Palette.Attention));

            // Barre empilee de repartition memoire (Poids + KV-Cache + Surcharge)
            var blocVram = Ui.CarteVitree(Palette.Accent);
            blocVram.style.marginBottom = 10;
            blocVram.Add(Ui.TitreSection(Tr.T("Décomposition mémoire : Poids + KV-Cache + Surcharge ({0} Go)", Go(bilan.besoinGo)), Palette.Accent));
            var segments = new List<SegmentJauge>
            {
                new SegmentJauge { libelle = Tr.T("Poids du modèle"), valeur = bilan.poidsGo, couleur = Palette.AccentIA, texte = Tr.T("{0} Go", Go(bilan.poidsGo)) },
                new SegmentJauge { libelle = Tr.T("KV-Cache ({0}K)", ctxTokens / 1024), valeur = bilan.kvCacheGo, couleur = Palette.Accent, texte = Tr.T("{0} Go", Go(bilan.kvCacheGo)) },
                new SegmentJauge { libelle = Tr.T("Surcharge / contexte"), valeur = bilan.surchargeGo, couleur = Palette.OrAccent, texte = Tr.T("{0} Go", Go(bilan.surchargeGo)) }
            };
            if (bilan.dansViveGo > 0.05f)
                segments.Add(new SegmentJauge { libelle = Tr.T("Débordement RAM"), valeur = bilan.dansViveGo, couleur = Palette.Attention, texte = Tr.T("{0} Go", Go(bilan.dansViveGo)) });
            if (bilan.horsMemoireGo > 0.05f)
                segments.Add(new SegmentJauge { libelle = Tr.T("Manquant"), valeur = bilan.horsMemoireGo, couleur = Palette.Erreur, texte = Tr.T("{0} Go", Go(bilan.horsMemoireGo)) });
            var barreVram = Ui.BarreEmpilee(segments, 14, true);
            barreVram.style.marginTop = 6;
            blocVram.Add(barreVram);

            // Repartition physique sur GPU 1 / GPU 2 / RAM
            var phys = Ui.Ligne();
            phys.style.flexWrap = Wrap.Wrap;
            phys.style.marginTop = 8;
            if (gpu != null)
            {
                float g1 = bilan.parCarte.Count > 0 ? bilan.parCarte[0] : 0f;
                var p1 = Ui.Pilule(Tr.T("GPU 1 : {0} / {1} Go", Go(g1), gpu.vramGo), Palette.Accent, "gpu_badge");
                p1.style.marginRight = 6; p1.style.marginBottom = 4;
                phys.Add(p1);
            }
            if (gpu2 != null)
            {
                float g2 = bilan.parCarte.Count > 1 ? bilan.parCarte[1] : 0f;
                var p2 = Ui.Pilule(Tr.T("GPU 2 : {0} / {1} Go", Go(g2), gpu2.vramGo), Palette.AccentIA, "gpu_badge");
                p2.style.marginRight = 6; p2.style.marginBottom = 4;
                phys.Add(p2);
            }
            if (ram != null)
            {
                var pr = Ui.Pilule(Tr.T("RAM système : {0} / {1} Go", Go(bilan.dansViveGo), ram.capaciteGo), bilan.dansViveGo > 0.05f ? Palette.Attention : Palette.TexteDoux, "memoire");
                pr.style.marginBottom = 4;
                phys.Add(pr);
            }
            blocVram.Add(phys);
            vue.Add(blocVram);

            // Verdict clair
            string verdict;
            Color teinte;
            if (!bilan.seCharge)
            {
                verdict = Tr.T("Il manque {0} Go : réduis la quantification (4 bits), baisse le contexte ou ajoute une 2e carte graphique.", Go(bilan.horsMemoireGo));
                teinte = Palette.Erreur;
            }
            else if (bilan.toutEnVideo)
            {
                verdict = gpu2 != null && bilan.parCarte.Count > 1 && bilan.parCarte[1] > 0.01f
                    ? Tr.T("Réparti sur tes deux GPU ({0} Go VRAM) : tout tient en mémoire vidéo !", Mathf.RoundToInt(bilan.memoireVideoGo))
                    : Tr.T("100 % en mémoire vidéo : vitesse maximale, aucun transfert lent vers la RAM.");
                teinte = Palette.Valide;
            }
            else
            {
                verdict = Tr.T("{0} Go débordent en RAM système : le processeur prend le relais sur cette portion et ralentit fortement le débit.", Go(bilan.dansViveGo));
                teinte = Palette.Attention;
            }
            vue.Add(Ui.Avertissement(verdict, teinte));

            // Tuiles KPI (Vitesse generation, Prefill & TTFT, Conso / mois)
            var kpis = Ui.GrilleSouple(8);
            kpis.style.marginBottom = 8;
            VisualElement Kpi(string etiq, string val, string unit, string sub, string pic, Color col)
            {
                var t = Ui.TuileStat(etiq, val, unit, sub, pic, col);
                t.style.flexGrow = 1;
                t.style.flexBasis = 155;
                t.style.marginRight = 6;
                t.style.marginBottom = 6;
                return t;
            }
            if (modele.famille == FamilleModeleIA.LLM)
            {
                string vit = bilan.seCharge ? IA.Vitesse(bilan.jetonsParSeconde) : "—";
                kpis.Add(Kpi(Tr.T("Génération"), vit, "tok/s", bilan.seCharge ? Tr.T("~{0} mots/s", IA.Vitesse(bilan.jetonsParSeconde * 0.75f)) : Tr.T("Ne charge pas"), "eclair",
                    !bilan.seCharge ? Palette.Erreur : bilan.jetonsParSeconde >= 25 ? Palette.Valide : Palette.Accent));
                kpis.Add(Kpi(Tr.T("Lecture prompt"), bilan.seCharge ? Mathf.RoundToInt(bilan.prefillTokParSec).ToString() : "—", "tok/s",
                    bilan.seCharge ? Tr.T("TTFT : {0} s", bilan.ttftSecondes.ToString("0.0")) : "—", "horloge", Palette.AccentIA));
            }
            else
            {
                kpis.Add(Kpi(Tr.T("Temps de rendu"), bilan.seCharge ? bilan.tempsMediaSecondes.ToString("0.0") : "—", "s",
                    bilan.etiquetteVitesse, "studio_crea", bilan.seCharge ? Palette.Valide : Palette.Erreur));
            }
            kpis.Add(Kpi(Tr.T("Énergie calcul"), bilan.watts.ToString(), "W", Tr.T("{0}/mois ({1} h/j)", Tr.Prix(Mathf.RoundToInt(bilan.coutMensuel)), parJour), "prise", Palette.OrAccent));
            vue.Add(kpis);

            // Demonstration streaming live (LLM en mode Discuter)
            if (bilan.seCharge && modele.famille == FamilleModeleIA.LLM && usage == UsageIA.Discuter)
            {
                var demo = Ui.CarteVitree(Palette.Accent);
                demo.style.marginBottom = 8;
                demo.style.minHeight = 92;
                var tete = Ui.Ligne();
                var picto = Pictos.Creer("ia", 15, Palette.Accent);
                picto.style.marginRight = 7;
                tete.Add(picto);
                tete.Add(Ui.TitreSection(Tr.T("Réponse en temps réel ({0} tok/s)", IA.Vitesse(bilan.jetonsParSeconde)), Palette.Accent));
                demo.Add(tete);
                var texte = Ui.SansTroncature(Ui.Paragraphe("", 13, Palette.Texte));
                texte.style.marginTop = 5;
                demo.Add(texte);
                string exemple = Tr.T(Exemple);
                float debut = Time.unscaledTime;
                float cps = Mathf.Max(2f, bilan.jetonsParSeconde * 4f);
                texte.schedule.Execute(() =>
                {
                    int n = Mathf.FloorToInt((Time.unscaledTime - debut) * cps) % (exemple.Length + Mathf.CeilToInt(cps * 2f) + 1);
                    texte.text = exemple.Substring(0, Mathf.Min(n, exemple.Length)) + (n < exemple.Length ? " ▌" : "");
                }).Every(40);
                vue.Add(demo);
            }

            // ---- Colonne droite : Calculateur ROI Cloud vs Local + Machines de reference
            var droite = new VisualElement();
            droite.style.width = 340;
            droite.style.flexShrink = 0;
            corps.Add(droite);

            // Carte ROI Cloud API vs PC Local
            var carteRoi = Ui.CarteVitree(Palette.OrAccent);
            carteRoi.style.marginBottom = 10;
            var teteRoi = Ui.Ligne();
            var pRoi = Pictos.Creer("roi", 17, Palette.OrAccent);
            pRoi.style.marginRight = 7;
            teteRoi.Add(pRoi);
            teteRoi.Add(Ui.TitreSection(Tr.T("ROI · Cloud API vs PC Local"), Palette.OrAccent));
            carteRoi.Add(teteRoi);
            var selCloud = Ui.Onglets(new[] { "40 €/m", "120 €/m", "250 €/m" }, cloudIndex, i => { cloudIndex = i; a.RafraichirInterface(); });
            selCloud.style.marginTop = 6;
            carteRoi.Add(selCloud);

            var ligneRoi = Ui.Ligne();
            ligneRoi.style.marginTop = 8;
            ligneRoi.style.justifyContent = Justify.SpaceBetween;
            ligneRoi.Add(Ui.Texte(roi.moisAmortissement > 0f && roi.moisAmortissement < 240f
                ? Tr.T("Rentabilisé en {0} mois", Mathf.RoundToInt(roi.moisAmortissement))
                : Tr.T("Usage loisir / long terme"), 16, Palette.Valide, true));
            ligneRoi.Add(Ui.Badge((roi.economieMensuelle >= 0 ? "+" : "") + Tr.Prix(Mathf.RoundToInt(roi.economieMensuelle)) + "/m", roi.economieMensuelle > 0 ? Palette.Valide : Palette.Attention));
            carteRoi.Add(ligneRoi);
            var verdictRoi = Ui.SansTroncature(Ui.Paragraphe(roi.verdict, 12, Palette.TexteDoux));
            verdictRoi.style.marginTop = 4;
            carteRoi.Add(verdictRoi);
            droite.Add(carteRoi);

            // Machines de reference
            droite.Add(Ui.Texte(Tr.T("Face aux machines du marché"), 16, Palette.Texte, true));
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            defilement.style.marginTop = 6;
            droite.Add(defilement);
            var liste = defilement.contentContainer;
            var rapport = Diagnostic.Analyser(c);
            int milliardsRef = Mathf.Max(4, Mathf.RoundToInt(modele.milliardsParametres));
            liste.Add(Machine(Tr.T("Ton PC"), (gpu != null ? Tr.T("{0} Go VRAM", Mathf.RoundToInt(bilan.memoireVideoGo)) : Tr.T("sans GPU")) + (ram != null ? " · " + Tr.T("{0} Go RAM", ram.capaciteGo) : ""),
                rapport.prixTotal, bilan, true, null));
            foreach (var mRef in IA.Machines)
                liste.Add(Machine(mRef.nom, mRef.detail, mRef.prix, IA.PourMachine(mRef, milliardsRef, bits, usage, parJour), false, mRef.fiabilite));
            if (cpu != null && cpu.npu)
                liste.Add(Ui.Pilule(Tr.T("NPU intégré détecté sur {0}", cpu.nom), Palette.Accent, "cpu_badge"));
        }

        static string Go(float go) => go >= 10f ? Mathf.RoundToInt(go).ToString() : go.ToString("0.#");

        static VisualElement Machine(string nom, string detail, int prix, BilanIA bilan, bool joueur, string fiabilite)
        {
            var carte = Ui.CarteVitree(joueur ? Palette.Accent : (Color?)null);
            carte.style.flexShrink = 0;
            carte.style.marginBottom = 7;
            var tete = Ui.Ligne();
            tete.style.alignItems = Align.FlexStart;
            var n = Ui.SansTroncature(Ui.Paragraphe(nom, 13, Palette.Texte, true));
            n.style.flexGrow = 1;
            n.style.flexBasis = 0;
            n.style.marginRight = 6;
            tete.Add(n);
            tete.Add(Ui.Texte(Tr.Prix(prix), 14, Palette.OrAccent, true));
            carte.Add(tete);
            var d = Ui.SansTroncature(Ui.Paragraphe(detail, 11, Palette.TexteDoux));
            d.style.marginTop = 2;
            carte.Add(d);
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 5;
            if (!bilan.seCharge) puces.Add(Ui.Puce(Tr.T("ne tient pas"), Palette.Erreur));
            else
            {
                puces.Add(Ui.Puce(Tr.T("{0} tok/s", IA.Vitesse(bilan.jetonsParSeconde)), bilan.jetonsParSeconde >= 20 ? Palette.Valide : bilan.jetonsParSeconde >= 5 ? Palette.Accent : Palette.Attention));
                if (!bilan.toutEnVideo) puces.Add(Ui.Puce(Tr.T("déborde"), Palette.Attention));
                puces.Add(Ui.Puce(Tr.T("{0}/mois", Tr.Prix(Mathf.RoundToInt(bilan.coutMensuel))), Palette.TexteDoux));
            }
            carte.Add(puces);
            return carte;
        }
    }
}
