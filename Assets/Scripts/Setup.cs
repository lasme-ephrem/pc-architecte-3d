using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PCArchitecte
{
    // Les familles d'articles du mode « Mon setup » : tout ce qui entoure le PC.
    public enum FamilleSetup { Bureau, Chaise, Clavier, Souris, Tapis, Casque, Micro, Webcam, Enceintes, Manette, Bras, Lumiere, Accessoire, Deco }

    // Un article du setup : un vrai produit (References) range dans une famille.
    public class ArticleSetup
    {
        public FamilleSetup famille;
        public Reference reference;
        public string id => reference.id;
        public string Nom => reference.Nom;
        public int Prix => Mathf.RoundToInt(reference.prix);
    }

    // Ou un article est pose dans la piece (metres, repere du bureau) ; garde dans la sauvegarde du profil.
    [Serializable]
    public class PlacementSetup
    {
        public string id;
        public float x, z;          // position sur le plateau ou au sol
        public float angle;         // rotation autour de la verticale, en degres
    }

    [Serializable]
    public class SetupSauve
    {
        public List<PlacementSetup> articles = new List<PlacementSetup>();
        public int mur, sol, ambiance;      // indices dans les nuanciers de la piece
        public float hauteurBureau = 0.74f; // bureaux assis-debout
        public float hauteurEcran = 0.12f;  // rehausse de l'ecran au-dessus du plateau
        public float hauteurChaise = 0.46f;
        public float distanceEcran = 0.62f; // des yeux a l'ecran
    }

    // Catalogue et etat du setup du joueur. La piece en 3D est construite par PieceSetup, l'interface par VueSetup.
    public static class Setup
    {
        static List<ArticleSetup> catalogue;

        static readonly Dictionary<string, FamilleSetup> Prefixes = new Dictionary<string, FamilleSetup>
        {
            { "bureau-", FamilleSetup.Bureau }, { "chaise-", FamilleSetup.Chaise }, { "clavier-", FamilleSetup.Clavier }, { "souris-", FamilleSetup.Souris },
            { "tapis-", FamilleSetup.Tapis }, { "casque-", FamilleSetup.Casque }, { "micro-", FamilleSetup.Micro }, { "webcam-", FamilleSetup.Webcam },
            { "enceintes-", FamilleSetup.Enceintes }, { "manette-", FamilleSetup.Manette }, { "bras-", FamilleSetup.Bras }, { "lumiere-", FamilleSetup.Lumiere },
            { "accessoire-", FamilleSetup.Accessoire }, { "deco-", FamilleSetup.Deco },
        };

        public static List<ArticleSetup> Catalogue
        {
            get
            {
                if (catalogue != null) return catalogue;
                catalogue = new List<ArticleSetup>();
                foreach (var r in References.Setup)
                    foreach (var paire in Prefixes)
                        if (r.id.StartsWith(paire.Key))
                        {
                            catalogue.Add(new ArticleSetup { famille = paire.Value, reference = r });
                            break;
                        }
                return catalogue;
            }
        }

        public static IEnumerable<ArticleSetup> Pour(FamilleSetup f) => Catalogue.Where(a => a.famille == f).OrderBy(a => a.Prix);

        public static ArticleSetup Trouver(string id) => Catalogue.FirstOrDefault(a => a.id == id);

        // Une seule piece de ces familles a la fois : en choisir une autre remplace la premiere.
        public static bool Unique(FamilleSetup f) =>
            f == FamilleSetup.Bureau || f == FamilleSetup.Chaise || f == FamilleSetup.Clavier || f == FamilleSetup.Souris || f == FamilleSetup.Tapis
            || f == FamilleSetup.Casque || f == FamilleSetup.Micro || f == FamilleSetup.Webcam || f == FamilleSetup.Enceintes || f == FamilleSetup.Bras;

        public static string NomFamille(FamilleSetup f)
        {
            switch (f)
            {
                case FamilleSetup.Bureau: return Tr.T("Bureau");
                case FamilleSetup.Chaise: return Tr.T("Chaise");
                case FamilleSetup.Clavier: return Tr.T("Clavier");
                case FamilleSetup.Souris: return Tr.T("Souris");
                case FamilleSetup.Tapis: return Tr.T("Tapis de souris");
                case FamilleSetup.Casque: return Tr.T("Casque");
                case FamilleSetup.Micro: return Tr.T("Micro");
                case FamilleSetup.Webcam: return Tr.T("Webcam");
                case FamilleSetup.Enceintes: return Tr.T("Enceintes");
                case FamilleSetup.Manette: return Tr.T("Manette");
                case FamilleSetup.Bras: return Tr.T("Bras d'écran");
                case FamilleSetup.Lumiere: return Tr.T("Éclairage");
                case FamilleSetup.Accessoire: return Tr.T("Accessoires");
                case FamilleSetup.Deco: return Tr.T("Décoration");
            }
            return f.ToString();
        }

        public static string Picto(FamilleSetup f)
        {
            switch (f)
            {
                case FamilleSetup.Bureau: return "bureau";
                case FamilleSetup.Chaise: return "chaise";
                case FamilleSetup.Clavier: return "clavier";
                case FamilleSetup.Souris: return "souris";
                case FamilleSetup.Tapis: return "tapis";
                case FamilleSetup.Casque: return "casque";
                case FamilleSetup.Micro: return "micro";
                case FamilleSetup.Webcam: return "webcam";
                case FamilleSetup.Enceintes: return "enceintes";
                case FamilleSetup.Manette: return "manette";
                case FamilleSetup.Bras: return "ecran";
                case FamilleSetup.Lumiere: return "lumiere";
                case FamilleSetup.Accessoire: return "prise";
                case FamilleSetup.Deco: return "plante";
            }
            return "piece";
        }

        // ------------------------------------------------------------ etat du joueur (garde dans son profil)

        public static SetupSauve Etat => Sauvegardes.Setup;

        public static event Action Change;

        public static void Signaler()
        {
            Sauvegardes.EnregistrerSetup();
            Change?.Invoke();
        }

        public static IEnumerable<ArticleSetup> ArticlesChoisis()
        {
            foreach (var p in Etat.articles)
            {
                var a = Trouver(p.id);
                if (a != null) yield return a;
            }
        }

        public static bool Choisi(string id) => Etat.articles.Exists(p => p.id == id);

        public static ArticleSetup Choix(FamilleSetup f) => ArticlesChoisis().FirstOrDefault(a => a.famille == f);

        public static PlacementSetup Placement(string id) => Etat.articles.Find(p => p.id == id);

        public static int Total() => ArticlesChoisis().Sum(a => a.Prix);

        // Ajoute l'article (en remplacant celui de la meme famille si elle n'en admet qu'un).
        public static void Ajouter(ArticleSetup a) => Poser(a, true);

        static readonly string[] Depart = { "bureau-ikea-lagkapten-adils-140", "chaise-ikea-markus", "clavier-logitech-g413-tkl-se",
            "souris-logitech-g203", "tapis-steelseries-qck-plus", "lumiere-benq-screenbar" };

        public static int PrixDepart => Depart.Sum(id => Trouver(id).Prix);

        public static void Equiper()
        {
            if (Etat.articles.Count != 0) return;
            foreach (var id in Depart) Poser(Trouver(id), false);
            Signaler();
        }

        static void Poser(ArticleSetup a, bool signaler)
        {
            if (a == null || Choisi(a.id)) return;
            float x = 0f, z = 0f, angle = 0f;
            if (Unique(a.famille))
            {
                var ancien = Choix(a.famille);
                if (ancien != null)
                {
                    var place = Placement(ancien.id);
                    x = place.x; z = place.z; angle = place.angle;
                    Etat.articles.Remove(place);
                }
                else PlaceParDefaut(a.famille, out x, out z);
            }
            else PlaceParDefaut(a.famille, out x, out z, Etat.articles.Count(p => Trouver(p.id)?.famille == a.famille));
            Etat.articles.Add(new PlacementSetup { id = a.id, x = x, z = z, angle = angle });
            if (signaler) Signaler();
        }

        public static void Retirer(string id)
        {
            if (Etat.articles.RemoveAll(p => p.id == id) > 0) Signaler();
        }

        public static void Vider()
        {
            Etat.articles.Clear();
            Signaler();
        }

        // Ou poser un article qu'on vient de choisir (metres ; x vers la droite, z vers le joueur, origine au centre du plateau).
        public static void PlaceParDefaut(FamilleSetup f, out float x, out float z, int rang = 0)
        {
            x = 0f; z = 0f;
            switch (f)
            {
                case FamilleSetup.Clavier: x = -0.05f; z = 0.16f; break;
                case FamilleSetup.Souris: x = 0.36f; z = 0.17f; break;
                case FamilleSetup.Tapis: x = 0.1f; z = 0.16f; break;
                case FamilleSetup.Casque: x = -0.62f; z = 0.05f; break;
                case FamilleSetup.Micro: x = -0.42f; z = -0.05f; break;
                case FamilleSetup.Webcam: x = 0f; z = -0.22f; break;
                case FamilleSetup.Enceintes: x = 0f; z = -0.2f; break;
                case FamilleSetup.Manette: x = 0.58f - rang * 0.2f; z = 0.02f; break;
                case FamilleSetup.Lumiere: x = 0.6f - rang * 0.25f; z = -0.2f; break;
                case FamilleSetup.Accessoire: x = -0.55f + rang * 0.18f; z = 0.22f; break;
                case FamilleSetup.Deco: x = 0.62f - rang * 0.2f; z = -0.24f; break;
            }
        }

        // ------------------------------------------------------------ ergonomie

        public struct Conseil { public bool bon; public string texte; }

        // Note d'ergonomie sur 100 et conseils : hauteur du bureau, de la chaise, de l'ecran, distance des yeux.
        public static int Ergonomie(out List<Conseil> conseils)
        {
            var liste = new List<Conseil>();
            conseils = liste;
            var e = Etat;
            var bureau = Choix(FamilleSetup.Bureau);
            var chaise = Choix(FamilleSetup.Chaise);
            float note = 0f;
            void Juger(float points, bool bon, string siBon, string sinon)
            {
                if (bon) note += points;
                liste.Add(new Conseil { bon = bon, texte = bon ? siBon : sinon });
            }
            if (bureau == null || chaise == null)
            {
                conseils.Add(new Conseil { bon = false, texte = Tr.T("Choisis un bureau et une chaise pour juger la posture.") });
                return 0;
            }
            // Assis, les avant-bras doivent etre a plat : le plateau arrive une trentaine de centimetres au-dessus de l'assise.
            float ecart = e.hauteurBureau - e.hauteurChaise;
            bool debout = e.hauteurBureau > 0.95f;
            Juger(25, debout || (ecart >= 0.24f && ecart <= 0.32f), debout ? Tr.T("Bureau en position debout : alterne assis et debout dans la journée.") : Tr.T("Plateau à la bonne hauteur : avant-bras à plat, épaules relâchées."),
                ecart < 0.24f ? Tr.T("Plateau trop bas ou chaise trop haute : tu te voûtes. Vise 25 à 30 cm entre l'assise et le plateau.") : Tr.T("Plateau trop haut ou chaise trop basse : tes épaules remontent. Vise 25 à 30 cm entre l'assise et le plateau."));
            Juger(20, e.hauteurChaise >= 0.42f && e.hauteurChaise <= 0.52f, Tr.T("Assise à bonne hauteur : pieds à plat, genoux à angle droit."),
                e.hauteurChaise < 0.42f ? Tr.T("Assise trop basse : les genoux remontent au-dessus des hanches.") : Tr.T("Assise trop haute : les pieds ne reposent plus à plat (un repose-pieds aide)."));
            // Le haut de l'ecran au niveau des yeux : pour un 27 pouces, le pied doit monter l'ecran d'environ 10 a 18 cm.
            Juger(20, e.hauteurEcran >= 0.08f && e.hauteurEcran <= 0.2f, Tr.T("Haut de l'écran au niveau des yeux : la nuque reste droite."),
                e.hauteurEcran < 0.08f ? Tr.T("Écran trop bas : tu penches la tête. Remonte-le avec un bras ou une rehausse.") : Tr.T("Écran trop haut : tu lèves le menton. Descends-le."));
            Juger(15, e.distanceEcran >= 0.5f && e.distanceEcran <= 0.8f, Tr.T("Écran à bonne distance : environ une longueur de bras."),
                e.distanceEcran < 0.5f ? Tr.T("Écran trop près : les yeux fatiguent. Recule-le à une longueur de bras.") : Tr.T("Écran trop loin : tu te penches pour lire. Rapproche-le."));
            string soutien = chaise.reference.Texte("soutien_lombaire");
            Juger(10, soutien.StartsWith("oui") || soutien.StartsWith("réglable"), Tr.T("La chaise soutient le bas du dos."), Tr.T("Cette chaise ne soutient pas le bas du dos : pense à te lever souvent."));
            bool lumiere = Choix(FamilleSetup.Lumiere) != null;
            Juger(10, lumiere, Tr.T("Un éclairage d'appoint repose les yeux le soir."), Tr.T("Sans lumière d'appoint, l'écran est la seule source le soir : les yeux fatiguent."));
            return Mathf.RoundToInt(note);
        }
    }
}
