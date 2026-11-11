using System.Linq;
using NUnit.Framework;

namespace PCArchitecte.Tests
{
    // Tests de la version 2.0 : catalogue elargi, conseiller, BIOS, rangement des cables, panne mystere, mise a niveau.
    public class TestsNouveautes
    {
        [SetUp]
        public void Francais() => Tr.Choisir("fr");

        const string PcGamer = "boitier-moyen alim-850 cm-x870e cpu-9800x3d refroid-double ram-32 ssd-2 gpu-5080";

        [Test]
        public void Catalogue_PlusVasteEtCodesAnciensValables()
        {
            Assert.GreaterOrEqual(Catalogue.Pieces.Count, 140);
            // Les pieces de la premiere version gardent leur numero : les anciens codes de partage restent bons.
            Assert.AreEqual(0, Catalogue.Pieces.FindIndex(p => p.id == "boitier-mini"));
            Assert.AreEqual(82, Catalogue.Pieces.FindIndex(p => p.id == "ecran-34-uw"));
            foreach (Emplacement e in System.Enum.GetValues(typeof(Emplacement)))
                Assert.GreaterOrEqual(Catalogue.Pour(e).Count(), 4, e.ToString());
        }

        [Test]
        public void Conseiller_ResteDansLeBudgetAvecUnPcQuiDemarre()
        {
            foreach (Usage u in System.Enum.GetValues(typeof(Usage)))
            {
                int scorePrecedent = -1;
                foreach (int budget in new[] { 2000, 2500, 3600, 6500 })
                {
                    var p = Conseiller.Proposer(budget, u, out int minimum);
                    Assert.NotNull(p, u + " à " + budget + " € (minimum annoncé : " + minimum + ")");
                    Assert.LessOrEqual(p.prix, budget, u + " " + budget);
                    var c = new Configuration();
                    c.Remplacer(p.pieces, u == Usage.IA ? Objectif.IA : Objectif.Gamer, Finitions.Toutes);
                    Assert.AreEqual(p.pieces.Count, c.Nombre, "une pièce proposée a été refusée au montage");
                    Assert.IsTrue(Diagnostic.Analyser(c).Pret, u + " " + budget);
                    Assert.GreaterOrEqual(p.score, scorePrecedent, "plus de budget ne doit pas donner moins bien");
                    Assert.AreEqual(p.pieces.Count, p.raisons.Count);
                    scorePrecedent = p.score;
                }
            }
        }

        [Test]
        public void Conseiller_AnnonceLeMinimumQuandLeBudgetEstTropBas()
        {
            Assert.IsNull(Conseiller.Proposer(300, Usage.Jeu4K, out int minimum));
            Assert.Greater(minimum, 300);
        }

        [Test]
        public void Bios_ChaqueReglageASonEffet()
        {
            var normal = Mesures.Calculer(TestsRegles.Monter(PcGamer));
            Configuration Avec(System.Action<ReglagesBios> reglage)
            {
                var c = TestsRegles.Monter(PcGamer);
                c.ChangerBios(reglage);
                return c;
            }
            // La memoire compte quand le processeur limite : petit processeur, tres grosse carte graphique.
            const string ProcesseurLimite = "boitier-grand alim-1200 cm-x870e cpu-7600 refroid-tour ram-32 ssd-2 gpu-5090";
            var rapide = TestsRegles.Monter(ProcesseurLimite);
            var lente = TestsRegles.Monter(ProcesseurLimite);
            lente.ChangerBios(b => b.profilMemoire = false);
            Assert.Less(Mesures.Calculer(lente).jeux[0].imagesCalculees, Mesures.Calculer(rapide).jeux[0].imagesCalculees);
            var eco = Mesures.Calculer(Avec(b => b.eco = true));
            Assert.Less(eco.temperatureProcesseur, normal.temperatureProcesseur);
            Assert.Less(eco.wattsPrise, normal.wattsPrise);
            Assert.Less(Mesures.Calculer(Avec(b => b.courbe = 0)).bruitDb, normal.bruitDb);
            Assert.Less(Mesures.Calculer(Avec(b => b.courbe = 2)).temperatureProcesseur, normal.temperatureProcesseur);
        }

        [Test]
        public void Bios_GardeDansLaSauvegardeEtLaCopie()
        {
            var c = TestsRegles.Monter(PcGamer);
            c.ChangerBios(b => { b.profilMemoire = false; b.courbe = 0; b.eco = true; });
            var relu = new Configuration();
            Sauvegardes.Appliquer(Sauvegardes.Copier("Essai", c), relu);
            Assert.IsFalse(relu.Bios.profilMemoire);
            Assert.AreEqual(0, relu.Bios.courbe);
            Assert.IsTrue(relu.Bios.eco);
            var copie = c.Cloner();
            copie.ChangerBios(b => b.eco = false);
            Assert.IsTrue(c.Bios.eco, "la copie ne doit pas toucher l'original");
        }

        [Test]
        public void Cables_SeRangentApresLeBranchementEtAerent()
        {
            var debranche = TestsRegles.Monter(PcGamer);
            debranche.Defaire(Finition.Cable24Broches);
            Assert.IsFalse(debranche.Disponible(Finition.RangerCables), "rien à ranger tant que les câbles ne sont pas branchés");
            var c = TestsRegles.Monter(PcGamer);
            c.Defaire(Finition.RangerCables);
            Assert.AreEqual(0, c.FinitionsRestantes, "le rangement est facultatif");
            Assert.IsTrue(c.Disponible(Finition.RangerCables));
            int avant = Mesures.Calculer(c).aeration;
            Assert.IsTrue(c.Faire(Finition.RangerCables));
            Assert.Greater(Mesures.Calculer(c).aeration, avant);
            c.Defaire(Finition.CableProcesseur);
            Assert.IsFalse(c.Faite(Finition.RangerCables), "un câble débranché défait le rangement");
        }

        [Test]
        public void Panne_SeulementSurUnPcComplet()
        {
            Assert.IsTrue(PanneMystere.Possible(TestsRegles.Monter(PcGamer)));
            Assert.IsFalse(PanneMystere.Possible(TestsRegles.Monter(PcGamer, finir: false)));
            Assert.IsFalse(PanneMystere.Possible(TestsRegles.Monter("boitier-moyen alim-850 cm-x870e")));
        }

        [Test]
        public void Bios_DemarrageSurLeMauvaisDisqueEstUneVraiePanne()
        {
            var c = TestsRegles.Monter(PcGamer + " hdd-4");
            c.ChangerBios(b => b.disqueDemarrage = 1);
            // Le diagnostic ne voit rien : c'est un reglage, pas un montage rate. Seul le banc d'essai le revele.
            Assert.IsTrue(Diagnostic.Analyser(c).Pret);
        }

        [Test]
        public void MiseANiveau_LesJeuxSAlourdissent()
        {
            var c = TestsRegles.Monter(PcGamer);
            int maintenant = MiseANiveau.Performance(c, 0), dans3ans = MiseANiveau.Performance(c, 3);
            Assert.Greater(maintenant, dans3ans);
            Assert.AreEqual(maintenant / UnityEngine.Mathf.Pow(MiseANiveau.Alourdissement, 3), dans3ans, 1.5f);
        }

        [Test]
        public void Reconnaissance_DemandeQuatrePieces()
        {
            Assert.IsFalse(Reconnaissance.Possible(TestsRegles.Monter("boitier-moyen alim-850 cm-x870e")));
            Assert.IsTrue(Reconnaissance.Possible(TestsRegles.Monter("boitier-moyen alim-850 cm-x870e cpu-9800x3d ram-32")));
        }
    }
}
