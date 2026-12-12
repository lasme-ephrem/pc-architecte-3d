using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace PCArchitecte.Tests
{
    // Tests du contenu : defis, scenarios, quiz, glossaire, export, traduction.
    public class TestsContenu
    {
        [SetUp]
        public void Francais()
        {
            Tr.Choisir("fr");
            Defis.Oublier();
            Glossaire.Oublier();
            Succes.Oublier();
        }

        [TearDown]
        public void Retablir() => Francais();

        const string PcGamer = "boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-double ram-32 ssd-2 gpu-5080";

        // Une solution a trois etoiles par defi : pieces a ajouter au montage de depart.
        static readonly Dictionary<string, string> Solutions = new Dictionary<string, string>
        {
            // Solutions recalculees avec les prix constates le 11 novembre 2026 (elles changeront avec les prix).
            { "premier-pc", "boitier-mini-aere alim-500 cm-a620 cpu-9600x refroid-tour ram-16 ssd-500 gpu-b570" },
            { "gamer-1200", "boitier-mini-aere alim-550 cm-a620 cpu-9800x3d refroid-tour ram-32-6400 ssd-500 gpu-7700xt" },
            { "panne", "" },
            { "canicule", "boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-aio ram-32 ssd-2 gpu-5080" },
            { "sobriete", "" },
            { "haute-frequence", "boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-aio ram-32 ssd-2 gpu-5080 ecran-27-165" },
            { "silence", "boitier-silence alim-850-plat cm-b650-atx cpu-7800x3d refroid-tour-silence ram-32 ssd-2-pcie4 gpu-4070s" },
            { "mise-a-niveau", "alim-650 cpu-9800x3d refroid-double gpu-3090-occasion" },
            { "ia-serree", "boitier-moyen-eco alim-850 cm-h810 cpu-265kf refroid-aio ram-16 ssd-4 gpu-3090-occasion" },
            { "4k", "boitier-mini alim-650 cm-a620 cpu-9600x refroid-tour ram-32 ssd-500 gpu-5080" },
            { "petit", "alim-1000 cm-b850 cpu-9800x3d refroid-tour ram-32 ssd-2-pcie4 gpu-5080" },
            { "au-frais", "boitier-grand-silence refroid-aio" },
            { "station-ia", "boitier-grand alim-1200 cm-x870e cpu-9950x refroid-aio420 ram-128 ssd-4 gpu-5090" },
            { "electricite", "boitier-grand-silence alim-850-plat cm-b650-atx cpu-9700x refroid-double-plus ram-32 ssd-2-pcie4 gpu-9060xt" },
            { "parfait", "boitier-silence alim-850-plat cm-b650-atx cpu-9800x3d refroid-aio ram-32 ssd-2-pcie4 gpu-5070ti" },
            // « @2 » : la piece va dans l'emplacement de la seconde carte graphique.
            { "deux-cartes", "boitier-grand alim-1600 cm-x870e-creator cpu-9950x refroid-aio420 ram-128 ssd-4 gpu-3090-occasion gpu-pro-5000@2" },
            { "ia-70", "boitier-moyen-eco alim-850 cm-a620 cpu-9950x refroid-aio ram-64-6400 ssd-500 gpu-3090-occasion" },
            { "ia-chuchote", "boitier-silence alim-850-plat cm-b650-atx cpu-9700x refroid-tour-silence ram-32 ssd-2-pcie4 gpu-b60" },
            // 12 nouveaux defis V5 (total 30)
            { "vitrine-blanche", "boitier-moyen-blanc alim-850 cm-b850-atx cpu-9800x3d refroid-double ram-32-6400 ssd-2-pcie4 gpu-9070xt" },
            { "oled-4k-240", "boitier-grand alim-1200 cm-x870e cpu-9800x3d refroid-aio420 ram-32 ssd-2 gpu-5090" },
            { "sff-puissance", "boitier-mini-vitre alim-850 cm-b850 cpu-9800x3d refroid-aio240 ram-32-6400 ssd-1 gpu-9070xt" },
            { "studio-createur-silence", "boitier-silence alim-850-plat cm-b650-atx cpu-9900x refroid-tour-silence ram-64-6400 ssd-4 gpu-b60" },
            { "deepseek-70b-dual", "boitier-grand alim-1600 cm-x870e-creator cpu-9950x refroid-aio420 ram-128 ssd-4 gpu-3090-occasion gpu-pro-5000@2" },
            { "goulot-zero", "boitier-moyen alim-850 cm-b650-atx cpu-9600x refroid-double ram-32-6400 ssd-2-pcie4 gpu-7900xtx" },
            { "eco-champion-350w", "boitier-mini-aere alim-750-plat cm-b650 cpu-9700x refroid-tour ram-32-6400 ssd-1 gpu-9060xt" },
            { "esport-240-malin", "boitier-mini-aere alim-650 cm-a620 cpu-9600x refroid-tour ram-32-6400 ssd-500 gpu-9070 ecran-24-180" },
            { "undervolt-maitre", "boitier-grand-silence alim-850-plat refroid-aio" },
            { "archive-createur-20to", "boitier-moyen-eco alim-650 cm-b650 cpu-9600x refroid-tour ram-32-6400 ssd-1 hdd-20 gpu-7700xt" },
            { "reseau-studio-10g", "boitier-moyen-eco alim-850 cm-b650-atx cpu-9900x refroid-double ram-64-6400 ssd-2-pcie4 gpu-3090-occasion reseau-10g" },
            { "ultime-legende", "boitier-grand alim-1600 cm-x870e cpu-9950x3d refroid-aio420 ram-64-6400 ssd-4-pcie5 ssd-sata-4 gpu-5090 ecran-32-4k-240" },
        };

        static Bilan Juger(Defi d, Configuration c, int prixDepart, bool testReussi) => new Bilan
        {
            config = c, rapport = Diagnostic.Analyser(c), mesures = Mesures.Calculer(c), prixDepart = prixDepart, testReussi = testReussi
        };

        // ------------------------------------------------------------ defis

        [Test]
        public void Defis_TrenteDefisAvecTroisNiveaux()
        {
            Assert.AreEqual(30, Defis.Liste.Count);
            Assert.AreEqual(30, Defis.Liste.Select(d => d.id).Distinct().Count());
            foreach (var d in Defis.Liste)
            {
                var c = new Configuration();
                int prix = Defis.Preparer(d, c);
                var criteres = d.criteres(Juger(d, c, prix, false));
                CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, criteres.Select(x => x.etoile).ToArray(), d.id);
            }
        }

        [Test]
        public void Defis_AucuneEtoileAuDepart()
        {
            foreach (var d in Defis.Liste)
            {
                var c = new Configuration();
                int prix = Defis.Preparer(d, c);
                Assert.AreEqual(0, Defis.Etoiles(d.criteres(Juger(d, c, prix, false))), d.id);
            }
        }

        [Test]
        public void Defis_ChacunPeutEtreReussiAvecTroisEtoiles()
        {
            foreach (var d in Defis.Liste)
            {
                var c = new Configuration();
                int prix = Defis.Preparer(d, c);
                Piece refroidisseur = null;
                foreach (var mot in Solutions[d.id].Split(' ').Where(x => x.Length > 0))
                {
                    bool seconde = mot.EndsWith("@2");
                    string id = seconde ? mot.Substring(0, mot.Length - 2) : mot;
                    var p = Catalogue.Trouver(id);
                    Assert.NotNull(p, id);
                    Emplacement? ou = seconde ? Emplacement.CarteGraphique2 : (Emplacement?)null;
                    Assert.IsNull(Diagnostic.RaisonRefus(c, p, ou), d.id + " : " + id + " ne rentre pas");
                    if (p.emplacement == Emplacement.Refroidissement) refroidisseur = p; else c.Installer(p, ou);
                }
                // La pate se met avant le refroidisseur.
                if (refroidisseur != null) c.Retirer(Emplacement.Refroidissement);
                c.FaireToutes();
                if (refroidisseur != null) c.Installer(refroidisseur);
                c.FaireToutes();
                if (d.id == "sobriete") c.ChangerBios(b => b.eco = true);
                if (d.id == "undervolt-maitre") c.ChangerBios(b => { b.eco = true; b.courbe = 0; });
                var criteres = d.criteres(Juger(d, c, prix, d.id == "panne" || d.id == "sobriete" || d.id == "ultime-legende"));
                Assert.AreEqual(3, Defis.Etoiles(criteres), d.id + " : " + string.Join(" | ", criteres.Where(x => !x.rempli).Select(x => x.texte)));
            }
        }

        [Test]
        public void Defis_LesEtoilesNeSautentPasDeNiveau()
        {
            var criteres = new List<Critere>
            {
                new Critere { etoile = 1, rempli = true }, new Critere { etoile = 2, rempli = false }, new Critere { etoile = 3, rempli = true },
            };
            Assert.AreEqual(1, Defis.Etoiles(criteres), "la troisième étoile ne compte pas sans la deuxième");
        }

        // ------------------------------------------------------------ mode Comprendre

        [Test]
        public void Scenarios_SeizeScenariosCompletsSurPlusieursConfigurations()
        {
            foreach (var ids in new[] { PcGamer, "boitier-mini alim-550 cm-b650 cpu-7600 refroid-bas ram-16 ssd-500 gpu-5060",
                                         "boitier-grand alim-1200 cm-z890 cpu-285k refroid-aio420 ram-128 ssd-4 gpu-5090 hdd-12" })
            {
                var scenarios = BibliothequeScenarios.Construire(TestsRegles.Monter(ids));
                Assert.AreEqual(16, scenarios.Count);
                foreach (var s in scenarios)
                {
                    Assert.GreaterOrEqual(s.etapes.Count, 4, s.nom);
                    foreach (var e in s.etapes)
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(e.titre), s.nom);
                        Assert.IsFalse(string.IsNullOrEmpty(e.texte), s.nom);
                        // Un emplacement {0} oublie trahit un texte mal compose.
                        Assert.IsFalse(Regex.IsMatch(e.texte + e.titre + e.alerte, @"\{\d\}"), s.nom + " : " + e.titre);
                        Assert.GreaterOrEqual(e.liens.Count, 1, s.nom + " : " + e.titre);
                    }
                }
            }
        }

        [Test]
        public void Scenarios_LeGoulotApparaitQuandLaMemoireVideoManque()
        {
            var petit = BibliothequeScenarios.Construire(TestsRegles.Monter(PcGamer))[3];
            Assert.IsTrue(petit.etapes.Any(e => e.liens.Any(l => l.sature)), "16 Go pour un modèle de 20 Go : goulot attendu");
            var grand = BibliothequeScenarios.Construire(TestsRegles.Monter(PcGamer.Replace("gpu-5080", "gpu-5090").Replace("alim-850", "alim-1200")))[3];
            Assert.IsFalse(grand.etapes.Any(e => e.liens.Any(l => l.sature)), "32 Go : aucun goulot");
        }

        [Test]
        public void Quiz_TroisQuestionsValidesParScenario()
        {
            for (int s = 0; s < 16; s++)
            {
                var questions = BibliothequeQuiz.Pour(s);
                Assert.AreEqual(3, questions.Count);
                foreach (var q in questions)
                {
                    Assert.AreEqual(3, q.reponses.Length);
                    Assert.AreEqual(3, q.reponses.Distinct().Count(), q.texte);
                    Assert.That(q.bonne, Is.InRange(0, 2));
                    Assert.IsFalse(string.IsNullOrEmpty(q.explication));
                }
            }
            // Les bonnes reponses ne doivent pas toutes etre a la meme place.
            var places = Enumerable.Range(0, 16).SelectMany(s => BibliothequeQuiz.Pour(s)).Select(q => q.bonne).Distinct().Count();
            Assert.AreEqual(3, places);
        }

        [Test]
        public void Quiz_CompteLesBonnesReponses()
        {
            var quiz = new Quiz(0);
            quiz.Repondre(quiz.Courante.bonne);
            quiz.Repondre((quiz.Courante.bonne + 1) % 3);   // une seconde reponse a la meme question ne compte pas
            quiz.Suivante();
            quiz.Repondre((quiz.Courante.bonne + 1) % 3);
            quiz.Suivante();
            quiz.Repondre(quiz.Courante.bonne);
            quiz.Suivante();
            Assert.IsTrue(quiz.Termine);
            Assert.AreEqual(2, quiz.bonnes);
        }

        [Test]
        public void Glossaire_TermesUniquesEtRetrouvesDansUnTexte()
        {
            Assert.AreEqual(Glossaire.Termes.Count, Glossaire.Termes.Select(t => t.mot).Distinct().Count());
            var trouves = Glossaire.Dans("Le processeur lit la mémoire vive puis le SSD.").Select(t => t.mot).ToList();
            CollectionAssert.Contains(trouves, "Mémoire vive");
            CollectionAssert.Contains(trouves, "SSD");
            CollectionAssert.DoesNotContain(trouves, "Ray tracing");
        }

        // ------------------------------------------------------------ export et sauvegarde

        [Test]
        public void Export_LeCodeDePartageRedonneLeMemeMontage()
        {
            var c = TestsRegles.Monter(PcGamer + " hdd-4 wifi-7 ecran-27-165");
            c.DefinirBudget(3000);
            c.DefinirObjectif(Objectif.IA);
            string code = Export.Code(c);
            var relu = new Configuration();
            Assert.IsNull(Export.Appliquer(code.ToLower(), relu), "le code doit être accepté, même en minuscules");
            Assert.AreEqual(code, Export.Code(relu));
            Assert.AreEqual(c.Nombre, relu.Nombre);
            Assert.AreEqual(3000, relu.Budget);
            Assert.AreEqual(Objectif.IA, relu.Objectif);
            Assert.AreEqual(c.FinitionsRestantes, relu.FinitionsRestantes);
        }

        [Test]
        public void Export_LesCodesInvalidesSontRefusesSansToucherAuMontage()
        {
            string bon = Export.Code(TestsRegles.Monter(PcGamer));
            var c = TestsRegles.Monter("boitier-moyen", finir: false);
            foreach (var faux in new[] { "", "bonjour", "PCA1-00-G-0-0", "PCA9-" + bon.Substring(5), bon.Replace("PCA1-03", "PCA1-ZZ"), bon.Substring(0, 5) + "0A" + bon.Substring(7), bon + "-X" })
            {
                Assert.NotNull(Export.Appliquer(faux, c), "accepté à tort : " + faux);
                Assert.AreEqual(1, c.Nombre, "le montage a changé avec : " + faux);
            }
        }

        [Test]
        public void Export_LaFicheCiteChaquePieceEtLeTotal()
        {
            var c = TestsRegles.Monter(PcGamer);
            string fiche = Export.FicheTexte("Essai", c);
            foreach (var p in c.Pieces) StringAssert.Contains(p.nom, fiche);
            StringAssert.Contains(Tr.Prix(PcGamer.Split(' ').Sum(id => Catalogue.Trouver(id).prix)), fiche);
            StringAssert.Contains(Export.Code(c), fiche);
        }

        [Test]
        public void Sauvegarde_CopierPuisAppliquerRedonneLeMontage()
        {
            var c = TestsRegles.Monter(PcGamer);
            c.DefinirBudget(3000);
            var copie = new Configuration();
            Sauvegardes.Appliquer(Sauvegardes.Copier("Essai", c), copie);
            Assert.AreEqual(Export.Code(c), Export.Code(copie));
        }

        // ------------------------------------------------------------ traduction

        [Test]
        public void Traduction_LesEmplacementsSontConserves()
        {
            foreach (var paire in TextesAnglais.Table)
                for (int i = 0; i < 6; i++)
                    Assert.AreEqual(paire.Key.Contains("{" + i + "}"), paire.Value.Contains("{" + i + "}"), paire.Key);
        }

        [Test]
        public void Traduction_LeJeuChangeDeLangueEtRevient()
        {
            string francais = Catalogue.Nom(Emplacement.CarteMere);
            Tr.Choisir("en");
            Assert.AreEqual("Motherboard", Catalogue.Nom(Emplacement.CarteMere));
            Assert.AreEqual("Power supply 850 W Gold", Catalogue.Trouver("alim-850").genre, "« Go » ne doit pas toucher « Gold »");
            Assert.AreEqual("32 GB DDR5 6000", Catalogue.Trouver("ram-32").genre);
            Assert.AreEqual("1,200 €", Tr.Prix(1200));
            Tr.Choisir("fr");
            Assert.AreEqual(francais, Catalogue.Nom(Emplacement.CarteMere));
            Assert.AreEqual("1 200 €", Tr.Prix(1200));
        }

        [Test]
        public void Traduction_LesTextesPrincipauxSontTraduits()
        {
            Tr.Choisir("en");
            Defis.Oublier();
            Glossaire.Oublier();
            Succes.Oublier();
            var francais = new Regex("[éèêàùçœ]");
            var restes = new List<string>();
            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
            {
                if (francais.IsMatch(Catalogue.Nom(e))) restes.Add(Catalogue.Nom(e));
                if (francais.IsMatch(Catalogue.Role(e))) restes.Add(Catalogue.Role(e));
            }
            foreach (var p in Catalogue.Pieces) if (francais.IsMatch(Tr.T(p.resume))) restes.Add(p.resume);
            foreach (var d in Defis.Liste) if (francais.IsMatch(d.titre + d.consigne)) restes.Add(d.titre);
            foreach (var s in Succes.Liste) if (francais.IsMatch(s.titre + s.description)) restes.Add(s.titre);
            foreach (var t in Glossaire.Termes) if (francais.IsMatch(t.mot + t.definition)) restes.Add(t.mot);
            foreach (var f in Finitions.Toutes) if (francais.IsMatch(Finitions.Nom(f) + Finitions.Role(f))) restes.Add(f.ToString());
            foreach (var s in BibliothequeScenarios.Construire(TestsRegles.Monter(PcGamer)))
                foreach (var e in s.etapes) if (francais.IsMatch(s.nom + e.titre + e.texte + e.alerte)) restes.Add(s.nom + " / " + e.titre);
            for (int i = 0; i < 16; i++)
                foreach (var q in BibliothequeQuiz.Pour(i)) if (francais.IsMatch(q.texte + string.Join("", q.reponses) + q.explication)) restes.Add(q.texte);
            Assert.IsEmpty(restes, "textes restés en français : " + string.Join(" | ", restes.Take(8)));
        }
    }
}
