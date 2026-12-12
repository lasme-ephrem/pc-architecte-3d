using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace PCArchitecte.Tests
{
    // Tests de la version 3.0 : references et prix reels, seconde carte graphique, calculs d'IA,
    // systeme installe, liste d'achats, setup du joueur.
    public class TestsVersion3
    {
        const string PcGamer = "boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-double ram-32 ssd-2 gpu-5080";
        const string StationIA = "boitier-grand alim-1600 cm-x870e-creator cpu-9950x refroid-aio420 ram-128 ssd-4 gpu-3090-occasion";

        List<PlacementSetup> articlesDuJoueur;
        SetupSauve reglagesDuJoueur;

        // Le setup vit dans la sauvegarde du joueur : on coupe l'ecriture et on remet tout en place apres chaque test.
        [SetUp]
        public void Preparer()
        {
            Tr.Choisir("fr");
            Sauvegardes.EcritureSuspendue = true;
            var e = Setup.Etat;
            articlesDuJoueur = new List<PlacementSetup>(e.articles);
            reglagesDuJoueur = new SetupSauve { mur = e.mur, sol = e.sol, ambiance = e.ambiance, hauteurBureau = e.hauteurBureau,
                hauteurEcran = e.hauteurEcran, hauteurChaise = e.hauteurChaise, distanceEcran = e.distanceEcran };
        }

        [TearDown]
        public void Remettre()
        {
            var e = Setup.Etat;
            e.articles.Clear();
            e.articles.AddRange(articlesDuJoueur);
            e.mur = reglagesDuJoueur.mur; e.sol = reglagesDuJoueur.sol; e.ambiance = reglagesDuJoueur.ambiance;
            e.hauteurBureau = reglagesDuJoueur.hauteurBureau; e.hauteurEcran = reglagesDuJoueur.hauteurEcran;
            e.hauteurChaise = reglagesDuJoueur.hauteurChaise; e.distanceEcran = reglagesDuJoueur.distanceEcran;
            Sauvegardes.EcritureSuspendue = false;
            Tr.Choisir("fr");
        }

        // ------------------------------------------------------------ references et prix

        [Test]
        public void References_ChaquePieceEstUnVraiProduitAvecSonPrix()
        {
            var fiabilites = new[] { "releve", "ancien", "estime", "joueur" };
            foreach (var p in Catalogue.Pieces)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.fabricant), p.id + " : fabricant");
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.produit), p.id + " : produit");
                Assert.Greater(p.prix, 0, p.id + " : prix");
                Assert.IsTrue(Regex.IsMatch(p.dateReleve ?? "", @"^\d{4}-\d{2}-\d{2}$"), p.id + " : date « " + p.dateReleve + " »");
                Assert.Contains(p.fiabilite, fiabilites, p.id + " : fiabilité");
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.OrigineDuPrix()), p.id + " : origine du prix");
            }
            // Les prix estimes restent l'exception.
            Assert.LessOrEqual(Catalogue.Pieces.Count(p => p.fiabilite == "estime"), 5);
        }

        [Test]
        public void References_LaDateSEcritDansLesDeuxLangues()
        {
            Assert.AreEqual("11 novembre 2026", References.DateEnClair("2026-11-11"));
            Assert.AreEqual("1er mars 2026", References.DateEnClair("2026-03-01"));
            Tr.Choisir("en");
            Assert.AreEqual("November 11, 2026", References.DateEnClair("2026-11-11"));
        }

        [Test]
        public void References_LesNomsCommerciauxSontUniques()
        {
            var doublons = Catalogue.Pieces.GroupBy(p => p.nom).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(doublons, "noms en double : " + string.Join(" | ", doublons));
        }

        // ------------------------------------------------------------ seconde carte graphique

        [Test]
        public void SecondeCarte_DemandeUneCarteMereADeuxPortsEtUneGrandeTour()
        {
            var seconde = Catalogue.Trouver("gpu-pro-5000");
            // Carte mere a un seul port relie au processeur : refus.
            var simple = TestsRegles.Monter(PcGamer);
            Assert.NotNull(Diagnostic.RaisonRefus(simple, seconde, Emplacement.CarteGraphique2));
            // Carte mere a deux ports dans une grande tour : acceptee.
            var station = TestsRegles.Monter(StationIA);
            Assert.IsNull(Diagnostic.RaisonRefus(station, seconde, Emplacement.CarteGraphique2));
            Assert.IsTrue(station.Installer(seconde, Emplacement.CarteGraphique2));
            Assert.AreSame(seconde, station.Obtenir(Emplacement.CarteGraphique2));
            Assert.AreEqual("gpu-3090-occasion", station.Obtenir(Emplacement.CarteGraphique).id, "la première carte reste en place");
        }

        [Test]
        public void Setup_KitUniqueEtPrixAnnonce()
        {
            Setup.Vider();
            Setup.Equiper();
            Assert.AreEqual(6, Setup.ArticlesChoisis().Count());
            Assert.AreEqual(Setup.PrixDepart, Setup.Total());
            Setup.Retirer("souris-logitech-g203");
            Setup.Equiper();
            Assert.AreEqual(5, Setup.ArticlesChoisis().Count());
        }

        [Test]
        public void SecondeCarte_ASonPropreCableEtCompteDansLePrix()
        {
            var c = TestsRegles.Monter(StationIA);
            int prixAvant = Diagnostic.Analyser(c).prixTotal;
            Assert.IsTrue(Diagnostic.Analyser(c).Pret, "la station à une carte doit démarrer");
            var seconde = Catalogue.Trouver("gpu-pro-5000");
            Assert.IsTrue(c.Installer(seconde, Emplacement.CarteGraphique2));
            // Sans son cable, la seconde carte empeche le demarrage.
            Assert.IsFalse(c.Faite(Finition.CableCarteGraphique2));
            Assert.IsFalse(Diagnostic.Analyser(c).Pret);
            Assert.IsTrue(c.Faire(Finition.CableCarteGraphique2));
            var rapport = Diagnostic.Analyser(c);
            Assert.IsTrue(rapport.Pret, string.Join(" | ", rapport.messages.Where(m => m.niveau == Niveau.Erreur).Select(m => m.texte)));
            Assert.AreEqual(prixAvant + seconde.prix, rapport.prixTotal);
        }

        [Test]
        public void SecondeCarte_GardeeDansLaSauvegardeEtLeCode()
        {
            var c = TestsRegles.Monter(StationIA);
            c.Installer(Catalogue.Trouver("gpu-pro-5000"), Emplacement.CarteGraphique2);
            c.Faire(Finition.CableCarteGraphique2);
            var copie = new Configuration();
            Sauvegardes.Appliquer(Sauvegardes.Copier("Essai", c), copie);
            Assert.AreEqual("gpu-pro-5000", copie.Obtenir(Emplacement.CarteGraphique2)?.id);
            Assert.IsTrue(copie.Faite(Finition.CableCarteGraphique2));
            var relue = new Configuration();
            Assert.IsNull(Export.Appliquer(Export.Code(c), relue), "le code de partage doit se relire");
            Assert.AreEqual("gpu-pro-5000", relue.Obtenir(Emplacement.CarteGraphique2)?.id);
        }

        // ------------------------------------------------------------ IA

        [Test]
        public void IA_LeBesoinSuitLaTailleLaPrecisionEtLUsage()
        {
            float discuter = IA.Besoin(32, 8, UsageIA.Discuter);
            Assert.Greater(discuter, IA.Besoin(32, 4, UsageIA.Discuter), "compresser réduit le besoin");
            Assert.Less(discuter, IA.Besoin(32, 16, UsageIA.Discuter));
            Assert.Less(discuter, IA.Besoin(70, 8, UsageIA.Discuter), "un plus gros modèle pèse plus");
            Assert.Greater(IA.Besoin(32, 8, UsageIA.Ajuster), discuter, "ajuster demande plus que discuter");
            Assert.Greater(IA.Besoin(32, 8, UsageIA.Entrainer), IA.Besoin(32, 8, UsageIA.Ajuster), "entraîner demande plus qu'ajuster");
        }

        [Test]
        public void IA_DeuxCartesLogentCeQuUneSeuleNeLogePas()
        {
            var une = TestsRegles.Monter(StationIA);
            var deux = TestsRegles.Monter(StationIA);
            deux.Installer(Catalogue.Trouver("gpu-pro-5000"), Emplacement.CarteGraphique2);
            deux.Faire(Finition.CableCarteGraphique2);
            // 70 milliards de parametres en 4 bits : trop pour 24 Go, a l'aise dans 24 + 48 Go.
            var seule = IA.PourConfiguration(une, 70, 4, UsageIA.Discuter, 2);
            var ensemble = IA.PourConfiguration(deux, 70, 4, UsageIA.Discuter, 2);
            Assert.AreEqual(1, seule.parCarte.Count);
            Assert.AreEqual(2, ensemble.parCarte.Count);
            Assert.IsFalse(seule.toutEnVideo);
            Assert.IsTrue(ensemble.toutEnVideo, "besoin " + ensemble.besoinGo + " Go pour " + ensemble.memoireVideoGo + " Go");
            Assert.Greater(ensemble.jetonsParSeconde, seule.jetonsParSeconde, "déborder dans la mémoire vive ralentit");
            Assert.AreEqual(ensemble.besoinGo, ensemble.dansVideoGo + ensemble.dansViveGo + ensemble.horsMemoireGo, 0.05f);
        }

        [Test]
        public void IA_LeCoutSuitLesHeuresEtLesMachinesOntUnPrix()
        {
            var c = TestsRegles.Monter(PcGamer);
            var peu = IA.PourConfiguration(c, 8, 4, UsageIA.Discuter, 2);
            var beaucoup = IA.PourConfiguration(c, 8, 4, UsageIA.Discuter, 24);
            Assert.Greater(peu.watts, 0);
            Assert.Greater(beaucoup.coutMensuel, peu.coutMensuel * 5f);
            Assert.GreaterOrEqual(IA.Machines.Count, 4);
            foreach (var m in IA.Machines)
            {
                Assert.Greater(m.prix, 0, m.nom);
                Assert.Greater(m.memoireGo, 0f, m.nom);
                Assert.IsTrue(IA.PourMachine(m, 8, 4, UsageIA.Discuter, 2).seCharge, m.nom + " doit charger un petit modèle");
            }
        }

        // ------------------------------------------------------------ systeme et liste d'achats

        [Test]
        public void Systeme_SInstalleSeSauvegardeEtSOublieAvecLeDisque()
        {
            var c = TestsRegles.Monter(PcGamer);
            Assert.AreEqual("", c.Systeme);
            c.DefinirSysteme("windows", true);
            Assert.IsTrue(c.Pilotes);
            var copie = new Configuration();
            Sauvegardes.Appliquer(Sauvegardes.Copier("Essai", c), copie);
            Assert.AreEqual("windows", copie.Systeme);
            Assert.IsTrue(copie.Pilotes);
            // Changer de carte graphique : il faut reinstaller ses pilotes. Changer de disque : le systeme part avec lui.
            c.Installer(Catalogue.Trouver("gpu-5070ti"));
            Assert.AreEqual("windows", c.Systeme);
            Assert.IsFalse(c.Pilotes);
            c.Installer(Catalogue.Trouver("ssd-1"));
            Assert.AreEqual("", c.Systeme);
        }

        [Test]
        public void Recap_ListeChaquePieceAvecSaReferenceEtLeBonTotal()
        {
            var c = TestsRegles.Monter(PcGamer);
            var lignes = Recap.Lignes(c, avecSetup: false);
            Assert.AreEqual(c.Nombre, lignes.Count);
            Assert.AreEqual(Diagnostic.Analyser(c).prixTotal, Recap.Total(lignes));
            foreach (var l in lignes) Assert.IsFalse(string.IsNullOrWhiteSpace(l.nom), l.famille);
            // La licence de Windows s'ajoute a la facture quand ce systeme est installe.
            c.DefinirSysteme("windows", false);
            var avecLicence = Recap.Lignes(c, avecSetup: false);
            Assert.AreEqual(lignes.Count + 1, avecLicence.Count);
            Assert.Greater(Recap.Total(avecLicence), Recap.Total(lignes));
            c.DefinirSysteme("linux", false);
            Assert.AreEqual(lignes.Count, Recap.Lignes(c, avecSetup: false).Count, "Linux est gratuit");
            // Le texte et le tableau citent chaque produit.
            Setup.Etat.articles.Clear();
            string texte = Recap.Texte(c), tableau = Recap.Tableau(c);
            foreach (var l in lignes)
            {
                StringAssert.Contains(l.nom, texte);
                StringAssert.Contains(l.nom, tableau);
            }
            Assert.GreaterOrEqual(tableau.Split('\n').Count(x => x.Contains(";")), lignes.Count + 1, "une ligne d'en-tête puis une ligne par pièce");
        }

        // ------------------------------------------------------------ setup

        [Test]
        public void Setup_CatalogueDeVraisProduitsDansChaqueFamille()
        {
            Assert.GreaterOrEqual(Setup.Catalogue.Count, 60);
            foreach (FamilleSetup f in System.Enum.GetValues(typeof(FamilleSetup)))
            {
                Assert.GreaterOrEqual(Setup.Pour(f).Count(), 2, f.ToString());
                Assert.IsTrue(Pictos.Existe(Setup.Picto(f)), "pictogramme de " + f);
            }
            foreach (var a in Setup.Catalogue)
            {
                Assert.Greater(a.Prix, 0, a.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(a.Nom), a.id);
            }
            Assert.AreEqual(Setup.Catalogue.Count, Setup.Catalogue.Select(a => a.id).Distinct().Count());
        }

        [Test]
        public void Setup_UnSeulBureauMaisPlusieursLumieres()
        {
            Setup.Etat.articles.Clear();
            var bureaux = Setup.Pour(FamilleSetup.Bureau).ToList();
            Setup.Ajouter(bureaux[0]);
            Setup.Ajouter(bureaux[1]);
            Assert.AreEqual(1, Setup.Etat.articles.Count, "un second bureau remplace le premier");
            Assert.AreEqual(bureaux[1].id, Setup.Choix(FamilleSetup.Bureau).id);
            var lumieres = Setup.Pour(FamilleSetup.Lumiere).ToList();
            Setup.Ajouter(lumieres[0]);
            Setup.Ajouter(lumieres[1]);
            Assert.AreEqual(3, Setup.Etat.articles.Count);
            Assert.AreEqual(bureaux[1].Prix + lumieres[0].Prix + lumieres[1].Prix, Setup.Total());
            Setup.Retirer(lumieres[0].id);
            Assert.IsFalse(Setup.Choisi(lumieres[0].id));
            // Les articles du setup rejoignent la liste d'achats.
            var c = TestsRegles.Monter(PcGamer);
            Assert.AreEqual(Recap.Lignes(c, avecSetup: false).Count + 2, Recap.Lignes(c).Count);
        }

        [Test]
        public void Setup_LaPostureSeNoteSurCent()
        {
            var e = Setup.Etat;
            e.articles.Clear();
            Assert.AreEqual(0, Setup.Ergonomie(out var vide), "sans bureau ni chaise, pas de note");
            Assert.AreEqual(1, vide.Count);
            Setup.Ajouter(Setup.Trouver("bureau-ikea-trotten-160x80-blanc") ?? Setup.Pour(FamilleSetup.Bureau).First());
            Setup.Ajouter(Setup.Trouver("chaise-secretlab-titan-evo-black"));
            Setup.Ajouter(Setup.Pour(FamilleSetup.Lumiere).First());
            e.hauteurBureau = 0.74f; e.hauteurChaise = 0.46f; e.hauteurEcran = 0.12f; e.distanceEcran = 0.62f;
            Assert.AreEqual(100, Setup.Ergonomie(out var conseils));
            Assert.IsTrue(conseils.All(x => x.bon));
            // Une assise trop basse et un ecran trop bas font chuter la note, avec un conseil pour chacun.
            e.hauteurChaise = 0.38f; e.hauteurEcran = 0.02f;
            int note = Setup.Ergonomie(out conseils);
            Assert.Less(note, 60);
            Assert.GreaterOrEqual(conseils.Count(x => !x.bon), 2);
        }

        // ------------------------------------------------------------ sons et pointeur (3.1)

        [Test]
        public void Sons_ChaquePaletteAUneMusiqueQuiBoucleSansSaturer()
        {
            Assert.AreEqual(Sons.Palettes.Length, Sons.Descriptions.Length);
            for (int p = 0; p < Sons.Palettes.Length; p++)
            {
                var d = Musique.Composer(p, out int images);
                Assert.AreEqual(images * 2, d.Length, Sons.Palettes[p] + " : stereo");
                Assert.Greater(images / (float)Musique.Frequence, 20f, Sons.Palettes[p] + " : au moins 20 secondes");
                float pic = 0f;
                double energie = 0;
                foreach (float v in d)
                {
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), Sons.Palettes[p]);
                    pic = UnityEngine.Mathf.Max(pic, UnityEngine.Mathf.Abs(v));
                    energie += v * v;
                }
                Assert.Less(pic, 0.98f, Sons.Palettes[p] + " : sature");
                Assert.Greater(energie / d.Length, 1e-4, Sons.Palettes[p] + " : presque muette");
                // La fin rejoint le debut sans claquement.
                Assert.Less(UnityEngine.Mathf.Abs(d[0] - d[d.Length - 2]), 0.05f, Sons.Palettes[p] + " : raccord de la boucle");
            }
        }

        [Test]
        public void Sons_ArcadeEtNeonRetirees_AncienReglageRepris()
        {
            CollectionAssert.DoesNotContain(Sons.Palettes, "Arcade");
            CollectionAssert.DoesNotContain(Sons.Palettes, "Néon");
            Assert.GreaterOrEqual(Sons.Palettes.Length, 7, "Atelier, Détente et au moins cinq ambiances calmes");
            Assert.AreEqual(Sons.Codes.Length, Sons.Palettes.Length);
            Assert.AreEqual(Sons.Codes.Length, Sons.Codes.Distinct().Count());
            var r = Sauvegardes.Reglages;
            string ambiance = r.ambianceSons;
            int ancien = r.paletteSons;
            try
            {
                // Reglage d'avant la 3.2, un numero : 0 Atelier, 1 Arcade, 2 Detente, 3 Neon.
                r.ambianceSons = "";
                r.paletteSons = 0;
                Assert.AreEqual("Atelier", Sons.Palettes[Sons.Palette]);
                foreach (int n in new[] { 1, 2, 3 })
                {
                    r.paletteSons = n;
                    Assert.AreEqual("Détente", Sons.Palettes[Sons.Palette], "ancien numero " + n);
                }
                r.ambianceSons = "nuage";
                Assert.AreEqual("Nuage", Sons.Palettes[Sons.Palette]);
                r.ambianceSons = "arcade";
                r.paletteSons = 1;
                Assert.AreEqual("Détente", Sons.Palettes[Sons.Palette], "code inconnu");
            }
            finally
            {
                r.ambianceSons = ambiance;
                r.paletteSons = ancien;
            }
        }

        [Test]
        public void Pointeur_ChaqueFormeEstDessinee()
        {
            foreach (Pointeur.Forme f in System.Enum.GetValues(typeof(Pointeur.Forme)))
            {
                var t = Pointeur.Dessiner(f, 32, out var pointe);
                int pleins = 0;
                foreach (var c in t.GetPixels32()) if (c.a > 200) pleins++;
                UnityEngine.Object.DestroyImmediate(t);
                Assert.Greater(pleins, 40, f + " : forme vide");
                Assert.IsTrue(pointe.x >= 0f && pointe.x < 32f && pointe.y >= 0f && pointe.y < 32f, f + " : point actif hors de l'image");
            }
        }

        // ------------------------------------------------------------ traduction des nouveautes

        [Test]
        public void Traduction_LesNouveautesSontEnAnglais()
        {
            Tr.Choisir("en");
            var francais = new Regex("[éèêàùçœ]");
            var restes = new List<string>();
            foreach (FamilleSetup f in System.Enum.GetValues(typeof(FamilleSetup)))
                if (francais.IsMatch(Setup.NomFamille(f))) restes.Add(Setup.NomFamille(f));
            foreach (UsageIA u in System.Enum.GetValues(typeof(UsageIA)))
                if (francais.IsMatch(IA.NomUsage(u) + IA.ExplicationUsage(u))) restes.Add(u.ToString());
            foreach (int bits in IA.Precisions) if (francais.IsMatch(IA.QualitePrecision(bits))) restes.Add(bits + " bits");
            foreach (var p in Catalogue.Pieces)
            {
                if (francais.IsMatch(p.genre)) restes.Add(p.genre);
                if (francais.IsMatch(p.OrigineDuPrix())) restes.Add(p.OrigineDuPrix());
            }
            for (int i = 0; i < Sons.Palettes.Length; i++)
                if (francais.IsMatch(Tr.T(Sons.Palettes[i]) + Tr.T(Sons.Descriptions[i]))) restes.Add(Sons.Palettes[i]);
            Setup.Etat.articles.Clear();
            Setup.Ergonomie(out var conseils);
            foreach (var c in conseils) if (francais.IsMatch(c.texte)) restes.Add(c.texte);
            Assert.IsEmpty(restes, "textes restés en français : " + string.Join(" | ", restes.Distinct().Take(8)));
        }
    }
}
