using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Vue simplifiee de l'interieur d'une piece, affichee en mode Comprendre :
    // un schema a gauche, ce qu'il faut en retenir a droite.
    // Le schema reagit a l'etape en cours (coeurs au travail, memoire occupee).
    public static class VueInterieure
    {
        const int PointsCarteGraphique = 240;

        // Les pieces qui ont une vue interieure, dans l'ordre des boutons.
        public static readonly Emplacement[] Pieces = { Emplacement.Processeur, Emplacement.CarteGraphique, Emplacement.Memoire, Emplacement.Stockage };

        public static bool Existe(Emplacement e) =>
            e == Emplacement.Processeur || e == Emplacement.Memoire || e == Emplacement.Stockage || e == Emplacement.CarteGraphique;

        public static void Remplir(VisualElement conteneur, Piece piece, Etape etape, Comprendre comprendre, System.Action fermer)
        {
            conteneur.Clear();

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            var titre = Ui.Texte("À l'intérieur : " + piece.nom, 20, Palette.Accent, true);
            titre.style.flexShrink = 1;
            titre.style.whiteSpace = WhiteSpace.Normal;
            enTete.Add(titre);
            enTete.Add(Ui.Bouton("Fermer", fermer));
            conteneur.Add(enTete);

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.marginTop = 10;
            conteneur.Add(corps);

            var schema = new VisualElement();
            schema.style.width = 330;
            schema.style.flexShrink = 0;
            schema.style.marginRight = 16;
            schema.style.paddingLeft = schema.style.paddingRight = schema.style.paddingTop = schema.style.paddingBottom = 10;
            schema.style.backgroundColor = Palette.Etabli;
            Ui.Arrondir(schema, 10);
            corps.Add(schema);

            var notes = new VisualElement();
            notes.style.flexGrow = 1;
            notes.style.flexShrink = 1;
            corps.Add(notes);

            switch (piece.emplacement)
            {
                case Emplacement.Processeur: Processeur(schema, notes, piece, etape); break;
                case Emplacement.CarteGraphique: CarteGraphique(schema, notes, piece, etape, comprendre.EstActif(Noeud.CarteGraphique)); break;
                case Emplacement.Memoire: Memoire(schema, notes, piece, etape); break;
                case Emplacement.Stockage: Stockage(schema, notes, piece, comprendre.EstActif(Noeud.Stockage)); break;
            }
        }

        // ------------------------------------------------------------ processeur

        static void Processeur(VisualElement schema, VisualElement notes, Piece cpu, Etape etape)
        {
            int rapides = cpu.coeurs - cpu.coeursEconomes;
            schema.Add(Legende(cpu.coeursEconomes > 0 ? "Cœurs rapides" : "Cœurs"));
            schema.Add(GrilleCoeurs(rapides, 0, etape.coeurs, 33));
            if (cpu.coeursEconomes > 0)
            {
                schema.Add(Legende("Cœurs économes"));
                schema.Add(GrilleCoeurs(cpu.coeursEconomes, rapides, etape.coeurs, 24));
            }

            // Cache partage : sa longueur est proportionnelle a sa taille.
            schema.Add(Legende($"Cache partagé (L3) : {cpu.cacheMo} Mo"));
            var rail = new VisualElement();
            rail.style.height = 18;
            rail.style.backgroundColor = Palette.Ombre;
            Ui.Arrondir(rail, 4);
            var cache = new VisualElement();
            cache.style.height = 18;
            cache.style.width = Length.Percent(Mathf.Clamp01(cpu.cacheMo / 128f) * 100f);
            cache.style.backgroundColor = Palette.Or;
            Ui.Arrondir(cache, 4);
            rail.Add(cache);
            schema.Add(rail);

            int actifs = Mathf.Min(etape.coeurs, cpu.coeurs);
            notes.Add(Note($"{cpu.coeurs} cœurs : chacun exécute un programme à la fois. À cette étape, {actifs} travaillent."));
            if (cpu.coeursEconomes > 0)
                notes.Add(Note($"{rapides} cœurs rapides (les grands) pour les tâches lourdes, {cpu.coeursEconomes} cœurs économes (les petits) pour tout le reste."));
            notes.Add(Note("Le cache est une petite mémoire ultra-rapide gravée dans la puce : plus il est grand, moins le processeur attend la mémoire vive."));
            if (cpu.cacheMo >= 96)
                notes.Add(Note("Ce modèle empile une couche de cache en plus (3D V-Cache) : c'est ce qui le rend si bon en jeu."));
            notes.Add(Note($"Jusqu'à {cpu.watts} W consommés, et presque tout ressort en chaleur : d'où le refroidisseur posé dessus."));
        }

        static VisualElement GrilleCoeurs(int nombre, int premier, int actifs, int taille)
        {
            var grille = Grille();
            for (int i = 0; i < nombre; i++)
            {
                bool actif = premier + i < actifs;
                var coeur = Case(taille, actif ? Palette.Accent : Palette.Panneau, 5);
                // Petit cache prive de chaque coeur (L1 et L2).
                var prive = new VisualElement();
                prive.style.position = Position.Absolute;
                prive.style.left = prive.style.right = 4;
                prive.style.bottom = 4;
                prive.style.height = 4;
                prive.style.backgroundColor = Palette.Or;
                coeur.Add(prive);
                grille.Add(coeur);
            }
            return grille;
        }

        // ------------------------------------------------------------ carte graphique

        static void CarteGraphique(VisualElement schema, VisualElement notes, Piece gpu, Etape etape, bool auTravail)
        {
            schema.Add(Legende("Cœurs de calcul"));
            var grille = Grille();
            var points = new List<VisualElement>();
            for (int i = 0; i < PointsCarteGraphique; i++)
            {
                var point = Case(8, Palette.Panneau, 2);
                points.Add(point);
                grille.Add(point);
            }
            schema.Add(grille);
            // Au travail, les coeurs scintillent tous ensemble : ils calculent en parallele.
            if (auTravail)
                grille.schedule.Execute(() =>
                {
                    foreach (var p in points)
                        p.style.backgroundColor = Random.value < 0.6f ? Palette.Valide : Palette.Panneau;
                }).Every(160);

            schema.Add(Legende($"Mémoire vidéo : {etape.vramGo:0} sur {gpu.vramGo} Go"));
            schema.Add(Remplissage(etape.vramGo, gpu.vramGo));

            int parPoint = Mathf.Max(1, Mathf.RoundToInt(gpu.coeursGraphiques / (float)PointsCarteGraphique));
            notes.Add(Note($"Environ {gpu.coeursGraphiques:N0} petits cœurs".Replace(' ', ' ').Replace(' ', ' ')
                + $" : chaque point du schéma en représente {parPoint}. Chacun est simple, mais ils calculent tous en même temps."));
            notes.Add(Note(auTravail
                ? "À cette étape elle est au travail : les points scintillent ensemble."
                : "À cette étape elle attend : rien ne lui est demandé."));
            notes.Add(Note($"La mémoire vidéo ({gpu.vramGo} Go) garde sous la main ce que ces cœurs traitent : textures d'un jeu, ou modèle d'IA."));
            if (etape.vramGo > gpu.vramGo)
                notes.Add(Note("Ici elle déborde : le surplus reste en mémoire vive, beaucoup plus loin et plus lente d'accès.", Palette.Erreur));
            notes.Add(Note($"Jusqu'à {gpu.watts} W en pleine charge : c'est la pièce la plus gourmande du PC."));
        }

        // ------------------------------------------------------------ memoire vive

        static void Memoire(VisualElement schema, VisualElement notes, Piece ram, Etape etape)
        {
            const int pucesParBarrette = 8;
            int total = ram.barrettes * pucesParBarrette;
            int pleines = Mathf.RoundToInt(Mathf.Clamp01(etape.ramGo / ram.capaciteGo) * total);
            bool deborde = etape.ramGo > ram.capaciteGo;
            for (int b = 0; b < ram.barrettes; b++)
            {
                schema.Add(Legende($"Barrette {b + 1} : {ram.capaciteGo / ram.barrettes} Go"));
                var barrette = Grille();
                for (int i = 0; i < pucesParBarrette; i++)
                {
                    // Les barrettes se remplissent ensemble, puce apres puce.
                    bool pleine = i * ram.barrettes + b < pleines;
                    barrette.Add(Case(30, pleine ? (deborde ? Palette.Erreur : Palette.Valide) : Palette.Panneau, 4));
                }
                schema.Add(barrette);
            }

            notes.Add(Note($"{ram.capaciteGo} Go répartis sur {ram.barrettes} barrettes. À cette étape, les programmes en demandent {etape.ramGo:0} Go."));
            if (deborde)
                notes.Add(Note("C'est plus que ce qu'elle contient : le surplus part sur le SSD, bien plus lent.", Palette.Erreur));
            notes.Add(Note("Chaque puce contient des milliards de cases qui retiennent un 0 ou un 1 tant qu'elles sont alimentées : tout s'efface à l'extinction."));
            notes.Add(Note(ram.barrettes >= 2
                ? "Les barrettes travaillent par paires (double canal) : le processeur lit sur deux à la fois, donc plus vite."
                : "Une seule barrette : le processeur ne peut lire que sur un canal."));
            notes.Add(Note($"Norme {ram.typeMemoire} : c'est elle qui doit correspondre à la carte mère."));
        }

        // ------------------------------------------------------------ stockage

        static void Stockage(VisualElement schema, VisualElement notes, Piece ssd, bool lecture)
        {
            schema.Add(Legende("Contrôleur"));
            var controleur = Grille();
            var puce = Case(46, lecture ? Palette.Accent : Palette.Panneau, 5);
            controleur.Add(puce);
            schema.Add(controleur);

            schema.Add(Legende("Puces de mémoire flash"));
            var flash = Grille();
            var puces = new List<VisualElement>();
            for (int i = 0; i < 4; i++)
            {
                var p = Case(62, Palette.Panneau, 5);
                puces.Add(p);
                flash.Add(p);
            }
            schema.Add(flash);
            // En lecture, le controleur interroge les puces l'une apres l'autre.
            if (lecture)
            {
                int tour = 0;
                flash.schedule.Execute(() =>
                {
                    for (int i = 0; i < puces.Count; i++)
                        puces[i].style.backgroundColor = i == tour % puces.Count ? Palette.Accent : Palette.Panneau;
                    tour++;
                }).Every(220);
            }

            bool pcie5 = ssd.norme.Contains("5.0");
            string capacite = ssd.capaciteGo >= 1000 ? (ssd.capaciteGo / 1000) + " To" : ssd.capaciteGo + " Go";
            notes.Add(Note($"{capacite} sans aucune pièce mobile : les données sont piégées dans des cellules de mémoire flash, même PC éteint."));
            notes.Add(Note(lecture
                ? "À cette étape il est lu : le contrôleur va chercher les données dans les puces, l'une après l'autre."
                : "À cette étape il est au repos : tout ce qui sert est déjà en mémoire vive."));
            notes.Add(Note("Le contrôleur est le petit processeur du SSD : il sait où chaque fichier est rangé et répartit l'usure entre les cellules."));
            notes.Add(Note($"Liaison {ssd.norme} avec la carte mère : jusqu'à environ {(pcie5 ? 14 : 7)} Go par seconde en lecture."));
        }

        // ------------------------------------------------------------ briques

        static VisualElement Grille()
        {
            var g = new VisualElement();
            g.style.flexDirection = FlexDirection.Row;
            g.style.flexWrap = Wrap.Wrap;
            g.style.marginBottom = 8;
            return g;
        }

        static VisualElement Case(int taille, Color couleur, int marge)
        {
            var c = new VisualElement();
            c.style.width = c.style.height = taille;
            c.style.marginRight = c.style.marginBottom = marge;
            c.style.backgroundColor = couleur;
            Ui.Arrondir(c, Mathf.Max(2, taille / 8));
            return c;
        }

        static VisualElement Remplissage(float demande, float capacite)
        {
            var rail = new VisualElement();
            rail.style.height = 18;
            rail.style.backgroundColor = Palette.Ombre;
            Ui.Arrondir(rail, 4);
            float part = capacite <= 0 ? 0 : demande / capacite;
            var plein = new VisualElement();
            plein.style.height = 18;
            plein.style.width = Length.Percent(Mathf.Clamp01(part) * 100f);
            plein.style.backgroundColor = part > 1.001f ? Palette.Erreur : part > 0.85f ? Palette.Attention : Palette.Valide;
            Ui.Arrondir(plein, 4);
            rail.Add(plein);
            return rail;
        }

        static Label Legende(string contenu)
        {
            var l = Ui.Texte(contenu, 13, Palette.TexteDoux, true);
            l.style.marginBottom = 4;
            return l;
        }

        static VisualElement Note(string contenu) => Note(contenu, Palette.Accent);

        static VisualElement Note(string contenu, Color couleur) =>
            Ui.LignePoint(contenu, couleur, couleur == Palette.Erreur ? Palette.Erreur : Palette.Texte);
    }
}
