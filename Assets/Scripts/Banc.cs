using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    public enum EtatBanc { Eteint, Demarrage, Panne, Bureau, Test, Resultats }

    // Une ligne affichee sur le moniteur du banc d'essai.
    public struct LigneBanc
    {
        public string texte;
        public Niveau niveau;
    }

    // Une epreuve du test de performance.
    public class Epreuve
    {
        public string nom;
        public string resultat;     // affiche une fois l'epreuve finie
        public float part;          // longueur de la barre, 0 a 1
        public Color couleur;
        public bool finie;
    }

    // Banc d'essai : on allume le PC monte. S'il est bien fait, il demarre et on peut le tester ;
    // sinon il tombe en panne comme le ferait un vrai PC, avec le symptome correspondant.
    public class Banc : MonoBehaviour
    {
        const float DelaiLigne = 0.5f;
        const float DureeEpreuve = 2.2f;

        public EtatBanc Etat { get; private set; } = EtatBanc.Eteint;
        public readonly List<LigneBanc> Lignes = new List<LigneBanc>();
        public readonly List<Epreuve> Epreuves = new List<Epreuve>();
        public int EpreuveCourante { get; private set; } = -1;
        public float Avancement { get; private set; }     // de l'epreuve en cours, 0 a 1
        public string Verdict { get; private set; }
        public event Action Change;

        public bool Allume => Etat != EtatBanc.Eteint && Etat != EtatBanc.Panne;

        Atelier atelier;
        Sons sons;
        Coroutine deroulement;

        void Awake()
        {
            atelier = GetComponent<Atelier>();
            sons = GetComponent<Sons>();
        }

        void Start()
        {
            // Toucher au montage coupe le courant : on ne modifie pas un PC allume.
            atelier.Config.Changee += _ => Eteindre();
            atelier.EtatChange += () => { if (atelier.Etat == EtatJeu.Titre) Eteindre(); };
        }

        void Update()
        {
            // Les ventilateurs tournent des que le PC est sous tension, plus vite pendant le test.
            bool comprendre = atelier.Comprendre.Actif && atelier.Comprendre.Blocage == null;
            Rotor.Vitesse = Etat == EtatBanc.Test ? 9f : Allume || comprendre || TourneSansImage ? 4f : 0f;
        }

        // En panne « ecran noir », l'alimentation et les ventilateurs fonctionnent quand meme.
        bool TourneSansImage => Etat == EtatBanc.Panne && ventilateursEnPanne;
        bool ventilateursEnPanne;

        public void Allumer()
        {
            if (Etat != EtatBanc.Eteint && Etat != EtatBanc.Panne) return;
            Arreter();
            Lignes.Clear();
            Epreuves.Clear();
            EpreuveCourante = -1;
            Verdict = null;
            deroulement = StartCoroutine(Demarrer());
        }

        public void Eteindre()
        {
            if (Etat == EtatBanc.Eteint) return;
            Arreter();
            Etat = EtatBanc.Eteint;
            ventilateursEnPanne = false;
            Decor.AllumerEcran(false);
            Change?.Invoke();
        }

        public void LancerTest()
        {
            if (Etat != EtatBanc.Bureau && Etat != EtatBanc.Resultats) return;
            Arreter();
            deroulement = StartCoroutine(Tester());
        }

        void Arreter()
        {
            if (deroulement != null) StopCoroutine(deroulement);
            deroulement = null;
        }

        void Dire(string texte, Niveau niveau = Niveau.Conseil)
        {
            Lignes.Add(new LigneBanc { texte = texte, niveau = niveau });
            Change?.Invoke();
        }

        // ------------------------------------------------------------ demarrage

        IEnumerator Demarrer()
        {
            var c = atelier.Config;
            Etat = EtatBanc.Demarrage;
            ventilateursEnPanne = false;
            Change?.Invoke();
            if (sons) sons.Jouer(Sons.Type.Demarrage);
            yield return new WaitForSeconds(DelaiLigne);

            // 1. Le courant arrive-t-il jusqu'a la carte mere ?
            if (c.Obtenir(Emplacement.Alimentation) == null || c.Obtenir(Emplacement.CarteMere) == null || !c.Faite(Finition.Cable24Broches))
            {
                Tomber(Tr.T("Rien ne se passe : aucun voyant, aucun ventilateur."),
                    c.Obtenir(Emplacement.Alimentation) == null ? Tr.T("Il n'y a pas d'alimentation.")
                    : c.Obtenir(Emplacement.CarteMere) == null ? Tr.T("Il n'y a pas de carte mère à alimenter.")
                    : Tr.T("Le câble 24 broches n'est pas branché : la carte mère ne reçoit aucun courant."), false);
                yield break;
            }
            Dire(Tr.T("Alimentation : tensions stables."), Niveau.Ok);
            yield return new WaitForSeconds(DelaiLigne);

            // 2. Le processeur repond-il ?
            var cpu = c.Obtenir(Emplacement.Processeur);
            if (cpu == null || !c.Faite(Finition.LevierSocket) || !c.Faite(Finition.CableProcesseur) || Refus(c, Emplacement.Processeur))
            {
                Tomber(Tr.T("Les ventilateurs tournent, l'écran reste noir. Le voyant « CPU » de la carte mère est allumé."),
                    cpu == null ? Tr.T("Il n'y a pas de processeur.")
                    : Refus(c, Emplacement.Processeur) ? Diagnostic.RaisonRefus(c, cpu)
                    : !c.Faite(Finition.LevierSocket) ? Tr.T("Le levier du socket est ouvert : le processeur ne touche pas ses contacts.")
                    : Tr.T("Le câble 8 broches du processeur n'est pas branché."), true);
                yield break;
            }
            Dire(Tr.T("Processeur détecté : {0}, {1} cœurs.", cpu.nom, cpu.coeurs), Niveau.Ok);
            if (c.Bios.eco) Dire(Tr.T("Mode économie : le processeur est limité à {0} W.", ReglagesBios.WattsProcesseur(cpu, c.Bios)));
            if (c.Bios.EstOverclocke)
                Dire(Tr.T("Profil OC/Undervolt actif : CPU {0:+#;-#;0} MHz ({1:+#;-#;0} mV) · GPU {2} %.", c.Bios.cpuOffsetMhz, c.Bios.cpuUndervoltMv, c.Bios.gpuPowerLimitPct), Niveau.Conseil);
            yield return new WaitForSeconds(DelaiLigne);

            // 3. La memoire
            var ram = c.Obtenir(Emplacement.Memoire);
            if (ram == null || !c.Faite(Finition.ClipsMemoire) || Refus(c, Emplacement.Memoire))
            {
                if (sons) sons.Jouer(Sons.Type.Bip);
                Tomber(Tr.T("Trois bips longs, écran noir. Le voyant « DRAM » de la carte mère est allumé."),
                    ram == null ? Tr.T("Il n'y a pas de mémoire vive.")
                    : Refus(c, Emplacement.Memoire) ? Diagnostic.RaisonRefus(c, ram)
                    : Tr.T("Les barrettes ne sont pas enclenchées jusqu'au clic."), true);
                yield break;
            }
            Dire(Tr.T("Mémoire : {0} Go {1} sur {2} barrettes.", ram.capaciteGo, ram.typeMemoire, ram.barrettes), Niveau.Ok);
            if (ReglagesBios.FrequenceReelle(ram, c.Bios) < ram.frequence)
                Dire(Tr.T("Mémoire réglée à {0} MHz au lieu de {1} : le profil mémoire est désactivé dans le BIOS.", ReglagesBios.FrequenceReelle(ram, c.Bios), ram.frequence), Niveau.Attention);
            yield return new WaitForSeconds(DelaiLigne);

            // 4. L'image
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            bool ecranChoisi = c.Obtenir(Emplacement.Ecran) != null;
            if (gpu == null || !c.Faite(Finition.CableCarteGraphique) || (ecranChoisi && !c.Faite(Finition.CableEcran)))
            {
                Tomber(Tr.T("Le PC tourne mais aucune image n'arrive à l'écran. Le voyant « VGA » de la carte mère est allumé."),
                    gpu == null ? Tr.T("Il n'y a pas de carte graphique, et ces processeurs n'affichent rien seuls sur cet écran.")
                    : !c.Faite(Finition.CableCarteGraphique) ? Tr.T("La carte graphique n'a pas son câble d'alimentation.")
                    : Tr.T("L'écran n'est pas relié à la carte graphique."), true);
                yield break;
            }
            var seconde = c.Obtenir(Emplacement.CarteGraphique2);
            if (seconde != null)
            {
                if (!c.Faite(Finition.CableCarteGraphique2))
                {
                    Tomber(Tr.T("Voyant VGA allumé. La seconde carte ne répond pas."), Finitions.Role(Finition.CableCarteGraphique2), true);
                    yield break;
                }
                Dire(Tr.T("Seconde carte détectée · {0} · {1} Go", seconde.nom, seconde.vramGo), Niveau.Ok);
            }
            Decor.AllumerEcran(true);
            var ecran = c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            Dire(Tr.T("Carte graphique : {0}, {1} Go. Image envoyée en {2} à {3} Hz.", gpu.nom, gpu.vramGo, ecran.definition, ecran.hertz), Niveau.Ok);
            yield return new WaitForSeconds(DelaiLigne);

            // 5. Le refroidissement : sans lui, le processeur se coupe en quelques secondes.
            if (c.Obtenir(Emplacement.Refroidissement) == null || c.PateOubliee)
            {
                Dire(Tr.T("Température du processeur : 45 °C... 78 °C... 100 °C !"), Niveau.Erreur);
                yield return new WaitForSeconds(DelaiLigne * 2);
                Decor.AllumerEcran(false);
                Tomber(Tr.T("Arrêt de sécurité : le processeur a surchauffé en quelques secondes."),
                    c.Obtenir(Emplacement.Refroidissement) == null ? Tr.T("Il n'y a pas de refroidisseur sur le processeur.")
                    : Tr.T("Le refroidisseur est posé sans pâte thermique : la chaleur ne passe pas."), false);
                yield break;
            }

            // 6. Le disque de demarrage
            var ssd = c.Obtenir(Emplacement.Stockage);
            if (ssd == null)
            {
                Tomber(Tr.T("« Aucun disque de démarrage. » Le PC s'arrête sur l'écran du micrologiciel."),
                    Tr.T("Il n'y a pas de SSD : le système n'a nulle part où être installé."), true, true);
                yield break;
            }
            // Le BIOS cherche le systeme sur le premier disque de sa liste.
            bool secondBranche = c.Obtenir(Emplacement.StockageSecondaire) != null && c.Faite(Finition.CableDisque);
            if (c.Bios.disqueDemarrage == 1 && secondBranche)
            {
                Tomber(Tr.T("« Aucun système d'exploitation trouvé. » Le PC s'arrête sur l'écran du BIOS."),
                    Tr.T("Le BIOS démarre d'abord sur le second disque, qui ne contient pas le système. Remets le SSD en premier dans le BIOS."), true, true);
                yield break;
            }
            Dire(Tr.T("Stockage : {0} détecté.", ssd.nom), Niveau.Ok);
            bool mystere = atelier.Panne.Actif;
            if (c.Concerne(Finition.CableDisque) && !c.Faite(Finition.CableDisque))
                Dire(mystere ? Tr.T("Second disque : introuvable.") : Tr.T("Second disque : introuvable (il n'est pas branché)."), Niveau.Attention);
            if (c.Concerne(Finition.CableVentilateurs) && !c.Faite(Finition.CableVentilateurs))
                Dire(mystere ? Tr.T("Ventilateurs du boîtier : aucun signal.") : Tr.T("Ventilateurs du boîtier : aucun signal (ils ne sont pas branchés)."), Niveau.Attention);
            yield return new WaitForSeconds(DelaiLigne);

            // Le systeme se charge : d'autant plus vite que le SSD est rapide.
            float secondes = Mathf.Lerp(14f, 6f, Mathf.InverseLerp(500f, 14000f, ssd.debitMo));
            // Sans systeme installe, le banc d'essai demarre sur sa propre cle de test.
            Dire(c.Systeme == "" ? Tr.T("Aucun système sur le SSD : démarrage sur la clé de test du banc. Passe devant l'écran pour installer le tien.")
                : Tr.T("Chargement de {0}...", VueEcran.NomSysteme(c.Systeme)), c.Systeme == "" ? Niveau.Attention : Niveau.Conseil);
            yield return new WaitForSeconds(DelaiLigne * 2.5f);
            Dire(Tr.T("Bureau affiché en {0} secondes. Le PC est prêt.", Mathf.RoundToInt(secondes)), Niveau.Ok);
            if (sons) sons.Jouer(Sons.Type.Selection);
            Etat = EtatBanc.Bureau;
            Succes.Debloquer("premier-demarrage", atelier);
            deroulement = null;
            Change?.Invoke();
        }

        // Vrai si la piece montee a cet emplacement ne devrait pas pouvoir y etre (configuration chargee incoherente).
        static bool Refus(Configuration c, Emplacement e)
        {
            var p = c.Obtenir(e);
            return p != null && Diagnostic.RaisonRefus(c, p) != null;
        }

        void Tomber(string symptome, string cause, bool ventilateursTournent, bool ecranReste = false)
        {
            Etat = EtatBanc.Panne;
            ventilateursEnPanne = ventilateursTournent;
            if (!ecranReste) Decor.AllumerEcran(false);
            Lignes.Add(new LigneBanc { texte = symptome, niveau = Niveau.Erreur });
            // Pendant une panne mystere, c'est au joueur de trouver la cause.
            if (!atelier.Panne.Actif) Lignes.Add(new LigneBanc { texte = Tr.T("Cause : ") + cause, niveau = Niveau.Attention });
            if (sons) sons.Jouer(Sons.Type.Erreur);
            deroulement = null;
            Change?.Invoke();
            Succes.Debloquer("panne", atelier);
        }

        // ------------------------------------------------------------ test de performance

        IEnumerator Tester()
        {
            var c = atelier.Config;
            var rapport = Diagnostic.Analyser(c);
            var mesures = Mesures.Calculer(c);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var alim = c.Obtenir(Emplacement.Alimentation);

            Epreuves.Clear();
            Verdict = null;
            bool surchauffe = mesures.temperatureProcesseur >= 95f || mesures.throttlingThermique;
            float frein = surchauffe ? 0.7f : 1f;   // un processeur trop chaud ralentit pour se proteger

            Epreuves.Add(new Epreuve { nom = Tr.T("Processeur : calcul sur tous les cœurs"), part = cpu.indiceCalcul * frein / 100f, couleur = Palette.Accent,
                resultat = Tr.T("{0} points", Tr.Nombre(Mathf.RoundToInt(cpu.indiceCalcul * frein * 420f))) + (surchauffe ? Tr.T(" (ralenti par la chaleur)") : "") });
            Epreuves.Add(new Epreuve { nom = Tr.T("Stockage : lecture d'un gros fichier"), part = ssd.debitMo / 14000f, couleur = Palette.Accent,
                resultat = Tr.T("{0} Mo/s", Tr.Nombre(ssd.debitMo)) });
            if (c.Objectif == Objectif.Gamer)
                foreach (var j in mesures.jeux)
                    Epreuves.Add(new Epreuve { nom = j.jeu, part = j.imagesAffichees / 240f, couleur = j.imagesAffichees >= 55 ? Palette.Valide : j.imagesAffichees >= 30 ? Palette.Attention : Palette.Erreur,
                        resultat = Tr.T("{0} images/s", j.imagesAffichees) });
            else
                foreach (var l in mesures.ia)
                    Epreuves.Add(new Epreuve { nom = Tr.T("IA : {0} ({1} Go)", l.modele.ToLower(), Mathf.RoundToInt(l.tailleGo)), part = l.jetonsParSeconde / 110f,
                        couleur = !l.seCharge ? Palette.Erreur : l.toutEnMemoireVideo ? Palette.Valide : Palette.Attention,
                        resultat = !l.seCharge ? Tr.T("ne se charge pas") : Tr.T("{0} jetons/s", l.jetonsParSeconde >= 10 ? Mathf.RoundToInt(l.jetonsParSeconde).ToString() : l.jetonsParSeconde.ToString("0.0")) });

            Etat = EtatBanc.Test;
            for (int i = 0; i < Epreuves.Count; i++)
            {
                EpreuveCourante = i;
                float t = 0f;
                while (t < DureeEpreuve)
                {
                    t += Time.deltaTime;
                    Avancement = Mathf.Clamp01(t / DureeEpreuve);
                    Change?.Invoke();
                    // Une alimentation trop faible decroche des que la carte graphique monte en charge.
                    if (i >= 2 && Avancement > 0.4f && alim.puissanceW < rapport.consommation)
                    {
                        Decor.AllumerEcran(false);
                        Tomber(Tr.T("Extinction brutale en plein test : écran noir, ventilateurs à l'arrêt."),
                            Tr.T("L'alimentation de {0} W ne peut pas fournir les {1} W demandés en charge : sa protection l'a coupée.", alim.puissanceW, rapport.consommation), false);
                        yield break;
                    }
                    // Un overclocking trop pousse provoque un ecran bleu de securite en charge.
                    if (i >= 2 && Avancement > 0.65f && c.Bios.EstOverclocke && mesures.scoreStabiliteOC < 45)
                    {
                        Decor.AllumerEcran(false);
                        Tomber(Tr.T("Écran bleu (WHEA) en plein test de charge : le profil d'overclocking est instable."),
                            Tr.T("Réduis les décalages de fréquence ou renforce le refroidissement dans le Laboratoire Overclock (O)."), true);
                        yield break;
                    }
                    yield return null;
                }
                Epreuves[i].finie = true;
                if (sons) sons.Jouer(Sons.Type.Selection);
            }
            EpreuveCourante = -1;
            Etat = EtatBanc.Resultats;
            atelier.SignalerTestReussi();
            Verdict = FormulerVerdict(c, rapport, mesures, surchauffe);
            deroulement = null;
            if (sons) sons.Jouer(Sons.Type.Reussite);
            Change?.Invoke();
        }

        static string FormulerVerdict(Configuration c, Rapport rapport, Mesures m, bool surchauffe)
        {
            string qualite = rapport.score >= 85 ? Tr.T("Machine haut de gamme") : rapport.score >= 65 ? Tr.T("Très bonne machine") : rapport.score >= 45 ? Tr.T("Machine correcte") : Tr.T("Machine modeste");
            string usage = c.Objectif == Objectif.Gamer ? Tr.T("pour jouer") : Tr.T("pour l'IA locale");
            string reserve = surchauffe ? Tr.T(" Le processeur chauffe trop : un meilleur refroidissement lui rendrait ses performances.")
                : m.bruitDb >= 40f ? Tr.T(" Elle se fait entendre en charge ({0} dB).", Mathf.RoundToInt(m.bruitDb))
                : Tr.T(" Elle reste fraîche et discrète en charge.");
            string goulot = m.goulot != null && m.goulot.equilibrePct > 0
                ? " " + Tr.T("Équilibre CPU/GPU : {0} %.", m.goulot.equilibrePct) : "";
            return Tr.T("{0} {1} : {2} sur 100.", qualite, usage, rapport.score) + reserve + goulot;
        }
    }
}
