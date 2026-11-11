using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PCArchitecte.Tests
{
    // Tests des regles du jeu : catalogue, montage, compatibilite, mesures.
    // A lancer depuis Unity : Window > General > Test Runner > EditMode.
    public class TestsRegles
    {
        [SetUp]
        public void Francais() => Tr.Choisir("fr");

        // Monte une liste de pieces dans l'ordre donne et fait tous les gestes, la pate avant le refroidisseur.
        internal static Configuration Monter(string ids, bool finir = true)
        {
            var c = new Configuration();
            Piece refroidisseur = null;
            foreach (var id in ids.Split(' '))
            {
                var p = Catalogue.Trouver(id);
                Assert.NotNull(p, "pièce inconnue : " + id);
                if (p.emplacement == Emplacement.Refroidissement) refroidisseur = p;
                else Assert.IsTrue(c.Installer(p), "prérequis manquant pour " + id);
            }
            if (finir) c.FaireToutes();
            if (refroidisseur != null) Assert.IsTrue(c.Installer(refroidisseur), "refroidisseur refusé");
            if (finir) c.FaireToutes();
            return c;
        }

        const string PcGamer = "boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-double ram-32 ssd-2 gpu-5080";

        static bool Refuse(Configuration c, string id) => Diagnostic.RaisonRefus(c, Catalogue.Trouver(id)) != null;

        // ------------------------------------------------------------ catalogue

        [Test]
        public void Catalogue_IdentifiantsUniques()
        {
            var doublons = Catalogue.Pieces.GroupBy(p => p.id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(doublons);
        }

        [Test]
        public void Catalogue_ChaqueEmplacementAUnChoix()
        {
            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
                Assert.GreaterOrEqual(Catalogue.Pour(e).Count(), 2, e.ToString());
        }

        [Test]
        public void Catalogue_PrixNomEtResumeRenseignes()
        {
            foreach (var p in Catalogue.Pieces)
            {
                Assert.Greater(p.prix, 0, p.id);
                Assert.IsFalse(string.IsNullOrEmpty(p.nom), p.id);
                Assert.IsFalse(string.IsNullOrEmpty(p.resume), p.id);
                Assert.IsFalse(string.IsNullOrEmpty(p.LigneSpecs()), p.id);
                Assert.Greater(p.Fiche().Count, 1, p.id);
            }
        }

        [Test]
        public void Catalogue_ChaquePieceASonModele3D()
        {
            var manquants = new List<string>();
            foreach (var boitier in Catalogue.Pour(Emplacement.Boitier))
            {
                var c = new Configuration();
                c.Installer(boitier);
                foreach (var p in Catalogue.Pieces)
                    if (Resources.Load<GameObject>("Modeles/" + p.CleModele(c)) == null) manquants.Add(p.CleModele(c));
            }
            Assert.IsEmpty(manquants.Distinct().ToList());
            Assert.NotNull(Resources.Load<GameObject>("Modeles/decor"));
            // Chaque boitier a sa vitre laterale, et les matieres speciales sont la.
            foreach (var boitier in Catalogue.Pour(Emplacement.Boitier))
                Assert.NotNull(Resources.Load<GameObject>("Modeles/vitre-" + Mathf.RoundToInt(boitier.hauteur * 10f)), boitier.id);
            foreach (var matiere in new[] { "BaseRelief", "Verre", "Silhouette" })
                Assert.NotNull(Resources.Load<Material>(matiere), matiere);
            foreach (var texture in new[] { "grain_n", "metal_brosse_n", "mur_n", "tresse_n", "circuit_n", "circuit_a", "bois_n", "bois_a" })
                Assert.NotNull(Resources.Load<Texture2D>("Textures/" + texture), texture);
        }

        // ------------------------------------------------------------ montage

        [Test]
        public void Montage_PrerequisRespectes()
        {
            var c = new Configuration();
            Assert.IsFalse(c.Installer(Catalogue.Trouver("cm-x870e")), "carte mère sans boîtier");
            c.Installer(Catalogue.Trouver("boitier-moyen"));
            Assert.IsFalse(c.Installer(Catalogue.Trouver("cpu-9800x3d")), "processeur sans carte mère");
            Assert.IsTrue(c.Installer(Catalogue.Trouver("cm-x870e")));
            Assert.IsFalse(c.Installer(Catalogue.Trouver("refroid-tour")), "refroidisseur sans processeur");
        }

        [Test]
        public void Montage_RetirerLaCarteMereRetireCeQuiEstDessus()
        {
            var c = Monter(PcGamer);
            c.Retirer(Emplacement.CarteMere);
            Assert.AreEqual(2, c.Nombre);
            Assert.NotNull(c.Obtenir(Emplacement.Boitier));
            Assert.NotNull(c.Obtenir(Emplacement.Alimentation));
        }

        [Test]
        public void Montage_ChangerUnePieceEffaceSesGestes()
        {
            var c = Monter(PcGamer);
            Assert.AreEqual(0, c.FinitionsRestantes);
            c.Installer(Catalogue.Trouver("gpu-5070ti"));
            Assert.IsFalse(c.Faite(Finition.VisCarteGraphique));
            Assert.IsFalse(c.Faite(Finition.CableCarteGraphique));
            Assert.IsTrue(c.Faite(Finition.ClipsMemoire), "les gestes des autres pièces restent faits");
        }

        [Test]
        public void Montage_LaPateSeMetAvantLeRefroidisseur()
        {
            var c = Monter("boitier-moyen alim-850 cm-x870e cpu-9800x3d", finir: false);
            c.Installer(Catalogue.Trouver("refroid-tour"));
            Assert.IsTrue(c.PateOubliee);
            Assert.IsFalse(c.Faire(Finition.PateThermique), "trop tard sous le refroidisseur");
            c.Retirer(Emplacement.Refroidissement);
            Assert.IsTrue(c.Faire(Finition.PateThermique));
            c.Installer(Catalogue.Trouver("refroid-tour"));
            Assert.IsFalse(c.PateOubliee);
        }

        [Test]
        public void Montage_ClonerNeToucheePasLOriginal()
        {
            var c = Monter(PcGamer);
            var copie = c.Cloner();
            copie.Retirer(Emplacement.CarteGraphique);
            Assert.NotNull(c.Obtenir(Emplacement.CarteGraphique));
            Assert.IsNull(copie.Obtenir(Emplacement.CarteGraphique));
        }

        // ------------------------------------------------------------ ce qui ne rentre pas

        [Test]
        public void Refus_CarteAtxDansBoitierMicroAtx()
        {
            var c = Monter("boitier-mini", finir: false);
            Assert.IsTrue(Refuse(c, "cm-x870e"), "« mATX » ne doit pas être pris pour « ATX »");
            Assert.IsFalse(Refuse(c, "cm-b850"));
        }

        [Test]
        public void Refus_SocketEtMemoire()
        {
            var c = Monter("boitier-moyen cm-x870e", finir: false);
            Assert.IsTrue(Refuse(c, "cpu-285k"));
            Assert.IsFalse(Refuse(c, "cpu-9800x3d"));
            Assert.IsTrue(Refuse(c, "ram-ddr4-32"));
            Assert.IsFalse(Refuse(c, "ram-32"));
        }

        [Test]
        public void Refus_TailleDansLeBoitier()
        {
            // Un boitier d'essai aux cotes fixes : les vrais boitiers changent de cotes avec les releves.
            var etroit = new Piece { id = "boitier-essai", nom = "Boîtier d'essai", emplacement = Emplacement.Boitier, formatsAcceptes = "mATX", hauteur = 4.3f,
                longueurGpuMaxMm = 300, radiateurMaxMm = 240, hauteurRefroidMaxMm = 150, baies35 = 0 };
            var c = new Configuration();
            c.Installer(etroit);
            c.Installer(Catalogue.Trouver("cm-b850"));
            c.Installer(Catalogue.Trouver("cpu-9600x"));
            Assert.IsTrue(Refuse(c, "gpu-5090"), "carte graphique trop longue");
            Assert.IsFalse(Refuse(c, "gpu-5060"));
            Assert.IsTrue(Refuse(c, "refroid-tour"), "ventirad trop haut");
            Assert.IsFalse(Refuse(c, "refroid-bas"));
            Assert.IsTrue(Refuse(c, "refroid-aio"), "radiateur 360 mm");
            Assert.IsFalse(Refuse(c, "refroid-aio240"));
            Assert.IsTrue(Refuse(c, "hdd-4"), "pas d'emplacement disque dur");
            Assert.IsFalse(Refuse(c, "ssd-sata-2"));
            Assert.IsTrue(Refuse(c, "wifi-7"), "pas de port libre sur micro-ATX");
        }

        [Test]
        public void Refus_RadiateurOuVentilateursEnHaut()
        {
            var c = Monter("boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-aio", finir: false);
            Assert.IsTrue(Refuse(c, "ventilos-2"));
            c.Installer(Catalogue.Trouver("refroid-double"));
            Assert.IsFalse(Refuse(c, "ventilos-2"));
        }

        // ------------------------------------------------------------ diagnostic

        [Test]
        public void Diagnostic_PcCompletEtBrancheDemarre()
        {
            var r = Diagnostic.Analyser(Monter(PcGamer));
            Assert.IsTrue(r.complet);
            Assert.AreEqual(0, r.erreurs, string.Join(" | ", r.messages.Select(m => m.texte)));
            Assert.IsTrue(r.Pret);
            Assert.AreEqual(PcGamer.Split(' ').Sum(id => Catalogue.Trouver(id).prix), r.prixTotal);
        }

        [Test]
        public void Diagnostic_ChaqueCableOublieBloqueOuAvertit()
        {
            foreach (var f in Finitions.Toutes)
            {
                if (f == Finition.CableDisque || f == Finition.CableEcran || Finitions.Facultative(f)) continue;   // pieces ou gestes facultatifs, testes a part
                var c = Monter(PcGamer, finir: false);
                foreach (var autre in Finitions.Toutes) if (autre != f) c.Faire(autre);
                var r = Diagnostic.Analyser(c);
                bool signale = r.messages.Any(m => m.niveau == Niveau.Erreur || m.niveau == Niveau.Attention);
                // La pate ne peut plus se mettre : le refroidisseur est deja pose par Monter.
                Assert.IsTrue(signale, "geste oublié non signalé : " + f);
            }
        }

        [Test]
        public void Diagnostic_AlimentationTropFaible()
        {
            var r = Diagnostic.Analyser(Monter("boitier-grand alim-550 cm-x870e cpu-9950x refroid-aio420 ram-32 ssd-2 gpu-5090"));
            Assert.Greater(r.erreurs, 0);
            Assert.IsFalse(r.Pret);
            Assert.LessOrEqual(r.score, 20, "un PC qui ne démarre pas ne peut pas avoir une bonne note");
        }

        [Test]
        public void Diagnostic_BudgetDepasseSignale()
        {
            var c = Monter(PcGamer);
            int prix = Diagnostic.Analyser(c).prixTotal;
            c.DefinirBudget(prix - 500);
            Assert.IsTrue(Diagnostic.Analyser(c).messages.Any(m => m.niveau == Niveau.Attention));
            c.DefinirBudget(prix + 500);
            Assert.IsFalse(Diagnostic.Analyser(c).messages.Any(m => m.niveau == Niveau.Attention));
        }

        [Test]
        public void Diagnostic_EcranChoisiDoitEtreBranche()
        {
            var c = Monter(PcGamer);
            c.Installer(Catalogue.Trouver("ecran-27-165"));
            Assert.IsFalse(Diagnostic.Analyser(c).Pret);
            c.Faire(Finition.CableEcran);
            Assert.IsTrue(Diagnostic.Analyser(c).Pret);
        }

        // ------------------------------------------------------------ mesures

        [Test]
        public void Mesures_PlusDAirMoinsChaud()
        {
            var aere = Mesures.Calculer(Monter(PcGamer));
            var ferme = Mesures.Calculer(Monter(PcGamer.Replace("boitier-moyen", "boitier-silence")));
            Assert.Less(aere.temperatureProcesseur, ferme.temperatureProcesseur);
            Assert.Less(aere.temperatureCarteGraphique, ferme.temperatureCarteGraphique);
            Assert.Greater(aere.bruitDb, ferme.bruitDb, "le boîtier silencieux doit être plus discret");
        }

        [Test]
        public void Mesures_VentilateursDebranchesChauffent()
        {
            var c = Monter(PcGamer);
            float branche = Mesures.Calculer(c).temperatureProcesseur;
            var sans = Monter(PcGamer, finir: false);
            foreach (var f in Finitions.Toutes) if (f != Finition.CableVentilateurs) sans.Faire(f);
            Assert.Greater(Mesures.Calculer(sans).temperatureBoitier, Mesures.Calculer(c).temperatureBoitier);
            Assert.Greater(branche, 30f);
            Assert.Less(branche, 95f);
        }

        [Test]
        public void Mesures_LEcranPlafonneLesImages()
        {
            var m = Mesures.Calculer(Monter(PcGamer));   // ecran prete : 60 Hz
            Assert.AreEqual(3, m.jeux.Count);
            foreach (var j in m.jeux) Assert.LessOrEqual(j.imagesAffichees, 60);
            var c = Monter(PcGamer);
            c.Installer(Catalogue.Trouver("ecran-27-360"));
            Assert.Greater(Mesures.Calculer(c).jeux[0].imagesAffichees, 60);
        }

        [Test]
        public void Mesures_UnModeleQuiDebordeEstPlusLent()
        {
            var m = Mesures.Calculer(Monter(PcGamer.Replace("ram-32", "ram-64")));   // 16 Go de memoire video
            Assert.IsTrue(m.ia[0].toutEnMemoireVideo);
            Assert.IsFalse(m.ia[1].toutEnMemoireVideo);
            Assert.IsTrue(m.ia[1].seCharge);
            Assert.Greater(m.ia[0].jetonsParSeconde, m.ia[1].jetonsParSeconde * 3f);
        }

        [Test]
        public void Mesures_MeilleurRendementMoinsALaPrise()
        {
            var gold = Mesures.Calculer(Monter(PcGamer));
            var platinum = Mesures.Calculer(Monter(PcGamer.Replace("alim-850", "alim-1200")));
            Assert.AreEqual(gold.wattsComposants, platinum.wattsComposants);
            Assert.Less(platinum.wattsPrise, gold.wattsPrise);
            Assert.Less(platinum.coutAnnuel, gold.coutAnnuel);
        }

        [Test]
        public void Mesures_LeConseilNeProposeQueCeQuiRentre()
        {
            var c = Monter("boitier-mini alim-550 cm-b650 cpu-7600 refroid-bas ram-16 ssd-500 gpu-5060");
            string conseil = Mesures.ConseilAmelioration(c);
            Assert.NotNull(conseil);
            // Aucune piece conseillee ne doit etre refusee par le montage.
            foreach (var p in Catalogue.Pieces)
                if (conseil.Contains("« " + p.nom + " »")) Assert.IsNull(Diagnostic.RaisonRefus(c, p), p.id);
        }
    }
}
