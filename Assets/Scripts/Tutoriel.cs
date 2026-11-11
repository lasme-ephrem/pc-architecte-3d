using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Premier montage guide : une consigne a la fois, qui avance toute seule quand elle est remplie.
    public class Tutoriel : MonoBehaviour
    {
        class Pas
        {
            public string titre;
            public string texte;
            public Emplacement? selection;      // emplacement a ouvrir dans le catalogue
            public Func<bool> rempli;
        }

        public bool Actif { get; private set; }
        public int Index { get; private set; }
        public int Nombre => pas.Count;
        public string Titre => Actif ? pas[Index].titre : "";
        public string Texte => Actif ? pas[Index].texte : "";
        public event Action Change;

        Atelier atelier;
        readonly List<Pas> pas = new List<Pas>();

        void Awake() => atelier = GetComponent<Atelier>();

        public void Commencer()
        {
            Construire();
            Actif = true;
            Index = 0;
            Entrer();
            Change?.Invoke();
        }

        // Reecrit les consignes dans la langue en cours, sans perdre l'etape.
        public void Retraduire()
        {
            if (!Actif) return;
            int etape = Index;
            Construire();
            Index = Mathf.Min(etape, pas.Count - 1);
            Change?.Invoke();
        }

        public void Arreter()
        {
            if (!Actif) return;
            Actif = false;
            Sauvegardes.Reglages.tutorielVu = true;
            Sauvegardes.EnregistrerReglages();
            Change?.Invoke();
        }

        void Update()
        {
            if (!Actif || atelier.Etat != EtatJeu.Atelier) return;
            // On saute d'un coup toutes les consignes deja remplies (le joueur peut aller plus vite que le guide).
            bool avance = false;
            while (Index < pas.Count && pas[Index].rempli())
            {
                Index++;
                avance = true;
            }
            if (!avance) return;
            if (Index >= pas.Count)
            {
                Arreter();
                atelier.Dire(Tr.T("Guide terminé. Tu sais monter un PC : essaie maintenant un montage libre ou un défi."), Niveau.Ok);
                return;
            }
            Entrer();
            Change?.Invoke();
        }

        void Entrer()
        {
            var selection = pas[Index].selection;
            if (selection.HasValue && !atelier.Comprendre.Actif) atelier.Selectionner(selection.Value);
        }

        void Construire()
        {
            pas.Clear();
            var c = atelier.Config;
            bool Monte(Emplacement e) => c.Obtenir(e) != null;
            void P(string titre, string texte, Emplacement? selection, Func<bool> rempli) =>
                pas.Add(new Pas { titre = Tr.T(titre), texte = Tr.T(texte), selection = selection, rempli = rempli });

            P("Le boîtier", "Tout commence par le boîtier. Dans le catalogue à droite, choisis la « Tour moyenne aérée » : clique « Installer », ou attrape sa carte et glisse-la sur l'établi.",
                Emplacement.Boitier, () => Monte(Emplacement.Boitier));
            P("L'alimentation", "Elle se loge en bas du boîtier. Une 650 W ou 750 W suffit pour un premier PC : on vérifiera plus tard.",
                Emplacement.Alimentation, () => Monte(Emplacement.Alimentation));
            P("La carte mère", "C'est elle qui relie toutes les pièces. Regarde bien son socket (AM5 ou LGA1851) : le processeur devra avoir le même.",
                Emplacement.CarteMere, () => Monte(Emplacement.CarteMere));
            P("Le processeur", "Choisis un processeur du même socket que ta carte mère. Les autres sont marqués « Ne rentre pas », avec la raison.",
                Emplacement.Processeur, () => Monte(Emplacement.Processeur));
            P("Le levier du socket", "Le processeur est posé, pas encore tenu. Clique l'étiquette verte près de lui, ou la ligne verte sous l'étape Processeur, à gauche.",
                null, () => c.Faite(Finition.LevierSocket));
            P("La pâte thermique", "Dépose la pâte thermique maintenant : une fois le refroidisseur posé, il sera trop tard. C'est l'oubli le plus courant.",
                null, () => c.Faite(Finition.PateThermique) || Monte(Emplacement.Refroidissement));
            P("Le refroidissement", "Choisis un refroidisseur qui évacue au moins autant de watts que le processeur en consomme. Les deux chiffres sont sur leurs fiches.",
                Emplacement.Refroidissement, () => Monte(Emplacement.Refroidissement));
            P("La mémoire vive", "Installe des barrettes DDR5, puis enclenche leurs clips (étiquette verte). 32 Go est le bon point de départ.",
                Emplacement.Memoire, () => Monte(Emplacement.Memoire) && c.Faite(Finition.ClipsMemoire));
            P("Le stockage", "Pose un SSD sur la carte mère, puis visse-le.",
                Emplacement.Stockage, () => Monte(Emplacement.Stockage) && c.Faite(Finition.VisStockage));
            P("La carte graphique", "La pièce maîtresse d'un PC de jeu. Vérifie qu'elle rentre dans le boîtier, installe-la, puis visse-la.",
                Emplacement.CarteGraphique, () => Monte(Emplacement.CarteGraphique) && c.Faite(Finition.VisCarteGraphique));
            P("Le câblage", "Reste à tout brancher. Fais les gestes surlignés en vert dans la liste de gauche : câble 24 broches, câble du processeur, câble de la carte graphique, ventilateurs.",
                null, () => c.FinitionsRestantes == 0);
            P("Le diagnostic", "Regarde le panneau du bas. S'il signale un point « Bloquant », corrige-le : il t'explique quoi faire. Le but est de lire « Ce PC démarre ».",
                null, () => Diagnostic.Analyser(c).Pret);
            P("L'allumage", "Le moment de vérité : clique « Allumer le PC », en haut de l'écran, et regarde-le démarrer.",
                null, () => atelier.Banc.Etat == EtatBanc.Bureau || atelier.Banc.Etat == EtatBanc.Test || atelier.Banc.Etat == EtatBanc.Resultats);
            P("Le test", "Ton PC tourne. Clique « Lancer le test de performance » pour voir ce qu'il vaut.",
                null, () => atelier.Banc.Etat == EtatBanc.Resultats);
            P("Le système", "Ton PC est neuf : son SSD est vide. Clique « Voir l'écran », en haut, puis installe Windows ou Linux depuis la clé. Reviens ensuite à l'atelier.",
                null, () => c.Systeme.Length > 0);
            P("Comprendre", "Dernière étape : clique « Comprendre », en haut. Tu y verras ce qui circule dans ton PC quand il travaille.",
                null, () => atelier.Comprendre.Actif);
        }

        // Panneau du guide, affiche en haut de la vue 3D.
        public void Remplir(VisualElement panneau)
        {
            panneau.Clear();
            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Texte(Tr.T("Guide, étape {0} sur {1} : {2}", Index + 1, Nombre, Titre), 17, Palette.Or, true));
            enTete.Add(Ui.PetitBouton(Tr.T("Quitter le guide"), Arreter));
            panneau.Add(enTete);
            var texte = Ui.Paragraphe(Texte, 16, Palette.Texte);
            texte.style.marginTop = 6;
            panneau.Add(texte);
        }
    }
}
