using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PCArchitecte.Tests
{
    public class TestsVersion4
    {
        [TestCase(Objectif.IA)]
        [TestCase(Objectif.Gamer)]
        public void Vitrine_PreteEtIndependante(Objectif usage)
        {
            var a = Atelier.AssemblerVitrine(usage);
            var b = Atelier.AssemblerVitrine(usage);
            a.Vider();
            var r = Diagnostic.Analyser(b);
            Assert.IsTrue(r.Pret, string.Join(" | ", r.messages.Select(m => m.texte)));
            Assert.AreEqual(usage, b.Objectif);
            Assert.IsTrue(b.Faite(Finition.PateThermique));
        }

        [Test]
        public void Catalogue_CodesHistoriquesConserves()
        {
            // Les 150 premières références ont déjà été diffusées dans des codes PCA1.
            for (int i = 0; i < Catalogue.Pieces.Count; i++)
            {
                var piece = Catalogue.Pieces[i];
                Assert.Greater(Export.Numero(piece), 0);
                if (i < 150) Assert.AreEqual(i + 1, Export.Numero(piece), piece.id);
            }
        }

        [Test]
        public void Partage_EurosBiosDoubleDemarrageEtPilotes()
        {
            var c = Atelier.AssemblerVitrine(Objectif.IA);
            c.DefinirBudget(3127);
            c.ChangerBios(b => { b.profilMemoire = false; b.courbe = 2; b.eco = true; });
            c.DefinirSysteme("double", true);
            var code = Export.Code(c);
            var copie = new Configuration();
            Assert.IsTrue(code.StartsWith("PCA2-"));
            Assert.IsNull(Export.Appliquer(code.ToLowerInvariant(), copie));
            Assert.AreEqual(3127, copie.Budget);
            Assert.IsTrue(copie.Bios.eco && !copie.Bios.profilMemoire && copie.Pilotes);
            Assert.AreEqual("double", copie.Systeme);
            Assert.AreEqual(2, copie.Bios.courbe);
            Assert.AreEqual(code, Export.Code(copie));
            var historique = Export.Code(Atelier.AssemblerVitrine(Objectif.Gamer));
            Assert.IsNull(Export.Appliquer(historique.Remove(29, 2), copie));
            Assert.IsTrue(copie.Bios.ParDefaut);
            Assert.AreEqual(historique, Export.Code(copie));
        }

        [Test]
        public void Partage_InvalideNeTouchePasAuMontage()
        {
            var actuel = Atelier.AssemblerVitrine(Objectif.Gamer);
            var code = Export.Code(actuel);
            foreach (var faux in new[] { code.Replace("-G-", "-X-"), code.Replace("-G-0-", "-G-ZZZZZZ-"),
                code.Remove(5, 2).Insert(5, "00"), code + "Z", "PCA2-" + code.Substring(5) + "-73" })
            {
                Assert.NotNull(Export.Appliquer(faux, actuel), faux);
                Assert.AreEqual(code, Export.Code(actuel));
            }
        }

        [Test]
        public void DeuxCartes_LePrixEtLesPilotesSuiventLeSecondExemplaire()
        {
            var c = Atelier.AssemblerVitrine(Objectif.IA);
            string[] avant = c.Pieces.Select(p => p.id).ToArray();
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            c.DefinirSysteme("linux", true);
            Assert.IsTrue(c.Installer(gpu, Emplacement.CarteGraphique2));
            Assert.IsFalse(c.Pilotes);
            Assert.AreEqual(gpu.prix, MiseANiveau.DepensesDepuis(c, avant));
            Assert.AreEqual(0, MiseANiveau.DepensesDepuis(c, c.Pieces.Select(p => p.id)));
        }

        [Test]
        public void Memoire_LesDeuxCartesComptentSeulementQuandEllesServent()
        {
            var c = Atelier.AssemblerVitrine(Objectif.Gamer);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            float initiale = IA.PourTaille(c, 8).jetonsParSeconde;
            int fps = Mesures.Calculer(c).jeux[0].imagesCalculees;
            c.Installer(gpu, Emplacement.CarteGraphique2);
            c.FaireToutes();
            var m = Mesures.Calculer(c);
            Assert.AreEqual(initiale, IA.PourTaille(c, 8).jetonsParSeconde);
            Assert.AreEqual(2 * gpu.vramGo, IA.MemoireVideo(c));
            Assert.AreEqual(fps, m.jeux[0].imagesCalculees);
            Assert.IsTrue(m.ia[1].toutEnMemoireVideo);
            Assert.AreEqual(IA.PourTaille(c, 20).jetonsParSeconde, m.ia[1].jetonsParSeconde);
            Assert.IsFalse(m.ia[3].seCharge);
        }

        [Test]
        public void Laboratoire_ContraintesPhysiquesEtAucunEffetSurLeJoueur()
        {
            var c = Atelier.AssemblerVitrine(Objectif.Gamer);
            var code = Export.Code(c);
            var froid = Mesures.Calculer(c, 18, new Piece { definition = "1080p", hertz = 60 });
            var chaud = Mesures.Calculer(c, 32, new Piece { definition = "4K", hertz = 144 });
            Assert.Greater(chaud.temperatureBoitier, froid.temperatureBoitier);
            Assert.Greater(froid.jeux[1].imagesCalculees, chaud.jeux[1].imagesCalculees);
            Assert.LessOrEqual(froid.jeux[0].imagesAffichees, 60);
            Assert.AreEqual(froid.coutAnnuel, VueLaboratoire.Cout(froid.wattsPrise, 4), 0.01f);
            Assert.AreEqual(code, Export.Code(c));
        }

        [Test]
        public void Recherche_ReferenceEtMarqueInsensiblesALaCasse()
        {
            var p = Catalogue.Trouver("boitier-moyen");
            Assert.IsTrue(VueMontage.Correspond(p, new[] { "cOrsAir", p.reference.ToLowerInvariant() }));
            Assert.IsFalse(VueMontage.Correspond(p, new[] { "Corsair", "iNtrouvable" }));
        }

        [Test]
        public void Panne_LePrixNeProuvePasQueLesPiecesSontIdentiques()
        {
            var defi = Defis.Trouver("panne");
            var c = new Configuration();
            Defis.Preparer(defi, c);
            c.FaireToutes();
            Assert.IsTrue(Defis.MemesPieces(c, defi));
            c.Installer(Catalogue.Trouver("gpu-5090"));
            Assert.IsFalse(Defis.MemesPieces(c, defi));
        }

        [Serializable] public class Exemple { public int valeur; }

        [Test]
        public void Fichier_RecupereUneSauvegardeApresInterruption()
        {
            string chemin = Path.Combine(Path.GetTempPath(), "PCA-" + Guid.NewGuid() + ".json");
            try
            {
                FichierJeu.Ecrire(chemin, new Exemple { valeur = 1 });
                FichierJeu.Ecrire(chemin, new Exemple { valeur = 2 });
                Assert.AreEqual(2, FichierJeu.Lire<Exemple>(chemin, x => x.valeur > 0).valeur);
                File.WriteAllText(chemin, "{");
                LogAssert.Expect(LogType.Warning, new Regex("Lecture impossible"));
                Assert.AreEqual(1, FichierJeu.Lire<Exemple>(chemin, x => x.valeur > 0).valeur);
                FichierJeu.Ecrire(chemin, new Exemple { valeur = 3 });
                Assert.AreEqual(1, FichierJeu.Lire<Exemple>(chemin + ".bak", x => true).valeur);
                Assert.AreEqual(3, FichierJeu.Lire<Exemple>(chemin, x => true).valeur);
            }
            finally { FichierJeu.Supprimer(chemin); }
        }
    }
}
