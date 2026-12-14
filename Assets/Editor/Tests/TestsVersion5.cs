using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace PCArchitecte.Tests
{
    // Suite complete de tests EditMode pour PC Architecte 5.0 "Edition Ultime".
    public class TestsVersion5
    {
        const string PcGamerV5 = "boitier-pano-noir alim-1000-atx31 cm-x870e cpu-9800x3d refroid-aio ram-32-7200 ssd-2-wd gpu-5080-flagship";
        const string PcBlancV5 = "boitier-pano-blanc alim-1000-blanc cm-x870-blanc cpu-9800x3d refroid-aio360-ecran-blanc ram-32-blanc ssd-2-wd gpu-5080-blanc";
        const string StationIaV5 = "boitier-grand alim-1300-titanium cm-x870e-creator cpu-9950x refroid-aio420 ram-128-2x64 ssd-4-samsung-pcie5 gpu-pro-5000";

        [SetUp]
        public void Preparer()
        {
            Tr.Choisir("fr");
            Sauvegardes.EcritureSuspendue = true;
            Carriere.Oublier();
            Presets.Oublier();
            Defis.Oublier();
            Glossaire.Oublier();
            Succes.Oublier();
            Palette.AppliquerTheme(ThemeUi.AtelierSombre);
        }

        [TearDown]
        public void Nettoyer()
        {
            Palette.AppliquerTheme(ThemeUi.AtelierSombre);
            Tr.Choisir("fr");
            Sauvegardes.EcritureSuspendue = false;
        }

        // ------------------------------------------------------------ 1. Catalogue 2026 & Export

        [Test]
        public void V5_Catalogue_PlusDe210PiecesValidesEtIndexPartage()
        {
            Assert.GreaterOrEqual(Catalogue.Pieces.Count, 210);
            Assert.AreEqual(Catalogue.Pieces.Count, Catalogue.Pieces.Select(p => p.id).Distinct().Count());
            for (int i = 0; i < Catalogue.Pieces.Count; i++)
            {
                var p = Catalogue.Pieces[i];
                Assert.Greater(p.prix, 0, p.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.fabricant), p.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.produit), p.id);
                if (p.emplacement == Emplacement.Processeur || p.emplacement == Emplacement.CarteGraphique)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(p.architecture), p.id + " : architecture");
                int num = Export.Numero(p);
                Assert.Greater(num, 0, p.id + " absent de Export.IndexPartage");
                if (i < 150) Assert.AreEqual(i + 1, num, "Index PCA1 historique modifie : " + p.id);
            }
            Assert.GreaterOrEqual(Catalogue.Pieces.Count(p => !string.IsNullOrWhiteSpace(p.architecture)), 180);
            Assert.GreaterOrEqual(Catalogue.Pieces.Count(p => !string.IsNullOrWhiteSpace(p.pointFort)), 180);
        }

        [Test]
        public void V5_Catalogue_ProfilsEsthetiquesEtFiltres()
        {
            Assert.GreaterOrEqual(Catalogue.Pieces.Count(p => p.EstBlanc), 15);
            Assert.GreaterOrEqual(Catalogue.Pieces.Count(p => p.EstCompact), 4);
            Assert.GreaterOrEqual(Catalogue.Pieces.Count(p => p.EstSilencieux), 4);
            Assert.GreaterOrEqual(Catalogue.Pieces.Count(p => p.EstPanoramique), 2);

            var c = new Configuration();
            try
            {
                FiltresCatalogue.SeulementCompatibles = false;
                FiltresCatalogue.SeulementDansBudget = false;
                FiltresCatalogue.ChoisirProfil("blanc");
                var blancs = FiltresCatalogue.Liste(Emplacement.Boitier, c, 0, out _);
                Assert.IsNotEmpty(blancs);
                Assert.IsTrue(blancs.All(p => p.EstBlanc));

                FiltresCatalogue.ChoisirProfil(null);
                FiltresCatalogue.ChoisirTri(TriCatalogue.RapportQualitePrix);
                var tries = FiltresCatalogue.Liste(Emplacement.CarteGraphique, c, 0, out _);
                Assert.Greater(tries.Count, 10);
                Assert.GreaterOrEqual(tries[0].RatioPerfPrix(Objectif.Gamer), tries[tries.Count - 1].RatioPerfPrix(Objectif.Gamer));
            }
            finally
            {
                FiltresCatalogue.ChoisirProfil(null);
                FiltresCatalogue.ChoisirTri(TriCatalogue.Conseille);
            }
        }

        [Test]
        public void V5_Export_AllerRetourPCA2AvecNouvellesPiecesV5()
        {
            var c = TestsRegles.Monter(PcBlancV5 + " ecran-27-480-oled");
            c.DefinirBudget(4499);
            c.DefinirSysteme("windows", true);
            string code = Export.Code(c);
            Assert.IsTrue(code.StartsWith("PCA2-"), code);

            var relu = new Configuration();
            Assert.IsNull(Export.Appliquer(code, relu));
            Assert.AreEqual(code, Export.Code(relu));
            Assert.AreEqual("boitier-pano-blanc", relu.Obtenir(Emplacement.Boitier)?.id);
            Assert.AreEqual("gpu-5080-blanc", relu.Obtenir(Emplacement.CarteGraphique)?.id);
            Assert.AreEqual("ecran-27-480-oled", relu.Obtenir(Emplacement.Ecran)?.id);
            Assert.AreEqual(4499, relu.Budget);
        }

        [Test]
        public void V5_Export_CodeHistoriquePCA1ResteLisible()
        {
            var ancien = TestsRegles.Monter("boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-double ram-32 ssd-2 gpu-5080");
            string code = Export.Code(ancien);
            Assert.IsTrue(code.StartsWith("PCA1-"), code);
            var relu = new Configuration();
            Assert.IsNull(Export.Appliquer(code, relu));
            Assert.AreEqual(code, Export.Code(relu));
        }

        // ------------------------------------------------------------ 2. Mesures, Goulot, Creatif, TCO, Temps

        [Test]
        public void V5_Mesures_DouzeJeuxEtHierarchyResolutionEt1PctLow()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var m = Mesures.Calculer(c);
            Assert.AreEqual(3, m.jeux.Count, "compatibilite V4 preservee");
            Assert.AreEqual(12, m.jeuxDetailles.Count);
            Assert.Greater(m.FpsMoyen1080p, 0);
            Assert.Greater(m.FpsMoyen1440p, 0);
            Assert.Greater(m.FpsMoyen4K, 0);
            Assert.GreaterOrEqual(m.FpsMoyen1080p, m.FpsMoyen1440p);
            Assert.GreaterOrEqual(m.FpsMoyen1440p, m.FpsMoyen4K);
            foreach (var j in m.jeuxDetailles)
            {
                Assert.IsFalse(string.IsNullOrEmpty(j.nom));
                Assert.Greater(j.fps1080p, 0, j.nom);
                Assert.LessOrEqual(j.low1Pct1080p, j.fps1080p, j.nom);
                Assert.LessOrEqual(j.low1Pct1440p, j.fps1440p, j.nom);
                Assert.LessOrEqual(j.low1Pct4K, j.fps4K, j.nom);
                Assert.GreaterOrEqual(j.fps1080p, j.fps4K, j.nom);
            }
        }

        [Test]
        public void V5_Mesures_UpscalingAugmenteLesImagesParSeconde()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var natif = Mesures.CalculerJeuxDetailles(c, ModeUpscaling.Natif);
            var qualite = Mesures.CalculerJeuxDetailles(c, ModeUpscaling.Qualite);
            var perf = Mesures.CalculerJeuxDetailles(c, ModeUpscaling.Performance);
            int idxCp = natif.FindIndex(j => j.rayTracing);
            Assert.GreaterOrEqual(idxCp, 0);
            Assert.Greater(qualite[idxCp].fps4K, natif[idxCp].fps4K);
            Assert.Greater(perf[idxCp].fps4K, qualite[idxCp].fps4K);
        }

        [Test]
        public void V5_Mesures_QuatreBenchmarksCreatifsValides()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var m = Mesures.Calculer(c);
            Assert.AreEqual(4, m.creatif.Count);
            foreach (var b in m.creatif)
            {
                Assert.IsFalse(string.IsNullOrEmpty(b.nom));
                Assert.That(b.scoreSur100, Is.InRange(1, 100), b.nom);
                Assert.Greater(b.tempsSecondes, 0f, b.nom);
            }
        }

        [Test]
        public void V5_Mesures_AnalyseGoulotDetecteEquilibreVsDesequilibre()
        {
            var equilibre = Mesures.Calculer(TestsRegles.Monter(PcGamerV5));
            var desequilibre = Mesures.Calculer(TestsRegles.Monter("boitier-grand alim-1200 cm-x870e cpu-7500f refroid-tour ram-16 ssd-1 gpu-5090"));
            Assert.NotNull(equilibre.goulot);
            Assert.NotNull(desequilibre.goulot);
            Assert.That(equilibre.goulot.equilibrePct, Is.InRange(0, 100));
            Assert.Greater(equilibre.goulot.equilibrePct, desequilibre.goulot.equilibrePct);
            Assert.IsFalse(string.IsNullOrEmpty(equilibre.goulot.explication));
            Assert.Greater(equilibre.goulot.rendementCourbePct, 75f);
        }

        [Test]
        public void V5_Mesures_CarteTemperaturesParComposantCoherente()
        {
            var c = TestsRegles.Monter(StationIaV5);
            c.Installer(Catalogue.Trouver("gpu-pro-4000"), Emplacement.CarteGraphique2);
            c.FaireToutes();
            var m = Mesures.Calculer(c);
            Assert.That(m.TempBoitier, Is.InRange(25f, 70f));
            Assert.That(m.TempCpu, Is.InRange(35f, 105f));
            Assert.That(m.TempGpu, Is.InRange(35f, 105f));
            Assert.That(m.TempGpu2, Is.InRange(35f, 105f));
            Assert.That(m.TempVrm, Is.InRange(30f, 110f));
            Assert.That(m.TempRam, Is.InRange(28f, 75f));
            Assert.That(m.TempSsd, Is.InRange(28f, 85f));
            Assert.That(m.TempAlim, Is.InRange(25f, 75f));
            Assert.AreEqual(m.TempCpu, m.TemperatureDe(Emplacement.Processeur), 0.01f);
            Assert.AreEqual(m.TempGpu, m.TemperatureDe(Emplacement.CarteGraphique), 0.01f);
            Assert.AreEqual(m.TempGpu2, m.TemperatureDe(Emplacement.CarteGraphique2), 0.01f);
        }

        [Test]
        public void V5_Mesures_TcoEtCarboneCoherents()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var m = Mesures.Calculer(c);
            Assert.NotNull(m.energie);
            Assert.AreEqual(Diagnostic.Analyser(c).prixTotal, m.energie.coutAchat);
            Assert.Greater(m.energie.coutElectricite5Ans, 0f);
            Assert.AreEqual(m.energie.coutAchat + m.energie.coutElectricite5Ans, m.energie.tco5Ans, 1f);
            Assert.Greater(m.energie.co2KgAnnuelFr, 0f);
            Assert.Greater(m.energie.co2KgAnnuelUe, m.energie.co2KgAnnuelFr, "mix electrique UE plus carbone que France");
            Assert.IsFalse(string.IsNullOrEmpty(m.energie.noteEco));
        }

        [Test]
        public void V5_Mesures_PrevisualiserPieceSansModifierLeMontage()
        {
            var c = TestsRegles.Monter("boitier-moyen alim-1000-atx31 cm-x870e cpu-9800x3d refroid-aio ram-32 ssd-2 gpu-5060");
            string avant = Export.Code(c);
            var apercu = Mesures.PrevisualiserPiece(c, Catalogue.Trouver("gpu-5080"));
            Assert.IsNull(apercu.refus);
            Assert.Greater(apercu.deltaFps1440p, 10);
            Assert.Greater(apercu.deltaPrix, 0);
            Assert.Greater(apercu.deltaWatts, 0);
            Assert.AreEqual(avant, Export.Code(c), "PrevisualiserPiece ne doit pas modifier le montage");
        }

        [Test]
        public void V5_Diagnostic_OptimisationsRapidesEtHarmonieEsthetique()
        {
            var blanc = TestsRegles.Monter(PcBlancV5);
            var rapBlanc = Diagnostic.Analyser(blanc);
            Assert.IsTrue(rapBlanc.Pret, string.Join(" | ", rapBlanc.messages.Select(x => x.texte)));
            Assert.IsFalse(string.IsNullOrWhiteSpace(rapBlanc.noteHarmonie));

            var modeste = TestsRegles.Monter("boitier-moyen alim-850 cm-b650-atx cpu-7500f refroid-tour ram-16 ssd-1 gpu-5060");
            var opts = Diagnostic.OptimisationsRapides(modeste, 3);
            Assert.IsNotEmpty(opts);
            foreach (var o in opts)
            {
                Assert.NotNull(o.proposee);
                Assert.Greater(o.deltaScore, 0);
                Assert.IsNull(Diagnostic.RaisonRefus(modeste, o.proposee, o.emplacement));
            }
        }

        [Test]
        public void V5_Conseiller_HuitUsagesTrioEtOptimisation()
        {
            Assert.AreEqual(8, Enum.GetValues(typeof(Usage)).Length);
            var trio = Conseiller.ProposerTrio(2600, Usage.Jeu1440);
            Assert.NotNull(trio.equilibre);
            Assert.NotNull(trio.econome);
            Assert.NotNull(trio.performanceMax);
            Assert.LessOrEqual(trio.econome.prix, trio.equilibre.prix);
            Assert.LessOrEqual(trio.equilibre.prix, trio.performanceMax.prix);

            foreach (Usage u in new[] { Usage.StreamingEsport, Usage.Creation3D, Usage.StationSilencieuse, Usage.CompactSFF })
            {
                var prop = Conseiller.Proposer(2800, u, out _);
                Assert.NotNull(prop, u.ToString());
                var c = new Configuration();
                c.Remplacer(prop.pieces, u == Usage.IA ? Objectif.IA : Objectif.Gamer, Finitions.Toutes);
                Assert.IsTrue(Diagnostic.Analyser(c).Pret, u.ToString());
            }

            var depart = TestsRegles.Monter("boitier-moyen alim-750-plat cm-b650-atx cpu-7500f refroid-tour ram-16 ssd-1 gpu-5060");
            var opt = Conseiller.Optimiser(depart, 500);
            Assert.NotNull(opt);
            Assert.GreaterOrEqual(opt.score, Diagnostic.Analyser(depart).score);
        }

        // ------------------------------------------------------------ 3. Studio IA Locale V5

        [Test]
        public void V5_IA_DixSeptModelesEtFamillesMultiples()
        {
            Assert.GreaterOrEqual(IA.Modeles.Count, 15);
            Assert.AreEqual(IA.Modeles.Count, IA.Modeles.Select(m => m.id).Distinct().Count());
            Assert.IsTrue(IA.Modeles.Any(m => m.famille == FamilleModeleIA.LLM));
            Assert.IsTrue(IA.Modeles.Any(m => m.famille == FamilleModeleIA.Image));
            Assert.IsTrue(IA.Modeles.Any(m => m.famille == FamilleModeleIA.Audio));
            Assert.IsTrue(IA.Modeles.Any(m => m.famille == FamilleModeleIA.Video));
        }

        [Test]
        public void V5_IA_KvCacheGranditAvecLeContexteEtDetailleVram()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var llm = IA.Modeles.First(m => m.famille == FamilleModeleIA.LLM && m.milliardsParametres >= 7 && m.milliardsParametres <= 16);
            var court = IA.EvaluerModele(c, llm, 4, 4096, UsageIA.Discuter, 2);
            var longCtx = IA.EvaluerModele(c, llm, 4, 131072, UsageIA.Discuter, 2);
            Assert.Greater(longCtx.kvCacheGo, court.kvCacheGo);
            Assert.AreEqual(court.besoinGo, court.poidsGo + court.kvCacheGo + court.surchargeGo, 0.1f);
            Assert.Greater(court.prefillTokParSec, 0f);
            Assert.Greater(court.ttftSecondes, 0f);
            Assert.Greater(court.jetonsParSeconde, 0f);

            var img = IA.Modeles.First(m => m.famille == FamilleModeleIA.Image);
            var resImg = IA.EvaluerModele(c, img);
            Assert.IsTrue(resImg.seCharge);
            Assert.Greater(resImg.tempsMediaSecondes, 0f);
        }

        [Test]
        public void V5_IA_CalculateurRoiCloudVsLocal()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var leger = IA.CalculerRoi(c, 40f, 2);
            var intensif = IA.CalculerRoi(c, 250f, 4);
            Assert.Greater(intensif.economieMensuelle, leger.economieMensuelle);
            Assert.Less(intensif.moisAmortissement, leger.moisAmortissement);
            Assert.Greater(intensif.economieSur3Ans, leger.economieSur3Ans);
            Assert.IsFalse(string.IsNullOrEmpty(intensif.verdict));
        }

        // ------------------------------------------------------------ 4. Mode Carriere

        [TestCase(PalierCarriere.Debutant)]
        [TestCase(PalierCarriere.Confirme)]
        [TestCase(PalierCarriere.Expert)]
        [TestCase(PalierCarriere.Legende)]
        public void V5_Carriere_ChaquePalierContientQuatreCommandesValides(PalierCarriere palier)
        {
            var liste = Carriere.PourPalier(palier);
            Assert.AreEqual(4, liste.Count, palier.ToString());
            foreach (var cmd in liste)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(cmd.nomClient), cmd.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(cmd.titre), cmd.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(cmd.histoire), cmd.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(cmd.indicePedagogique), cmd.id);
                Assert.Greater(cmd.budgetMax, 500, cmd.id);
                Assert.Greater(cmd.recompenseXp, 0, cmd.id);
            }
        }

        [Test]
        public void V5_Carriere_SeizeCommandesUniquesEtSeptRangs()
        {
            Assert.AreEqual(16, Carriere.Commandes.Count);
            Assert.AreEqual(16, Carriere.Commandes.Select(c => c.id).Distinct().Count());
            var rangs = Carriere.Rangs;
            Assert.AreEqual(7, rangs.Length);
            for (int i = 1; i < rangs.Length; i++)
                Assert.Greater(rangs[i].xpMin, rangs[i - 1].xpMin);
        }

        [Test]
        public void V5_Carriere_EvaluationCommandeReussiteEtEchec()
        {
            var debutant = Carriere.PourPalier(PalierCarriere.Debutant)[0];
            var vide = new Configuration();
            var echec = Carriere.Evaluer(debutant, vide);
            Assert.IsFalse(echec.reussie);
            Assert.AreEqual(0, echec.etoiles);
            Assert.AreEqual(0, echec.xpGagne);

            // Monte un PC repondant au premier client (etudiant en informatique, budget max 1750 €, score >= 52, 1 To, OS installe)
            var pc = TestsRegles.Monter("boitier-mini-aere alim-550 cm-a620 cpu-9600x refroid-tour ram-16 ssd-1-eco gpu-7700xt");
            pc.DefinirSysteme("linux", true);
            var ok = Carriere.Evaluer(debutant, pc);
            Assert.IsTrue(ok.reussie, string.Join(" | ", ok.criteres.Where(x => !x.rempli).Select(x => x.texte)));
            Assert.GreaterOrEqual(ok.etoiles, 1);
            Assert.Greater(ok.xpGagne, 0);
            Assert.IsFalse(string.IsNullOrEmpty(ok.commentaireClient));
        }

        [Test]
        public void V5_Carriere_ProgressionDesRangsEtDeblocagePaliers()
        {
            Assert.AreEqual(0, Carriere.RangPourXp(0).niveau);
            Assert.AreEqual(6, Carriere.RangPourXp(999999).niveau);
            Assert.AreEqual(1f, Carriere.ProgressionRang01(999999), 0.001f);
            Assert.IsTrue(Carriere.PalierDebloque(PalierCarriere.Debutant, 0, 0));
            Assert.IsFalse(Carriere.PalierDebloque(PalierCarriere.Legende, 0, 0));
            Assert.IsTrue(Carriere.PalierDebloque(PalierCarriere.Legende, 10000, 12));
        }

        // ------------------------------------------------------------ 5. Overclocking & Undervolting

        [TestCase("stock")]
        [TestCase("undervolt")]
        [TestCase("gaming")]
        [TestCase("extreme")]
        public void V5_Overclock_ChaquePresetEstCoherent(string presetId)
        {
            var preset = Overclock.TrouverPreset(presetId);
            Assert.AreEqual(presetId, preset.id);
            Assert.IsFalse(string.IsNullOrWhiteSpace(preset.nom));
            Assert.IsFalse(string.IsNullOrWhiteSpace(preset.description));
            var c = TestsRegles.Monter(PcGamerV5);
            var res = Overclock.Simuler(c, preset.reglages);
            Assert.That(res.scoreStabilite, Is.InRange(0, 100));
            Assert.Greater(res.wattsPriseFinal, 100);
            Assert.IsFalse(string.IsNullOrWhiteSpace(res.conseilIngenieur));
        }

        [Test]
        public void V5_Overclock_PresetsPhysiqueUndervoltVsExtreme()
        {
            Assert.AreEqual(4, Overclock.Presets.Count);
            var c = TestsRegles.Monter(PcGamerV5);
            var stock = Overclock.Simuler(c, Overclock.TrouverPreset("stock").reglages);
            var uv = Overclock.Simuler(c, Overclock.TrouverPreset("undervolt").reglages);
            var gaming = Overclock.Simuler(c, Overclock.TrouverPreset("gaming").reglages);
            var extreme = Overclock.Simuler(c, Overclock.TrouverPreset("extreme").reglages);

            Assert.AreEqual(100, stock.scoreStabilite);
            Assert.Less(uv.wattsPriseFinal, stock.wattsPriseFinal, "l'undervolt doit reduire la consommation");
            Assert.Less(uv.bruitFinalDb, stock.bruitFinalDb, "le profil undervolt silencieux doit reduire le bruit");
            var uvMemeVentilo = Overclock.Simuler(c, new ReglagesOC { cpuUndervoltMv = -25, gpuPowerLimitPct = 85, profilVentilo = ProfilVentiloOC.Equilibre });
            Assert.Less(uvMemeVentilo.tempCpuFinale, stock.tempCpuFinale, "l'undervolt a ventilation egale doit refroidir le CPU");
            Assert.Greater(gaming.gainFpsPct, 0f);
            Assert.Greater(extreme.wattsPriseFinal, stock.wattsPriseFinal);
            Assert.LessOrEqual(extreme.scoreStabilite, stock.scoreStabilite);
        }

        [Test]
        public void V5_Overclock_CrashPrevuEtCourbeStressTest()
        {
            var c = TestsRegles.Monter("boitier-mini alim-550 cm-a620 cpu-9950x refroid-bas ram-32 ssd-1 gpu-5080");
            var fou = new ReglagesOC { cpuOffsetMhz = 500, cpuUndervoltMv = -50, gpuPowerLimitPct = 120, gpuCoreOffsetMhz = 300, gpuVramOffsetMhz = 1500 };
            var res = Overclock.Simuler(c, fou);
            Assert.IsTrue(res.crashPrevu, "un OC excessif sur petit refroidisseur et carte A620 doit planter");
            Assert.AreEqual(RisqueInstabilite.Critique, res.risqueInstabilite);

            var ptFin = Overclock.EchantillonStress(0.99f, c, fou, res);
            Assert.IsFalse(ptFin.stabiliteOk);

            // Sur un bon PC stock : courbe de chauffe progressive sans crash
            var bon = TestsRegles.Monter(PcGamerV5);
            var stock = Overclock.TrouverPreset("stock").reglages;
            var debut = Overclock.EchantillonStress(0f, bon, stock);
            var milieu = Overclock.EchantillonStress(0.8f, bon, stock);
            Assert.Greater(milieu.tempCpuC, debut.tempCpuC);
            Assert.IsTrue(milieu.stabiliteOk);
            Assert.Greater(milieu.fanRpm, 300);

            var session = new SessionOverclock();
            session.AppliquerPreset("undervolt");
            session.DemarrerStress(bon);
            session.AvancerStress(bon, 25f);
            Assert.IsTrue(session.Termine);
            Assert.IsTrue(session.Reussi);
            Assert.IsFalse(session.Crash);
            Assert.IsNotEmpty(session.Historique);
        }

        [Test]
        public void V5_Overclock_IntegrationBiosEtSiliciumDeterministe()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            var q1 = Overclock.EvaluerSilicium(c.Obtenir(Emplacement.Processeur), c);
            var q2 = Overclock.EvaluerSilicium(c.Obtenir(Emplacement.Processeur), c);
            Assert.AreEqual(q1, q2);

            var uv = Overclock.TrouverPreset("undervolt").reglages;
            Overclock.AppliquerAuBios(c, uv);
            Assert.IsTrue(c.Bios.EstOverclocke || c.Bios.cpuUndervoltMv < 0);
            var relu = Overclock.DepuisBios(c.Bios);
            Assert.AreEqual(uv.cpuUndervoltMv, relu.cpuUndervoltMv);
            Assert.AreEqual(uv.gpuPowerLimitPct, relu.gpuPowerLimitPct);
        }

        // ------------------------------------------------------------ 6. Galerie 2026 (10 Presets) & 5 Vitrines

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void V5_Presets_ChaqueModele2026DemarreSansErreur(int index)
        {
            Assert.AreEqual(10, Presets.Liste.Count);
            var m = Presets.Liste[index];
            var nomsRgb = StudioEsthetique.Presets.Select(p => p.nom).ToHashSet();
            Assert.IsFalse(string.IsNullOrWhiteSpace(m.nom), m.id);
            Assert.IsFalse(string.IsNullOrWhiteSpace(m.description), m.id);
            Assert.IsNotEmpty(m.explications, m.id);
            Assert.Greater(Presets.PrixEstime(m), 500, m.id);
            Assert.IsTrue(nomsRgb.Contains(m.presetRgb), m.id + " presetRgb inconnu : " + m.presetRgb);

            var c = Presets.Assembler(m);
            var rap = Diagnostic.Analyser(c);
            Assert.IsTrue(rap.Pret, m.id + " ne demarre pas : " + string.Join(" | ", rap.messages.Select(x => x.texte)));
            Assert.AreEqual(0, rap.erreurs, m.id);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void V5_Vitrines_ChaqueMachineAccueilEstPrete(int index)
        {
            Assert.AreEqual(5, Atelier.NombreVitrines);
            var v = Atelier.AssemblerVitrine(index);
            var rap = Diagnostic.Analyser(v);
            Assert.IsTrue(rap.Pret, "Vitrine " + index + " : " + string.Join(" | ", rap.messages.Select(x => x.texte)));
            Assert.AreEqual(0, rap.erreurs, "Vitrine " + index);
            Assert.IsFalse(string.IsNullOrEmpty(Atelier.NomVitrine(index)));
            Assert.IsFalse(string.IsNullOrEmpty(Atelier.SousTitreVitrine(index)));
        }

        // ------------------------------------------------------------ 7. Succes, Glossaire, Quiz Examen

        [Test]
        public void V5_Succes_QuaranteSixSuccesUniquesAvecPictogrammesValides()
        {
            Assert.AreEqual(46, Succes.Liste.Count);
            Assert.AreEqual(46, Succes.Liste.Select(s => s.id).Distinct().Count());
            foreach (CategorieSucces cat in Enum.GetValues(typeof(CategorieSucces)))
                Assert.IsNotEmpty(Succes.PourCategorie(cat), cat.ToString());
            foreach (var s in Succes.Liste)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(s.titre), s.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(s.description), s.id);
                if (!string.IsNullOrEmpty(s.icone))
                    Assert.IsTrue(Pictos.Existe(s.icone), s.id + " icone manquante : " + s.icone);
            }
        }

        [Test]
        public void V5_Glossaire_SoixanteCinqTermesCategorisesEtRecherchables()
        {
            Assert.GreaterOrEqual(Glossaire.Termes.Count, 60);
            Assert.AreEqual(Glossaire.Termes.Count, Glossaire.Termes.Select(t => t.mot).Distinct().Count());
            foreach (CategorieGlossaire cat in Enum.GetValues(typeof(CategorieGlossaire)))
                Assert.IsNotEmpty(Glossaire.PourCategorie(cat), cat.ToString());
            var vram = Glossaire.Rechercher("VRAM");
            Assert.IsNotEmpty(vram);
            var oc = Glossaire.Rechercher("undervolt", CategorieGlossaire.Overclocking);
            Assert.IsNotEmpty(oc);
        }

        [Test]
        public void V5_ExamenArchitecte_QuinzeQuestionsEtGradesCoherents()
        {
            var banque = BibliothequeQuiz.BanqueExamen();
            Assert.GreaterOrEqual(banque.Count, 20);
            var exam = Quiz.CreerExamen(42);
            Assert.IsTrue(exam.estExamen);
            Assert.AreEqual(15, exam.questions.Count);
            for (int i = 0; i < 15; i++)
            {
                var q = exam.Courante;
                Assert.NotNull(q);
                Assert.AreEqual(3, q.reponses.Length);
                Assert.AreEqual(3, q.reponses.Distinct().Count(), q.texte);
                exam.Repondre(q.bonne);
                exam.Suivante();
            }
            Assert.IsTrue(exam.Termine);
            Assert.AreEqual(15, exam.bonnes);
            Assert.AreEqual(GradeExamen.Maitre, exam.Grade);
            Assert.IsTrue(exam.Certifie);

            Assert.AreEqual(GradeExamen.NonCertifie, BibliothequeQuiz.EvaluerGrade(5, 15));
            Assert.AreEqual(GradeExamen.Bronze, BibliothequeQuiz.EvaluerGrade(9, 15));
            Assert.AreEqual(GradeExamen.Argent, BibliothequeQuiz.EvaluerGrade(11, 15));
            Assert.AreEqual(GradeExamen.Or, BibliothequeQuiz.EvaluerGrade(13, 15));
            Assert.AreEqual(GradeExamen.Maitre, BibliothequeQuiz.EvaluerGrade(15, 15));
        }

        // ------------------------------------------------------------ 8. Visuels 3D, Setup, Themes, Pictos, Assets, Sauvegardes

        [Test]
        public void V5_VisionThermiqueEtStudioEsthetiqueEtSetupEtAudio()
        {
            var froid = VisionThermique.CouleurTemperature(25f);
            var chaud = VisionThermique.CouleurTemperature(90f);
            Assert.Greater(froid.b, froid.r, "25°C doit etre dans les tons froids");
            Assert.Greater(chaud.r, chaud.b, "90°C doit etre dans les tons chauds");

            Assert.AreEqual(6, StudioEsthetique.Presets.Length);
            Assert.AreEqual(6, StudioEsthetique.Presets.Select(p => p.nom).Distinct().Count());

            Assert.GreaterOrEqual(Setup.Catalogue.Count, 90);
            Assert.AreEqual(5, Setup.Ambiances.Length);
            Assert.AreEqual(14, Sons.Palettes.Length);
            Assert.AreEqual(Sons.Palettes.Length, Sons.Codes.Length);
            Assert.AreEqual(Sons.Palettes.Length, Sons.Descriptions.Length);
        }

        [Test]
        public void V5_DirectionMusicaleDouce_DefautEtQuatreNouvellesAmbiances()
        {
            string[] codesDoux = { "atelier", "aurore", "brise", "cosmos", "bibliotheque" };
            foreach (var code in codesDoux)
            {
                int idx = Array.IndexOf(Sons.Codes, code);
                Assert.GreaterOrEqual(idx, 0, "Palette musicale manquante : " + code);
                var donnees = Musique.Composer(idx, out int images);
                float duree = images / (float)Musique.Frequence;
                Assert.GreaterOrEqual(duree, 50f, code + " doit boucler sur au moins 50 secondes pour ne jamais lasser");
                Assert.Less(Mathf.Abs(donnees[0] - donnees[donnees.Length - 2]), 0.03f, code + " : raccord boucle gauche");
                Assert.Less(Mathf.Abs(donnees[1] - donnees[donnees.Length - 1]), 0.03f, code + " : raccord boucle droite");
            }
        }

        [TestCase(ThemeUi.AtelierSombre)]
        [TestCase(ThemeUi.StudioClair)]
        [TestCase(ThemeUi.CarboneNeon)]
        [TestCase(ThemeUi.Blueprint)]
        public void V5_ThemeUi_SAppliqueEtNotifie(ThemeUi theme)
        {
            Palette.AppliquerTheme(theme);
            Assert.AreEqual(theme, Palette.ThemeActuel);
            Assert.IsFalse(string.IsNullOrEmpty(Palette.NomTheme(theme)));
            Assert.IsFalse(string.IsNullOrEmpty(Palette.DescriptionTheme(theme)));
        }

        [TestCase("wallpaper_obsidian")]
        [TestCase("wallpaper_neural")]
        [TestCase("wallpaper_blueprint")]
        [TestCase("wallpaper_zen")]
        [TestCase("poster_atelier")]
        [TestCase("badge_architecte")]
        public void V5_VisuelsNanoBanana_ChargesEnHauteResolution(string visuel)
        {
            var tex = Resources.Load<Texture2D>("Visuels/" + visuel);
            Assert.NotNull(tex, "Asset Visuels manquant : " + visuel);
            Assert.GreaterOrEqual(tex.width, 512, visuel);
            Assert.GreaterOrEqual(tex.height, 512, visuel);
        }

        [Test]
        public void V5_PictosV5_TousPresentsEtValides()
        {
            foreach (var picto in new[] { "thermique", "overclock", "carriere", "client", "rgb", "academie", "galerie", "goulot",
                "reseau_vitesse", "studio_crea", "carbone", "etoile_vide", "couronne", "camera_angle", "eclair_oc", "theme", "wallpaper",
                "trophee", "cpu_badge", "gpu_badge" })
                Assert.IsTrue(Pictos.Existe(picto), "Pictogramme V5 manquant : " + picto);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void V5_StudioEsthetique_ChaquePresetRgbEstValide(int index)
        {
            Assert.AreEqual(6, StudioEsthetique.Presets.Length);
            var p = StudioEsthetique.Presets[index];
            Assert.IsFalse(string.IsNullOrWhiteSpace(p.nom));
            Assert.GreaterOrEqual(p.luminosite, 0f);
            if (p.mode != ModeRgb.Eteint) Assert.Greater(p.luminosite, 0f, p.nom);
        }

        [Test]
        public void V5_Sauvegarde_CompatibiliteAscendanteV4EtAllerRetourOC()
        {
            // JSON minimal façon V4 (sans champs OC/V5)
            const string jsonV4 = "{\"nom\":\"Ancien\",\"objectif\":\"Gamer\",\"budget\":2200,\"pieces\":[\"boitier-moyen\",\"alim-850\"]}";
            var relueV4 = JsonUtility.FromJson<ConfigurationSauvee>(jsonV4);
            Assert.NotNull(relueV4);
            Assert.AreEqual(100, relueV4.gpuPowerLimitPct);
            Assert.AreEqual(0, relueV4.cpuOffsetMhz);
            Assert.AreEqual(0, relueV4.cpuUndervoltMv);

            var c = TestsRegles.Monter(PcGamerV5);
            c.ChangerBios(b => { b.cpuOffsetMhz = 150; b.cpuUndervoltMv = -20; b.gpuPowerLimitPct = 90; b.gpuCoreOffsetMhz = 120; b.gpuVramOffsetMhz = 600; });
            var copie = new Configuration();
            Sauvegardes.Appliquer(Sauvegardes.Copier("OC Test", c), copie);
            Assert.AreEqual(150, copie.Bios.cpuOffsetMhz);
            Assert.AreEqual(-20, copie.Bios.cpuUndervoltMv);
            Assert.AreEqual(90, copie.Bios.gpuPowerLimitPct);
            Assert.AreEqual(120, copie.Bios.gpuCoreOffsetMhz);
            Assert.AreEqual(600, copie.Bios.gpuVramOffsetMhz);
        }

        // ------------------------------------------------------------ 9. Police unique D3D12 & Localisation bilingue V5

        [Test]
        public void V5_RenduWindows_Direct3D11ActifSansBugD3D12()
        {
            Assert.IsFalse(UnityEditor.PlayerSettings.GetUseDefaultGraphicsAPIs(UnityEditor.BuildTarget.StandaloneWindows64),
                "StandaloneWindows64 ne doit pas laisser l'API graphique en automatique (D3D12 corrompt l'atlas SDF au redimensionnement sous Unity 6000.7).");
            var apis = UnityEditor.PlayerSettings.GetGraphicsAPIs(UnityEditor.BuildTarget.StandaloneWindows64);
            Assert.NotNull(apis);
            Assert.GreaterOrEqual(apis.Length, 1);
            Assert.AreEqual(UnityEngine.Rendering.GraphicsDeviceType.Direct3D11, apis[0],
                "Direct3D11 doit etre l'API graphique principale sous Windows.");
        }

        [Test]
        public void V5_Police_AtlasUniqueD3D12EtGlyphesComplets()
        {
            var police = Ui.PoliceTexte;
            Assert.NotNull(police, "Ui.PoliceTexte ne doit pas etre null");
            string diag = $"family={police.faceInfo.familyName} pt={police.faceInfo.pointSize} mode={police.atlasPopulationMode} " +
                $"source={police.sourceFontFile?.name ?? "null"} size={police.atlasWidth}x{police.atlasHeight} pages={police.atlasTextureCount} multi={police.isMultiAtlasTexturesEnabled}";
            Assert.AreEqual(UnityEngine.TextCore.Text.AtlasPopulationMode.Dynamic, police.atlasPopulationMode,
                "Unity 6.7 ATG exige AtlasPopulationMode.Dynamic avec sourceFontFile | " + diag);
            Assert.NotNull(police.sourceFontFile, "sourceFontFile (Inter-Regular.ttf) doit etre embarque | " + diag);
            Assert.AreEqual(1, police.atlasTextureCount, "La police doit tenir sur un seul atlas (page 0) | " + diag);
            Assert.IsFalse(police.isMultiAtlasTexturesEnabled, "isMultiAtlasTexturesEnabled doit etre desactive | " + diag);
            Assert.GreaterOrEqual(police.atlasWidth, 2048, diag);
            Assert.GreaterOrEqual(police.atlasHeight, 2048, diag);

            // Verifier sur un clone en memoire que tous les caracteres FR/EN/techniques tiennent sur la seule page 0
            var essai = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset(police.sourceFontFile, 64, 6,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048,
                UnityEngine.TextCore.Text.AtlasPopulationMode.Dynamic, false);
            try
            {
                string echantillon = Ui.CaracteresPrecharges +
                    "PC Architecte 5.0 · Édition Ultime — 153 tests, 216 pièces, 4 436 €, 54 °C, 90/100, CO₂, Δ±≤≥≠≈•…«»“”‘’→←↑↓✓";
                Assert.IsTrue(essai.TryAddCharacters(echantillon, out string manquants, false), "Echec TryAddCharacters : " + manquants);
                Assert.IsEmpty(manquants ?? "", "Glyphes manquants dans Inter-Regular.ttf : " + manquants);
                Assert.AreEqual(1, essai.atlasTextureCount, "L'atlas 2048x2048 ne doit jamais deborder");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(essai);
            }
        }

        [Test]
        public void V5_PoliceUefi_AtlasUniqueConsolas()
        {
            var police = Resources.Load<UnityEngine.TextCore.Text.FontAsset>("Polices/RobotoMono-SDF");
            Assert.NotNull(police, "Police Polices/RobotoMono-SDF introuvable");
            Assert.AreEqual(UnityEngine.TextCore.Text.AtlasPopulationMode.Dynamic, police.atlasPopulationMode);
            Assert.NotNull(police.sourceFontFile, "sourceFontFile (RobotoMono-Regular.ttf) manquant");
            Assert.AreEqual(1, police.atlasTextureCount, "La police UEFI doit tenir sur une seule page d'atlas");
            Assert.IsFalse(police.isMultiAtlasTexturesEnabled);
            Assert.GreaterOrEqual(police.atlasWidth, 2048);
        }

        [Test]
        public void V5_GuideMasterclass_20EtapesAligneesCatalogueEtBilingue()
        {
            // 1. Toutes les pieces conseillees existent et forment un PC 2026 parfaitement valide (>= 85/100)
            var c = new Configuration();
            foreach (var id in Tutoriel.PiecesConseillees)
            {
                var piece = Catalogue.Trouver(id);
                Assert.NotNull(piece, "Piece conseille par le Guide introuvable : " + id);
                if (piece.emplacement == Emplacement.Refroidissement) c.FaireToutes();
                Assert.IsNull(Diagnostic.RaisonRefus(c, piece), "Piece du Guide refusee : " + id);
                c.Installer(piece);
            }
            c.FaireToutes();
            var rapport = Diagnostic.Analyser(c);
            Assert.IsTrue(rapport.Pret, "La configuration conseillee par le Guide doit demarrer sans erreur");
            Assert.GreaterOrEqual(rapport.score, 80, "La configuration du Guide doit atteindre au moins 80/100");

            // 2. Les 20 etapes couvrent les 4 phases, ne contiennent aucun libelle obsolete V2/V3/V4 et sont 100% traduites en EN
            var go = new GameObject("TestTutoriel");
            try
            {
                var tut = go.AddComponent<Tutoriel>();
                var etapesFr = tut.ConstruireListe(c, null);
                Assert.AreEqual(Tutoriel.TotalEtapes, etapesFr.Count);
                foreach (PhaseGuide ph in Enum.GetValues(typeof(PhaseGuide)))
                    Assert.IsTrue(etapesFr.Any(e => e.phase == ph), "Phase manquante dans le Guide : " + ph);

                string[] obsoletes = { "Tour moyenne aérée", "« Allumer le PC »", "Ouvrir un code" };
                foreach (var e in etapesFr)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(e.titre));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(e.texte));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(e.astuce), "Astuce manquante : " + e.titre);
                    Assert.IsTrue(Pictos.Existe(e.picto), "Picto Guide inconnu : " + e.picto);
                    if (!string.IsNullOrEmpty(e.pieceConseilleeId))
                        Assert.NotNull(Catalogue.Trouver(e.pieceConseilleeId), "ID piece Guide invalide : " + e.pieceConseilleeId);
                    foreach (var obs in obsoletes)
                        Assert.IsFalse((e.titre + " " + e.texte + " " + e.astuce).Contains(obs), "Texte obsolete dans le Guide : " + obs);
                }

                Tr.Choisir("en");
                var etapesEn = tut.ConstruireListe(c, null);
                var francais = new Regex("[éèêàùçœ]");
                var restes = new List<string>();
                foreach (var e in etapesEn)
                {
                    // Exclure les noms commerciaux francises (ex. « Gris ») qui viennent du catalogue produit
                    string corps = e.titre + " " + e.astuce + " " + (e.libelleAction ?? "");
                    if (francais.IsMatch(corps)) restes.Add(e.titre);
                }
                foreach (PhaseGuide ph in Enum.GetValues(typeof(PhaseGuide)))
                    if (francais.IsMatch(Tutoriel.NomPhase(ph))) restes.Add("Phase:" + ph);
                Assert.IsEmpty(restes, "Textes du Guide restes en francais en mode EN : " + string.Join(" | ", restes));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                Tr.Choisir("fr");
            }
        }

        [Test]
        public void V5_PanneMystere_CompatibleDualGpu()
        {
            var dual = Atelier.AssemblerVitrine(1);
            Assert.IsTrue(PanneMystere.Possible(dual), "La Panne mystere doit etre jouable sur une station Dual-GPU");
            Assert.IsTrue(dual.Concerne(Finition.CableCarteGraphique2));
        }

        [Test]
        public void V5_Traduction_ContenuV5EntierementTraduitEnAnglais()
        {
            Tr.Choisir("en");
            Carriere.Oublier();
            Presets.Oublier();
            Defis.Oublier();
            Glossaire.Oublier();
            Succes.Oublier();
            var francais = new Regex("[éèêàùçœ]");
            var restes = new List<string>();

            foreach (var cmd in Carriere.Commandes)
                if (francais.IsMatch(cmd.titre + cmd.metier + cmd.histoire + cmd.indicePedagogique)) restes.Add("Carriere:" + cmd.id);
            foreach (var r in Carriere.Rangs)
                if (francais.IsMatch(r.titre + r.titreDebloque)) restes.Add("Rang:" + r.titre);
            foreach (var m in Presets.Liste)
                if (francais.IsMatch(m.nom + m.accroche + m.description + string.Join("", m.explications))) restes.Add("Preset:" + m.id);
            foreach (var oc in Overclock.Presets)
                if (francais.IsMatch(oc.nom + oc.description)) restes.Add("OC:" + oc.id);
            foreach (var q in BibliothequeQuiz.BanqueExamen())
                if (francais.IsMatch(q.texte + string.Join("", q.reponses) + q.explication)) restes.Add("Exam:" + q.texte);
            foreach (ThemeUi t in Enum.GetValues(typeof(ThemeUi)))
                if (francais.IsMatch(Palette.NomTheme(t) + Palette.DescriptionTheme(t))) restes.Add("Theme:" + t);
            foreach (var a in Setup.Ambiances)
                if (francais.IsMatch(Tr.T(a))) restes.Add("Ambiance:" + a);
            for (int i = 0; i < Atelier.NombreVitrines; i++)
                if (francais.IsMatch(Atelier.NomVitrine(i) + Atelier.SousTitreVitrine(i))) restes.Add("Vitrine:" + i);
            foreach (var p in Catalogue.Pieces)
                if (francais.IsMatch(Tr.T(p.pointFort ?? "") + Tr.T(p.attention ?? ""))) restes.Add("PieceMeta:" + p.id);

            Assert.IsEmpty(restes, "Textes V5 restes en francais : " + string.Join(" | ", restes.Take(10)));
        }

        // ------------------------------------------------------------ 11. Experience 5.1 : Auto-Update GitHub, Intro, Compte & Nouveautes

        [Test]
        public void V5_MiseAJour_SemVerSecuriteEtAnalyseRelease()
        {
            Assert.AreEqual(0, MiseAJour.ComparerVersions("v5.1.0", "5.1.0"));
            Assert.AreEqual(1, MiseAJour.ComparerVersions("v5.2.0", "5.1.0"));
            Assert.AreEqual(1, MiseAJour.ComparerVersions("5.10.0", "5.2.9"));
            Assert.AreEqual(-1, MiseAJour.ComparerVersions("5.0.0", "5.1.0"));
            Assert.AreEqual(0, MiseAJour.ComparerVersions("v5.1.0-rc1", "5.1.0"));

            Assert.IsTrue(MiseAJour.UrlTelechargementAutorisee("https://github.com/lasme-ephrem/pc-architecte-3d/releases/download/v5.2.0/Installer.PC.Architecte.exe"));
            Assert.IsTrue(MiseAJour.UrlTelechargementAutorisee("https://objects.githubusercontent.com/github-production-release-asset/test.exe"));
            Assert.IsFalse(MiseAJour.UrlTelechargementAutorisee("http://github.com/lasme-ephrem/pc-architecte-3d/releases/download/v5.2.0/a.exe"));
            Assert.IsFalse(MiseAJour.UrlTelechargementAutorisee("https://evil.example.com/Installer.exe"));
            Assert.IsFalse(MiseAJour.UrlTelechargementAutorisee("https://github.com/autre-auteur/autre-repo/releases/download/v9/a.exe"));

            string hash = "0b6b8547bb8193d2f30c0089fe616298d74cd782ac6d6212c334550ca5eb427c";
            Assert.AreEqual(hash, MiseAJour.ExtraireSha256Texte(hash.ToUpperInvariant() + "  Installer PC Architecte.exe"));

            string json = @"{
                ""tag_name"": ""v5.2.0"",
                ""name"": ""PC Architecte 5.2.0"",
                ""body"": ""- Nouveaux composants\nSHA-256: " + hash + @""",
                ""html_url"": ""https://github.com/lasme-ephrem/pc-architecte-3d/releases/tag/v5.2.0"",
                ""published_at"": ""2026-12-20T18:00:00Z"",
                ""assets"": [
                    { ""name"": ""Installer.PC.Architecte.exe"", ""browser_download_url"": ""https://github.com/lasme-ephrem/pc-architecte-3d/releases/download/v5.2.0/Installer.PC.Architecte.exe"", ""size"": 58000000 },
                    { ""name"": ""Installer.PC.Architecte.exe.sha256"", ""browser_download_url"": ""https://github.com/lasme-ephrem/pc-architecte-3d/releases/download/v5.2.0/Installer.PC.Architecte.exe.sha256"", ""size"": 96 }
                ]
            }";
            var info = MiseAJour.AnalyserReponseRelease(json);
            Assert.NotNull(info);
            Assert.AreEqual("5.2.0", info.version);
            Assert.AreEqual("Installer.PC.Architecte.exe", info.nomFichierInstallateur);
            Assert.AreEqual(58000000, info.tailleOctets);
            Assert.AreEqual(hash, info.sha256Attendu);
            Assert.IsTrue(MiseAJour.UrlTelechargementAutorisee(info.urlInstallateur));
            Assert.IsTrue(MiseAJour.UrlTelechargementAutorisee(info.urlSha256));
        }

        [Test]
        public void V5_ExperienceShell_NouveautesSpecialitesEtSonsIntro()
        {
            Assert.IsTrue(Atelier.EstVitrine(EtatJeu.Intro));
            Assert.IsTrue(Atelier.EstVitrine(EtatJeu.AccueilCompte));
            Assert.IsTrue(Atelier.EstVitrine(EtatJeu.Titre));
            Assert.IsFalse(Atelier.EstVitrine(EtatJeu.Atelier));

            Assert.AreEqual(4, Sauvegardes.Specialites.Length);
            Assert.IsTrue(Enum.IsDefined(typeof(Sons.Type), Sons.Type.IntroSignature));
            Assert.IsTrue(Enum.IsDefined(typeof(Sons.Type), Sons.Type.SuccesToast));

            var pointsFr = VueNouveautes.PointsFortsActuels();
            Assert.GreaterOrEqual(pointsFr.Length, 4);
            foreach (var p in pointsFr)
            {
                Assert.IsTrue(Pictos.Existe(p.picto), "Picto Nouveautes inconnu : " + p.picto);
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.titre));
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.detail));
            }

            Tr.Choisir("en");
            var francais = new Regex("[éèêàùçœ]");
            var restes = new List<string>();
            foreach (var sp in Sauvegardes.Specialites)
                if (francais.IsMatch(Tr.T(sp))) restes.Add("Spec:" + sp);
            foreach (var p in VueNouveautes.PointsFortsActuels())
                if (francais.IsMatch(p.titre + " " + p.detail)) restes.Add("News:" + p.titre);
            Tr.Choisir("fr");
            Assert.IsEmpty(restes, "Textes 5.1 non traduits en EN : " + string.Join(" | ", restes));
        }

        [Test]
        public void V5_Installateur_SupporteModeMiseAJourSilencieuse()
        {
            string inst = System.IO.File.ReadAllText("Outils/installateur/Installateur.cs");
            Assert.IsTrue(inst.Contains("\"/maj\""), "Installateur.cs doit supporter /maj");
            Assert.IsTrue(inst.Contains("\"/pid\""), "Installateur.cs doit supporter /pid");
            Assert.IsTrue(inst.Contains("\"/relancer\""), "Installateur.cs doit supporter /relancer");

            string script = System.IO.File.ReadAllText("Outils/installateur/creer_installateur.ps1");
            Assert.IsTrue(script.Contains(".sha256"), "creer_installateur.ps1 doit produire un fichier .sha256");
            Assert.IsTrue(script.Contains("/win32manifest:"), "creer_installateur.ps1 doit embarquer un manifeste Windows 10/11");

            string manifeste = System.IO.File.ReadAllText("Outils/installateur/installateur.manifest");
            Assert.IsTrue(manifeste.Contains("{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"), "Le manifeste doit declarer Windows 10/11 pour desactiver PCA");
            Assert.IsTrue(manifeste.Contains("asInvoker"), "Le manifeste doit declarer asInvoker");
        }

        [Test]
        public void V5_PleinEcranExclusif_ActifDansProjetEtReglages()
        {
            Assert.AreEqual(FullScreenMode.ExclusiveFullScreen, UnityEditor.PlayerSettings.fullScreenMode,
                "PC Architecte doit utiliser le vrai plein ecran exclusif (ExclusiveFullScreen)");
            string reglages = System.IO.File.ReadAllText("Assets/Scripts/Reglages.cs");
            Assert.IsTrue(reglages.Contains("FullScreenMode.ExclusiveFullScreen"), "Reglages.cs doit appliquer ExclusiveFullScreen");
            Assert.IsFalse(reglages.Contains("FullScreenMode.FullScreenWindow"), "Reglages.cs ne doit plus utiliser FullScreenWindow");
        }

        static Material InitialiserFormesPourTest()
        {
            var baseRel = Resources.Load<Material>("BaseRelief");
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? (baseRel != null ? baseRel.shader : null);
            var mat = baseRel != null ? new Material(baseRel) : new Material(shader);
            Formes.Initialiser(mat, mat);
            return mat;
        }

        [Test]
        public void V5_Finitions_ReperesPrecisLibellesCourtsEtVisuelRangerCables()
        {
            var c = TestsRegles.Monter(PcGamerV5);
            // Pate thermique : le repere doit etre centre sur le socket (et non decale de 60 cm)
            float distPate = Vector3.Distance(ModelesFinitions.PositionRepere(Finition.PateThermique, c), ModelesPieces.PositionSocket);
            Assert.LessOrEqual(distPate, 0.25f, "PositionRepere(PateThermique) trop eloignee du CPU : " + distPate);

            // Vis carte graphique : le repere doit etre pres des vis d'equerre (-2.2, 2.39, 0.22)
            float distVisGpu = Vector3.Distance(ModelesFinitions.PositionRepere(Finition.VisCarteGraphique, c), new Vector3(-2.2f, 2.39f, 0.22f));
            Assert.LessOrEqual(distVisGpu, 0.35f, "PositionRepere(VisCarteGraphique) trop eloignee des vis : " + distVisGpu);

            // RangerCables doit construire une geometrie 3D cliquable (goulottes & sangles velcro)
            var mat = InitialiserFormesPourTest();
            var racine = new GameObject("TestRangerCables");
            try
            {
                ModelesFinitions.Construire(Finition.RangerCables, c, racine.transform);
                var rendus = racine.GetComponentsInChildren<Renderer>();
                Assert.GreaterOrEqual(rendus.Length, 4, "Finition.RangerCables doit construire des sangles/goulottes 3D visibles");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(racine);
                UnityEngine.Object.DestroyImmediate(mat);
            }

            // Chaque finition doit avoir un libelle court distinct et traduit en anglais
            Tr.Choisir("en");
            var francais = new Regex("[éèêàùçœ]");
            var nonTraduits = new List<string>();
            foreach (var f in Finitions.Toutes)
            {
                string lib = ModelesFinitions.LibelleCourt(f);
                Assert.IsFalse(string.IsNullOrWhiteSpace(lib), "LibelleCourt vide pour " + f);
                if (francais.IsMatch(lib)) nonTraduits.Add(f + ":" + lib);
            }
            Tr.Choisir("fr");
            Assert.IsEmpty(nonTraduits, "LibelleCourt non traduits en EN : " + string.Join(" | ", nonTraduits));
        }

        [Test]
        public void V5_DecorArriere_SepareMurEtMasqueEnVueCables()
        {
            var mat = InitialiserFormesPourTest();
            var racine = new GameObject("TestDecorArriere");
            try
            {
                Decor.Construire(racine.transform);
                Assert.GreaterOrEqual(Decor.NombreMursArriere, 1, "Le mur arriere doit etre separe de l'etabli pour la vue ArriereCables");

                // Camera devant le PC : mur arriere visible
                Decor.AdapterPourCamera(new Vector3(0f, 2.2f, -10f));
                Assert.IsTrue(Decor.MurArriereVisible, "Le mur arriere doit etre visible depuis l'avant");

                // Camera derriere le PC (preset ArriereCables / F5) : mur arriere masque, etabli conserve
                Decor.AdapterPourCamera(new Vector3(-4.5f, 4.4f, 7.3f));
                Assert.IsFalse(Decor.MurArriereVisible, "Le mur arriere doit se masquer quand la camera passe derriere le PC");

                int rendusActifs = 0;
                foreach (var r in racine.GetComponentsInChildren<MeshRenderer>(false))
                    if (r.gameObject.activeInHierarchy) rendusActifs++;
                Assert.GreaterOrEqual(rendusActifs, 1, "L'etabli doit rester visible quand le mur arriere est masque");

                // Retour a l'avant : le mur reapparait
                Decor.AdapterPourCamera(new Vector3(0f, 2.2f, -10f));
                Assert.IsTrue(Decor.MurArriereVisible);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(racine);
                UnityEngine.Object.DestroyImmediate(mat);
            }
        }
    }
}
