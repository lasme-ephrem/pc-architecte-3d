using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Vue simplifiee de l'interieur d'une piece, affichee en mode Comprendre :
    // un schema a gauche, ce qu'il faut en retenir a droite.
    // Le schema reagit a l'etape en cours (coeurs au travail, memoire occupee, liaisons actives).
    public static class VueInterieure
    {
        const int PointsCarteGraphique = 240;

        // Les pieces qui ont une vue interieure, dans l'ordre des boutons.
        public static readonly Emplacement[] Pieces =
        {
            Emplacement.Processeur, Emplacement.CarteGraphique, Emplacement.Memoire, Emplacement.Stockage, Emplacement.CarteMere, Emplacement.Alimentation
        };

        public static bool Existe(Emplacement e) => System.Array.IndexOf(Pieces, e) >= 0;

        public static void Remplir(VisualElement conteneur, Piece piece, Etape etape, Comprendre comprendre, Configuration config, System.Action fermer)
        {
            conteneur.Clear();

            var enTete = Ui.Ligne();
            enTete.style.justifyContent = Justify.SpaceBetween;
            enTete.Add(Ui.Paragraphe(Tr.T("À l'intérieur : {0}", Tr.T(piece.nom)), 20, Palette.Accent, true));
            enTete.Add(Ui.Bouton(Tr.T("Fermer"), fermer));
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
                case Emplacement.CarteMere: CarteMere(schema, notes, piece, comprendre, config); break;
                case Emplacement.Alimentation: Alimentation(schema, notes, piece, comprendre, config); break;
            }
        }

        // ------------------------------------------------------------ processeur

        static void Processeur(VisualElement schema, VisualElement notes, Piece cpu, Etape etape)
        {
            int rapides = cpu.coeurs - cpu.coeursEconomes;
            schema.Add(Legende(cpu.coeursEconomes > 0 ? Tr.T("Cœurs rapides") : Tr.T("Cœurs")));
            schema.Add(GrilleCoeurs(rapides, 0, etape.coeurs, 33));
            if (cpu.coeursEconomes > 0)
            {
                schema.Add(Legende(Tr.T("Cœurs économes")));
                schema.Add(GrilleCoeurs(cpu.coeursEconomes, rapides, etape.coeurs, 24));
            }

            // Cache partage : sa longueur est proportionnelle a sa taille.
            schema.Add(Legende(Tr.T("Cache partagé (L3) : {0} Mo", cpu.cacheMo)));
            schema.Add(Remplissage(cpu.cacheMo, 128f, Palette.Or));

            int actifs = Mathf.Min(etape.coeurs, cpu.coeurs);
            notes.Add(Note(Tr.T("{0} cœurs : chacun exécute un programme à la fois. À cette étape, {1} travaillent.", cpu.coeurs, actifs)));
            if (cpu.coeursEconomes > 0)
                notes.Add(Note(Tr.T("{0} cœurs rapides (les grands) pour les tâches lourdes, {1} cœurs économes (les petits) pour tout le reste.", rapides, cpu.coeursEconomes)));
            notes.Add(Note(Tr.T("Le cache est une petite mémoire ultra-rapide gravée dans la puce : plus il est grand, moins le processeur attend la mémoire vive.")));
            if (cpu.cacheMo >= 96)
                notes.Add(Note(Tr.T("Ce modèle empile une couche de cache en plus (3D V-Cache) : c'est ce qui le rend si bon en jeu.")));
            notes.Add(Note(Tr.T("Jusqu'à {0} W consommés, et presque tout ressort en chaleur : d'où le refroidisseur posé dessus.", cpu.watts)));
        }

        static VisualElement GrilleCoeurs(int nombre, int premier, int actifs, int taille)
        {
            var grille = Grille();
            for (int i = 0; i < nombre; i++)
            {
                var coeur = Case(taille, premier + i < actifs ? Palette.Accent : Palette.Panneau, 5);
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
            schema.Add(Legende(Tr.T("Cœurs de calcul")));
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

            schema.Add(Legende(Tr.T("Mémoire vidéo : {0} sur {1} Go", Mathf.RoundToInt(etape.vramGo), gpu.vramGo)));
            float part = etape.vramGo / gpu.vramGo;
            schema.Add(Remplissage(etape.vramGo, gpu.vramGo, part > 1.001f ? Palette.Erreur : part > 0.85f ? Palette.Attention : Palette.Valide));

            if (gpu.coeursGraphiques > 0)
            {
                int parPoint = Mathf.Max(1, Mathf.RoundToInt(gpu.coeursGraphiques / (float)PointsCarteGraphique));
                notes.Add(Note(Tr.T("Environ {0} petits cœurs : chaque point du schéma en représente {1}. Chacun est simple, mais ils calculent tous en même temps.", Tr.Nombre(gpu.coeursGraphiques), parPoint)));
            }
            else
                notes.Add(Note(Tr.T("Des milliers de petits cœurs, représentés ici par des points. Chacun est simple, mais ils calculent tous en même temps.")));
            notes.Add(Note(auTravail
                ? Tr.T("À cette étape elle est au travail : les points scintillent ensemble.")
                : Tr.T("À cette étape elle attend : rien ne lui est demandé.")));
            notes.Add(Note(Tr.T("La mémoire vidéo ({0} Go) garde sous la main ce que ces cœurs traitent : textures d'un jeu, ou modèle d'IA.", gpu.vramGo)));
            if (etape.vramGo > gpu.vramGo)
                notes.Add(Note(Tr.T("Ici elle déborde : le surplus reste en mémoire vive, beaucoup plus loin et plus lente d'accès."), Palette.Erreur));
            notes.Add(Note(Tr.T("Jusqu'à {0} W en pleine charge : c'est la pièce la plus gourmande du PC.", gpu.watts)));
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
                schema.Add(Legende(Tr.T("Barrette {0} : {1} Go", b + 1, ram.capaciteGo / ram.barrettes)));
                var barrette = Grille();
                for (int i = 0; i < pucesParBarrette; i++)
                {
                    // Les barrettes se remplissent ensemble, puce apres puce.
                    bool pleine = i * ram.barrettes + b < pleines;
                    barrette.Add(Case(ram.barrettes > 2 ? 22 : 30, pleine ? (deborde ? Palette.Erreur : Palette.Valide) : Palette.Panneau, 4));
                }
                schema.Add(barrette);
            }

            notes.Add(Note(Tr.T("{0} Go répartis sur {1} barrettes. À cette étape, les programmes en demandent {2} Go.", ram.capaciteGo, ram.barrettes, Mathf.RoundToInt(etape.ramGo))));
            if (deborde)
                notes.Add(Note(Tr.T("C'est plus que ce qu'elle contient : le surplus part sur le SSD, bien plus lent."), Palette.Erreur));
            notes.Add(Note(Tr.T("Chaque puce contient des milliards de cases qui retiennent un 0 ou un 1 tant qu'elles sont alimentées : tout s'efface à l'extinction.")));
            notes.Add(Note(Tr.T("Les barrettes travaillent par paires (double canal) : le processeur lit sur deux à la fois, donc plus vite.")));
            notes.Add(Note(Tr.T("Norme {0} à {1} MHz : c'est la norme qui doit correspondre à la carte mère.", ram.typeMemoire, ram.frequence)));
        }

        // ------------------------------------------------------------ stockage

        static void Stockage(VisualElement schema, VisualElement notes, Piece ssd, bool actif)
        {
            schema.Add(Legende(Tr.T("Contrôleur")));
            var controleur = Grille();
            controleur.Add(Case(46, actif ? Palette.Accent : Palette.Panneau, 5));
            schema.Add(controleur);

            schema.Add(Legende(Tr.T("Puces de mémoire flash")));
            var flash = Grille();
            var puces = new List<VisualElement>();
            for (int i = 0; i < 4; i++)
            {
                var p = Case(62, Palette.Panneau, 5);
                puces.Add(p);
                flash.Add(p);
            }
            schema.Add(flash);
            // En activite, le controleur interroge les puces l'une apres l'autre.
            if (actif)
            {
                int tour = 0;
                flash.schedule.Execute(() =>
                {
                    for (int i = 0; i < puces.Count; i++)
                        puces[i].style.backgroundColor = i == tour % puces.Count ? Palette.Accent : Palette.Panneau;
                    tour++;
                }).Every(220);
            }

            string capacite = ssd.capaciteGo >= 1000 ? (ssd.capaciteGo / 1000) + " To" : ssd.capaciteGo + " Go";
            notes.Add(Note(Tr.T("{0} sans aucune pièce mobile : les données sont piégées dans des cellules de mémoire flash, même PC éteint.", capacite)));
            notes.Add(Note(actif
                ? Tr.T("À cette étape il travaille : le contrôleur va d'une puce à l'autre.")
                : Tr.T("À cette étape il est au repos : tout ce qui sert est déjà en mémoire vive.")));
            notes.Add(Note(Tr.T("Le contrôleur est le petit processeur du SSD : il sait où chaque fichier est rangé et répartit l'usure entre les cellules.")));
            notes.Add(Note(Tr.T("Liaison {0} avec la carte mère : jusqu'à {1} Mo par seconde en lecture.", ssd.norme, Tr.Nombre(ssd.debitMo))));
        }

        // ------------------------------------------------------------ carte mere

        static void CarteMere(VisualElement schema, VisualElement notes, Piece carte, Comprendre comprendre, Configuration config)
        {
            VisualElement grille = Grille();
            // Chaque zone de la carte s'allume quand la piece qu'elle relie travaille.
            void Zone(string nom, Noeud noeud, int largeur)
            {
                bool active = comprendre.EstActif(noeud);
                var zone = new VisualElement();
                zone.style.width = largeur;
                zone.style.height = 44;
                zone.style.marginRight = zone.style.marginBottom = 6;
                zone.style.backgroundColor = active ? Palette.Accent : Palette.Panneau;
                zone.style.alignItems = Align.Center;
                zone.style.justifyContent = Justify.Center;
                Ui.Arrondir(zone, 6);
                var texte = Ui.Paragraphe(nom, 12, active ? Palette.Ombre : Palette.TexteDoux, true);
                texte.style.unityTextAlign = TextAnchor.MiddleCenter;
                zone.Add(texte);
                grille.Add(zone);
            }
            schema.Add(Legende(Tr.T("Ce que relie la carte")));
            Zone(Tr.T("Socket du processeur"), Noeud.Processeur, 148);
            Zone(Tr.T("Fentes mémoire"), Noeud.Memoire, 148);
            Zone(Tr.T("Port PCIe (carte graphique)"), Noeud.CarteGraphique, 148);
            Zone(Tr.T("Emplacement M.2 (SSD)"), Noeud.Stockage, 148);
            Zone(Tr.T("Prises d'alimentation"), Noeud.Alimentation, 148);
            Zone(Tr.T("Micrologiciel et réseau"), Noeud.CarteMere, 148);
            schema.Add(grille);

            notes.Add(Note(Tr.T("La carte mère ne calcule rien : elle fait circuler. Des milliers de pistes de cuivre relient chaque pièce au processeur.")));
            notes.Add(Note(Tr.T("Socket {0} : c'est lui qui décide quels processeurs elle accepte.", carte.socket)));
            notes.Add(Note(Tr.T("Ports PCIe de génération {0} : chaque génération double le débit de la précédente.", carte.generationPcie)));
            notes.Add(Note(Tr.T("Son étage d'alimentation transforme le 12 V en la tension très basse (environ 1 V) que réclame le processeur.")));
            notes.Add(Note(carte.wifi ? Tr.T("Elle intègre le Wi-Fi et le réseau filaire.") : Tr.T("Elle n'a que le réseau filaire : pour le Wi-Fi, il faut une carte d'extension.")));
        }

        // ------------------------------------------------------------ alimentation

        static void Alimentation(VisualElement schema, VisualElement notes, Piece alim, Comprendre comprendre, Configuration config)
        {
            var mesures = Mesures.Calculer(config);
            var cpu = config.Obtenir(Emplacement.Processeur);
            var gpu = config.Obtenir(Emplacement.CarteGraphique);
            // Puissance demandee a cette etape : chaque piece tire fort quand elle travaille, peu sinon.
            float demande = 60f + (comprendre.EstActif(Noeud.Processeur) ? cpu.watts : cpu.watts * 0.15f) + (comprendre.EstActif(Noeud.CarteGraphique) ? gpu.watts : gpu.watts * 0.1f);
            float charge = demande / alim.puissanceW;

            schema.Add(Legende(Tr.T("Puissance fournie : {0} sur {1} W", Mathf.RoundToInt(demande), alim.puissanceW)));
            schema.Add(Remplissage(demande, alim.puissanceW, charge > 1f ? Palette.Erreur : charge > 0.85f ? Palette.Attention : Palette.Valide));
            schema.Add(Legende(Tr.T("Perdu en chaleur : {0} W", Mathf.RoundToInt(demande / mesures.rendement - demande))));
            schema.Add(Remplissage(demande / mesures.rendement - demande, alim.puissanceW * 0.15f, Palette.Or));
            schema.Add(Legende(Tr.T("Tensions de sortie")));
            var rails = Grille();
            foreach (var rail in new[] { "12 V", "5 V", "3,3 V" })
            {
                var c = Case(92, Palette.Panneau, 6);
                c.style.height = 34;
                c.style.alignItems = Align.Center;
                c.style.justifyContent = Justify.Center;
                c.Add(Ui.Texte(rail, 14, Palette.Texte, true));
                rails.Add(c);
            }
            schema.Add(rails);

            notes.Add(Note(Tr.T("Elle transforme le 230 V alternatif de la prise en trois tensions continues. Le 12 V nourrit le processeur et la carte graphique : c'est lui qui compte.")));
            notes.Add(Note(Tr.T("À cette étape, le PC lui demande environ {0} W : {1} % de ce qu'elle peut fournir.", Mathf.RoundToInt(demande), Mathf.RoundToInt(charge * 100f))));
            notes.Add(Note(Tr.T("Certification 80 Plus {0} : elle rend environ {1} % du courant tiré à la prise, le reste chauffe.", alim.certification, Mathf.RoundToInt(mesures.rendement * 100f))));
            notes.Add(Note(Tr.T("En pleine charge, ce PC lui demande {0} W. Une alimentation tourne au mieux entre la moitié et les trois quarts de sa puissance.", mesures.wattsComposants)));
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

        static VisualElement Remplissage(float valeur, float maximum, Color couleur)
        {
            var rail = new VisualElement();
            rail.style.height = 18;
            rail.style.marginBottom = 8;
            rail.style.backgroundColor = Palette.Ombre;
            Ui.Arrondir(rail, 4);
            var plein = new VisualElement();
            plein.style.height = 18;
            plein.style.width = Length.Percent(Mathf.Clamp01(maximum <= 0 ? 0 : valeur / maximum) * 100f);
            plein.style.backgroundColor = couleur;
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
