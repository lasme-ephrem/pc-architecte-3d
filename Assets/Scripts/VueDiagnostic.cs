using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Panneau du bas V5 : tableau de bord de diagnostic a 5 onglets :
    // 0 Compatibilite & Optimisations (en 1 clic), 1 Goulot d'etranglement, 2 Jeux (12) & Creatif (4),
    // 3 Thermique & Bruit (par composant + raccourci Vision IR), 4 Electricite & TCO 5 ans / CO2.
    public static class VueDiagnostic
    {
        static ModeUpscaling upscaling = ModeUpscaling.Natif;

        public static void Remplir(InterfaceAtelier ui, Rapport rapport)
        {
            var config = ui.atelier.Config;
            ui.titreBas.text = Tr.T("Diagnostic");
            ui.titreScore.text = config.Objectif == Objectif.Gamer ? Tr.T("Aptitude jeu") : Tr.T("Aptitude IA");
            ui.texteScore.text = Tr.T("{0} / 100", rapport.score);
            ui.barreScore.style.width = Length.Percent(rapport.score);
            ui.barreScore.style.backgroundColor = rapport.erreurs > 0 ? Palette.Erreur : Palette.CouleurScore(rapport.score);
            ui.infoBas.text = rapport.Pret ? Tr.T("Montage vérifié") : rapport.complet ? Tr.T("Ce PC ne démarre pas encore") : Tr.T("Montage en cours");
            ui.infoBas.style.color = rapport.Pret ? Palette.Valide : rapport.erreurs > 0 ? Palette.Erreur : Palette.TexteDoux;

            ui.ongletsBas.Add(Ui.OngletsPills(
                new[] { Tr.T("Compatibilité"), Tr.T("Goulot"), Tr.T("Jeux & Créatif"), Tr.T("Thermique"), Tr.T("Énergie & TCO") },
                Mathf.Clamp(ui.ongletBas, 0, 4),
                i =>
                {
                    ui.ongletBas = i;
                    if (i > 0) ui.atelier.Tutoriel.SignalerDiagnosticConsulte();
                    ui.Rafraichir();
                },
                new[] { "valide", "goulot", "manette", "thermique", "carbone" }));

            var mesures = Mesures.Calculer(config, 25f, null, upscaling);
            switch (ui.ongletBas)
            {
                case 1: Goulot(ui.listeBas, config, mesures); break;
                case 2: Performances(ui, config, mesures); break;
                case 3: Chaleur(ui, config, mesures); break;
                case 4: Electricite(ui.listeBas, config, mesures, rapport); break;
                default:
                    Compatibilite(ui, config, rapport);
                    break;
            }
        }

        public static void Messages(VisualElement liste, Rapport rapport, bool exclureHarmonie = false)
        {
            foreach (var m in rapport.messages)
            {
                if (exclureHarmonie && !string.IsNullOrEmpty(rapport.noteHarmonie) && m.texte == rapport.noteHarmonie) continue;
                string prefixe = m.niveau == Niveau.Erreur ? Tr.T("Bloquant : ") : m.niveau == Niveau.Attention ? Tr.T("Attention : ") : "";
                liste.Add(Ui.LignePoint(prefixe + m.texte, InterfaceAtelier.Couleur(m.niveau), m.niveau == Niveau.Conseil ? Palette.TexteDoux : Palette.Texte));
            }
        }

        static void Vide(VisualElement liste, string texte) => liste.Add(Ui.LignePoint(texte, Palette.TexteDoux, Palette.TexteDoux));

        // ---- Onglet 0 : Compatibilite, harmonie esthetique et optimisations 1 clic
        static void Compatibilite(InterfaceAtelier ui, Configuration config, Rapport rapport)
        {
            var liste = ui.listeBas;
            Messages(liste, rapport, true);
            if (!string.IsNullOrEmpty(rapport.noteHarmonie))
            {
                var harm = Ui.Pilule(rapport.noteHarmonie, Palette.AccentIA, "rgb");
                harm.style.marginTop = 6;
                harm.style.alignSelf = Align.FlexStart;
                liste.Add(harm);
            }
            if (rapport.Pret && !ui.atelier.Panne.Actif && !ui.atelier.Tutoriel.Actif)
            {
                var opts = Diagnostic.OptimisationsRapides(config, 3);
                if (opts.Count > 0)
                {
                    var t = Ui.TitreSection(Tr.T("Optimisations rapides (1 clic)"), Palette.OrAccent);
                    Ui.Marges(t, 8, 0, 4, 0);
                    liste.Add(t);
                    foreach (var o in opts)
                    {
                        var opt = o;
                        var ligne = Ui.Ligne();
                        ligne.style.backgroundColor = Ui.FondCarte;
                        Ui.Remplissage(ligne, 8, 5);
                        Ui.Arrondir(ligne, 8);
                        Ui.Border(ligne, 1, Ui.Trait);
                        ligne.style.marginBottom = 4;
                        var txt = Ui.SansTroncature(Ui.Paragraphe(
                            Catalogue.Nom(opt.emplacement) + " → " + opt.proposee.nom + "  (" +
                            (opt.deltaScore >= 0 ? "+" : "") + opt.deltaScore + " pts, " +
                            (opt.deltaPrix >= 0 ? "+" : "") + Tr.Prix(opt.deltaPrix) + ")", 12, Palette.Texte, true));
                        txt.style.flexGrow = 1;
                        txt.style.flexBasis = 0;
                        txt.style.marginRight = 8;
                        ligne.Add(txt);
                        var appliquer = Ui.PetitBouton(Tr.T("Appliquer"), () =>
                        {
                            if (ui.atelier.Installer(opt.proposee))
                            {
                                ui.atelier.Config.FaireToutes();
                                ui.atelier.Dire(Tr.T("Optimisation appliquée : {0}.", opt.proposee.nom), Niveau.Ok);
                            }
                        }, true);
                        Ui.Remplissage(appliquer, 9, 4);
                        ligne.Add(appliquer);
                        liste.Add(ligne);
                    }
                }
            }
        }

        // ---- Onglet 1 : Analyseur de goulot d'etranglement CPU / GPU / RAM / PCIe / Thermique / Alim
        static void Goulot(VisualElement liste, Configuration config, Mesures m)
        {
            if (config.Obtenir(Emplacement.Processeur) == null || config.Obtenir(Emplacement.CarteGraphique) == null)
            {
                Vide(liste, Tr.T("Monte un processeur et une carte graphique pour analyser l'équilibre du PC."));
                return;
            }
            var g = m.goulot;
            Color cEq = Palette.CouleurScore(g.equilibrePct);
            liste.Add(Ui.JaugeDegradee(Tr.T("Équilibre CPU / GPU ({0})", g.facteurPrincipal), g.equilibrePct / 100f, g.equilibrePct + " %", cEq, Palette.Accent, 9));

            var pills = Ui.Ligne();
            pills.style.flexWrap = Wrap.Wrap;
            pills.style.marginTop = 6;
            void Pill(string txt, Color c, string pic)
            {
                var p = Ui.Pilule(txt, c, pic);
                p.style.marginRight = 6;
                p.style.marginBottom = 4;
                pills.Add(p);
            }
            if (g.goulotCpuPct > 2f) Pill(Tr.T("Frein CPU : {0} %", Mathf.RoundToInt(g.goulotCpuPct)), Palette.Attention, "cpu_badge");
            if (g.goulotGpuPct > 2f) Pill(Tr.T("Frein GPU : {0} %", Mathf.RoundToInt(g.goulotGpuPct)), Palette.Accent, "gpu_badge");
            if (g.limiteRam) Pill(Tr.T("RAM limitante"), Palette.Attention, "memoire");
            if (g.limitePcie) Pill(Tr.T("SSD bridé PCIe"), Palette.Attention, "stockage");
            if (g.limiteThermique) Pill(Tr.T("Throttling -{0}°C", Mathf.RoundToInt(g.penaliteThermiqueC)), Palette.Erreur, "thermique");
            Pill(Tr.T("Marge alim : {0} %", Mathf.RoundToInt(g.margeAlimPct)), g.margeAlimPct < 15f ? Palette.Attention : Palette.Valide, "alimentation");
            Pill(Tr.T("Rendement réel : {0} %", Mathf.RoundToInt(g.rendementCourbePct)), Palette.TexteDoux, "eclair");
            liste.Add(pills);

            if (!string.IsNullOrEmpty(g.explication))
            {
                var exp = Ui.SansTroncature(Ui.Paragraphe(g.explication, 13, Palette.Texte));
                exp.style.marginTop = 4;
                liste.Add(exp);
            }
        }

        // ---- Onglet 2 : 12 jeux (avec upscaling + 1% Low) + 4 benchmarks creatifs / ou IA locale
        static void Performances(InterfaceAtelier ui, Configuration config, Mesures m)
        {
            var liste = ui.listeBas;
            if (config.Objectif == Objectif.Gamer)
            {
                if (m.jeuxDetailles.Count == 0)
                {
                    Vide(liste, Tr.T("Monte un processeur et une carte graphique pour voir les 12 jeux et benchmarks créatifs."));
                    return;
                }
                var tete = Ui.Ligne();
                tete.style.flexWrap = Wrap.Wrap;
                tete.style.marginBottom = 6;
                tete.Add(Ui.Texte(Tr.T("{0} ({1} Hz) · Moy. 1440p : {2} FPS", m.ecran.definition, m.ecran.hertz, m.FpsMoyen1440p), 12, Palette.TexteDoux, true));
                tete.Add(Ui.Ressort());
                tete.Add(Ui.Onglets(new[] { Tr.T("Natif"), Tr.T("Qualité"), Tr.T("Équilibré"), Tr.T("Perf") }, (int)upscaling, i => { upscaling = (ModeUpscaling)i; ui.Rafraichir(); }));
                liste.Add(tete);

                var entrees = new List<EntreeBarre>();
                foreach (var j in m.jeuxDetailles)
                {
                    Color c = j.fpsEcran >= 120 ? Palette.Valide : j.fpsEcran >= 60 ? Palette.Accent : j.fpsEcran >= 35 ? Palette.Attention : Palette.Erreur;
                    entrees.Add(new EntreeBarre
                    {
                        libelle = j.nom,
                        valeur = j.fpsEcran,
                        valeurSecondaire = j.low1PctEcran,
                        texteValeur = Tr.T("{0} FPS (1%: {1})", j.fpsEcran, j.low1PctEcran),
                        sousDetail = j.categorie + (j.rayTracing ? " · RT" : "") + " · " + j.limite,
                        couleur = c
                    });
                }
                liste.Add(Ui.BarresHorizontales(entrees, 260f, 175, 132, 8));
            }
            else
            {
                if (m.ia.Count == 0)
                {
                    Vide(liste, Tr.T("Monte une carte graphique pour voir les performances IA et créatives."));
                    return;
                }
                var entrees = new List<EntreeBarre>();
                foreach (var l in m.ia)
                {
                    Color c = !l.seCharge ? Palette.Erreur : l.jetonsParSeconde >= 30 ? Palette.Valide : l.jetonsParSeconde >= 10 ? Palette.AccentIA : Palette.Attention;
                    entrees.Add(new EntreeBarre
                    {
                        libelle = Tr.T("{0} ({1} Go)", l.modele, Mathf.RoundToInt(l.tailleGo)),
                        valeur = l.seCharge ? l.jetonsParSeconde : 0f,
                        texteValeur = l.seCharge ? Tr.T("{0} tok/s", IA.Vitesse(l.jetonsParSeconde)) + (l.toutEnMemoireVideo ? "" : " (RAM)") : Tr.T("Trop lourd"),
                        couleur = c
                    });
                }
                liste.Add(Ui.BarresHorizontales(entrees, 110f, 175, 132, 8));
            }

            if (m.creatif.Count > 0)
            {
                var tCrea = Ui.TitreSection(Tr.T("Création & Productivité"), Palette.AccentIA);
                Ui.Marges(tCrea, 8, 0, 4, 0);
                liste.Add(tCrea);
                var barresCrea = new List<EntreeBarre>();
                foreach (var cr in m.creatif)
                {
                    barresCrea.Add(new EntreeBarre
                    {
                        libelle = cr.nom,
                        valeur = cr.scoreSur100,
                        texteValeur = cr.tempsSecondes > 0 ? Tr.T("{0}/100 ({1} s)", cr.scoreSur100, Mathf.RoundToInt(cr.tempsSecondes)) : cr.scoreSur100 + "/100",
                        couleur = Palette.AccentIA
                    });
                }
                liste.Add(Ui.BarresHorizontales(barresCrea, 100f, 175, 132, 7));
            }
        }

        // ---- Onglet 3 : Thermique par composant + bruit + acces Vision IR 3D
        static void Chaleur(InterfaceAtelier ui, Configuration config, Mesures m)
        {
            var liste = ui.listeBas;
            if (config.Obtenir(Emplacement.Boitier) == null)
            {
                Vide(liste, Tr.T("Choisis un boîtier pour estimer la chaleur et le bruit."));
                return;
            }
            var entete = Ui.Ligne();
            entete.style.flexWrap = Wrap.Wrap;
            entete.style.marginBottom = 6;
            entete.Add(Ui.Pilule(Tr.T("Aération {0}/100", m.aeration), m.aeration >= 70 ? Palette.Valide : Palette.Attention, "ventilation"));
            var pBruit = Ui.Pilule(Tr.T("{0} dB ({1})", Mathf.RoundToInt(m.bruitDb), Mesures.MotBruit(m.bruitDb)), m.bruitDb < 34 ? Palette.Valide : m.bruitDb < 40 ? Palette.Accent : Palette.Attention, "son");
            pBruit.style.marginLeft = 6;
            entete.Add(pBruit);
            if (m.throttlingThermique)
            {
                var pTh = Ui.Pilule(Tr.T("Throttling actif"), Palette.Erreur, "attention", true);
                pTh.style.marginLeft = 6;
                entete.Add(pTh);
            }
            entete.Add(Ui.Ressort());
            bool ir = ui.atelier.Thermique != null && ui.atelier.Thermique.Actif;
            entete.Add(Ui.BoutonPicto("thermique", ir ? Tr.T("Quitter IR 3D") : Tr.T("Vision IR 3D (T)"), () => ui.atelier.Thermique?.Basculer(), ir, 13));
            liste.Add(entete);

            if (config.Obtenir(Emplacement.Processeur) != null) liste.Add(Ui.JaugeThermique(Tr.T("Processeur (CPU)"), m.TempCpu));
            if (config.Obtenir(Emplacement.CarteGraphique) != null) liste.Add(Ui.JaugeThermique(Tr.T("Carte graphique (GPU)"), m.TempGpu));
            if (config.Obtenir(Emplacement.CarteGraphique2) != null) liste.Add(Ui.JaugeThermique(Tr.T("Seconde carte (GPU 2)"), m.TempGpu2));
            if (config.Obtenir(Emplacement.CarteMere) != null) liste.Add(Ui.JaugeThermique(Tr.T("Étage VRM"), m.TempVrm));
            if (config.Obtenir(Emplacement.Stockage) != null) liste.Add(Ui.JaugeThermique(Tr.T("SSD NVMe"), m.TempSsd));
            if (config.Obtenir(Emplacement.Memoire) != null) liste.Add(Ui.JaugeThermique(Tr.T("Mémoire DDR5"), m.TempRam));
            liste.Add(Ui.JaugeThermique(Tr.T("Air boîtier"), m.TempBoitier));
        }

        // ---- Onglet 4 : Electricite, note Eco, TCO 5 ans et empreinte carbone FR/UE
        static void Electricite(VisualElement liste, Configuration config, Mesures m, Rapport rapport)
        {
            var alim = config.Obtenir(Emplacement.Alimentation);
            var e = m.energie;
            var haut = Ui.Ligne();
            haut.style.flexWrap = Wrap.Wrap;
            haut.style.marginBottom = 6;
            Color cEco = e.noteEco == "A+" || e.noteEco == "A" ? Palette.Valide : e.noteEco == "B" || e.noteEco == "C" ? Palette.OrAccent : Palette.Attention;
            haut.Add(Ui.Pilule(Tr.T("Note Éco : {0}", string.IsNullOrEmpty(e.noteEco) ? "B" : e.noteEco), cEco, "carbone", true));
            var pTco = Ui.Pilule(Tr.T("TCO 5 ans : {0}", Tr.Prix(Mathf.RoundToInt(e.tco5Ans))), Palette.OrAccent, "prix");
            pTco.style.marginLeft = 6;
            haut.Add(pTco);
            var pCo2 = Ui.Pilule(Tr.T("{0} kg CO₂/an (FR) · {1} kg (UE)", Mathf.RoundToInt(e.co2KgAnnuelFr), Mathf.RoundToInt(e.co2KgAnnuelUe)), Palette.TexteDoux, "carbone");
            pCo2.style.marginLeft = 6;
            haut.Add(pCo2);
            liste.Add(haut);

            liste.Add(Ui.LigneJauge(Tr.T("Consommé par les pièces"), m.wattsComposants / 1000f, Palette.Accent, Tr.T("{0} W en charge", m.wattsComposants)));
            if (alim == null)
            {
                Vide(liste, Tr.T("Choisis une alimentation pour voir sa charge et la consommation à la prise."));
                return;
            }
            float charge = m.chargeAlimentation;
            Color couleur = charge > 1f ? Palette.Erreur : charge > 0.85f ? Palette.Attention : Palette.Valide;
            liste.Add(Ui.LigneJauge(Tr.T("Charge de l'alimentation"), charge, couleur, Tr.T("{0} % de {1} W", Mathf.RoundToInt(charge * 100f), alim.puissanceW), charge > 1f ? Palette.Erreur : Palette.Texte));
            liste.Add(Ui.LigneJauge(Tr.T("Tiré à la prise"), m.wattsPrise / 1100f, Palette.OrAccent, Tr.T("{0} W ({1}/an)", m.wattsPrise, Tr.Prix(Mathf.RoundToInt(e.coutElectriciteAnnuel))), null, 190, 170));
            liste.Add(Ui.SansTroncature(Ui.Paragraphe(Tr.T("Achat {0} + 5 ans d'électricité ({1} à {2} h/j) = {3} de coût total. Soit {4} kg de CO₂ sur 5 ans en France.",
                Tr.Prix(e.coutAchat), Tr.Prix(Mathf.RoundToInt(e.coutElectricite5Ans)), Mathf.RoundToInt(Mesures.HeuresParJour),
                Tr.Prix(Mathf.RoundToInt(e.tco5Ans)), Mathf.RoundToInt(e.co2Kg5AnsFr)), 12, Palette.TexteDoux)));
        }
    }
}
