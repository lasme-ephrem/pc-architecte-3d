using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Devant l'ecran du PC allume : ce qu'on y voit vraiment, du premier ecran de la carte mere jusqu'au bureau.
    //   - demarrage : la carte mere annonce les pieces qu'elle a reconnues (Suppr ouvre le BIOS) ;
    //   - sans systeme : il faut en installer un (Windows, Linux, ou les deux en double demarrage) ;
    //   - bureau : six applications qui lisent le montage (materiel et pilotes, moniteur, jeux, assistant d'IA, affichage, disques).
    // Tous les chiffres viennent des memes calculs que le diagnostic de l'atelier (Mesures).
    public class VueEcran : MonoBehaviour
    {
        enum Phase { Eteint, Demarrage, Amorce, SansSysteme, Installation, Chargement, Bureau, Bios }

        public static string NomSysteme(string s) =>
            s == "windows" ? "Windows 11" : s == "linux" ? "Linux" : s == "double" ? Tr.T("Windows 11 et Linux") : Tr.T("aucun système");

        Atelier atelier;
        VisualElement racine, dalle;
        Label horloge;
        bool lie, actif;
        Phase phase = Phase.Eteint;
        float chrono;
        Action<float> animer;               // ce qui bouge a chaque image dans la phase ou l'application en cours
        string systemeActif = "windows";    // celui qui tourne (en double demarrage, celui qu'on a choisi)
        string application;                 // application ouverte sur le bureau (null : aucune)
        bool bienvenue;                     // premier bureau apres une installation

        // Installation
        int etape;
        string choixSysteme = "windows";
        bool donneesSeparees;
        float progression;

        // Etat des applications
        bool enCharge = true;
        int jeuChoisi = 1, modeleChoisi, questionChoisie = -1, hertzChoisis = 1;
        float installationPilotes = -1f;

        static readonly Color Nuit = new Color(0.02f, 0.03f, 0.05f);
        static readonly Color TexteBios = new Color(0.78f, 0.86f, 0.96f);

        Configuration Config => atelier.Config;

        public void Lier(Atelier a, VisualElement conteneur)
        {
            atelier = a;
            racine = conteneur;
            if (!lie)
            {
                lie = true;
                atelier.Config.BiosChange += () => { if (actif && phase == Phase.Bios) Dessiner(); };
            }
            if (actif) Construire();
        }

        public void Activer(bool etat)
        {
            if (etat == actif) return;
            actif = etat;
            if (!actif)
            {
                phase = Phase.Eteint;
                animer = null;
                racine?.Clear();
                return;
            }
            Construire();
            Aller(Phase.Demarrage);
        }

        void Construire()
        {
            racine.Clear();
            racine.style.flexDirection = FlexDirection.Column;
            racine.style.backgroundColor = Color.black;

            // Bandeau du moniteur : quel ecran on regarde, et de quoi revenir a l'atelier.
            var bandeau = Ui.Ligne();
            bandeau.style.backgroundColor = Ui.FondPlein;
            bandeau.style.flexShrink = 0;
            Ui.Remplissage(bandeau, 16, 7);
            var ecran = Config.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            var picto = Pictos.Creer("ecran", 18, Palette.Accent);
            picto.style.marginRight = 10;
            bandeau.Add(picto);
            var nom = Ui.Texte(ecran.nom + "  ·  " + ecran.definition + "  ·  " + ecran.hertz + " Hz", 14, Palette.TexteDoux, true);
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            nom.style.overflow = Overflow.Hidden;
            nom.style.whiteSpace = WhiteSpace.NoWrap;
            nom.style.textOverflow = TextOverflow.Ellipsis;
            bandeau.Add(nom);
            var redemarrer = Ui.BoutonPicto("retablir", Tr.T("Redémarrer"), () => Aller(Phase.Demarrage), false, 15);
            Ui.Remplissage(redemarrer, 11, 5);
            redemarrer.style.marginRight = 8;
            bandeau.Add(redemarrer);
            var retour = Ui.BoutonPicto("fleche-gauche", Tr.T("Retour à l'atelier"), () => atelier.AllerA(EtatJeu.Atelier), true, 15);
            Ui.Remplissage(retour, 11, 5);
            bandeau.Add(retour);
            racine.Add(bandeau);

            dalle = new VisualElement();
            dalle.style.flexGrow = 1;
            dalle.style.backgroundColor = Color.black;
            dalle.style.overflow = Overflow.Hidden;
            racine.Add(dalle);
        }

        void Aller(Phase p)
        {
            phase = p;
            chrono = 0f;
            if (p != Phase.Bureau) application = null;
            Dessiner();
        }

        void Update()
        {
            if (!actif || dalle == null) return;
            float dt = Time.unscaledDeltaTime;
            chrono += dt;
            animer?.Invoke(dt);
            if (horloge != null && horloge.panel != null) horloge.text = DateTime.Now.ToString("HH:mm");
        }

        void Dessiner()
        {
            dalle.Clear();
            dalle.style.backgroundImage = StyleKeyword.None;
            dalle.style.backgroundColor = Color.black;
            dalle.style.unityFontDefinition = StyleKeyword.Null;   // la police a chasse fixe ne sert qu'aux ecrans de la carte mere
            dalle.style.flexDirection = FlexDirection.Column;
            dalle.style.alignItems = Align.Stretch;
            dalle.style.justifyContent = Justify.FlexStart;
            Ui.Remplissage(dalle, 0, 0);
            animer = null;
            horloge = null;
            switch (phase)
            {
                case Phase.Demarrage: Demarrage(); break;
                case Phase.Amorce: Amorce(); break;
                case Phase.SansSysteme: SansSysteme(); break;
                case Phase.Installation: Installation(); break;
                case Phase.Chargement: Chargement(); break;
                case Phase.Bureau: Bureau(); break;
                case Phase.Bios: Bios(); break;
            }
        }

        static string Capacite(int go) => Tr.NomPiece(go >= 1000 ? (go / 1000f).ToString(go % 1000 == 0 ? "0" : "0.#") + " To" : go + " Go");

        // ------------------------------------------------------------ demarrage (ecran de la carte mere)

        void Demarrage()
        {
            var c = Config;
            var carte = c.Obtenir(Emplacement.CarteMere);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var ram = c.Obtenir(Emplacement.Memoire);
            var ssd = c.Obtenir(Emplacement.Stockage);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var disque = c.Obtenir(Emplacement.StockageSecondaire);
            var ecran = c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;

            dalle.style.backgroundColor = Nuit;
            Ui.Remplissage(dalle, 90, 70);
            VueBios.Police(dalle);

            var marque = Ui.Texte(carte != null && !string.IsNullOrEmpty(carte.fabricant) ? carte.fabricant.ToUpperInvariant() : "UEFI", 84, Color.white, true);
            dalle.Add(marque);
            dalle.Add(Ui.Texte(carte != null ? carte.nom : "", 20, TexteBios));
            var trait = Ui.Separateur(22);
            trait.style.backgroundColor = Palette.Alpha(TexteBios, 0.3f);
            dalle.Add(trait);

            var lignes = new List<Label>();
            void Ligne(string nom, string valeur, Color? couleur = null)
            {
                var l = Ui.Texte(nom.PadRight(18) + valeur, 19, couleur ?? TexteBios);
                l.style.marginBottom = 7;
                l.style.opacity = 0f;
                dalle.Add(l);
                lignes.Add(l);
            }
            if (cpu != null) Ligne(Tr.T("Processeur"), cpu.nom + "  ·  " + Tr.T("{0} cœurs", cpu.coeurs));
            if (ram != null)
            {
                int reelle = ReglagesBios.FrequenceReelle(ram, c.Bios);
                Ligne(Tr.T("Mémoire"), Tr.T("{0} Go {1} à {2} MHz", ram.capaciteGo, ram.typeMemoire, reelle) + (reelle < ram.frequence ? "  " + Tr.T("(profil mémoire désactivé dans le BIOS)") : ""),
                    reelle < ram.frequence ? Palette.Attention : (Color?)null);
            }
            if (ssd != null) Ligne(Tr.T("Stockage"), ssd.nom + "  ·  " + Capacite(ssd.capaciteGo));
            if (disque != null && c.Faite(Finition.CableDisque)) Ligne(Tr.T("Second disque"), disque.nom + "  ·  " + Capacite(disque.capaciteGo));
            if (gpu != null) Ligne(Tr.T("Carte graphique"), gpu.nom + "  ·  " + Tr.T("{0} Go", gpu.vramGo));
            if (gpu2 != null) Ligne(Tr.T("Seconde carte"), gpu2.nom + "  ·  " + Tr.T("{0} Go", gpu2.vramGo));
            Ligne(Tr.T("Écran"), ecran.definition + "  ·  " + ecran.hertz + " Hz");
            if (c.Bios.eco) Ligne(Tr.T("Mode économie"), Tr.T("processeur limité à {0} W", ReglagesBios.WattsProcesseur(cpu, c.Bios)), Palette.Attention);

            dalle.Add(Ui.Ressort());
            var bas = Ui.Ligne();
            var aide = Ui.Texte(Tr.T("Suppr : entrer dans le BIOS   ·   Clic ou Entrée : continuer"), 17, Palette.Alpha(TexteBios, 0.7f));
            aide.style.flexGrow = 1;
            bas.Add(aide);
            bas.Add(Ui.PetitBouton(Tr.T("BIOS"), () => Aller(Phase.Bios)));
            dalle.Add(bas);

            bool fini = false;
            dalle.RegisterCallback<PointerDownEvent>(evt => { if (phase == Phase.Demarrage && !(evt.target is Button)) chrono = 99f; });
            animer = dt =>
            {
                var clavier = Keyboard.current;
                if (clavier != null && clavier.deleteKey.wasPressedThisFrame) { Aller(Phase.Bios); return; }
                if (clavier != null && (clavier.enterKey.wasPressedThisFrame || clavier.spaceKey.wasPressedThisFrame)) chrono = 99f;
                // Les lignes s'allument l'une apres l'autre, comme un inventaire.
                for (int i = 0; i < lignes.Count; i++) lignes[i].style.opacity = chrono > 0.5f + i * 0.28f ? 1f : 0f;
                if (!fini && chrono > 1.6f + lignes.Count * 0.28f)
                {
                    fini = true;
                    ApresDemarrage();
                }
            };
        }

        void ApresDemarrage()
        {
            string s = Config.Systeme;
            if (s == "") Aller(Phase.SansSysteme);
            else if (s == "double") Aller(Phase.Amorce);
            else
            {
                systemeActif = s;
                Aller(Phase.Chargement);
            }
        }

        // Double demarrage : on choisit le systeme a chaque allumage.
        void Amorce()
        {
            dalle.style.backgroundColor = Nuit;
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;
            VueBios.Police(dalle);
            dalle.Add(Ui.Texte(Tr.T("Quel système démarrer ?"), 34, Color.white, true));
            var compte = Ui.Texte("", 17, Palette.Alpha(TexteBios, 0.7f));
            compte.style.marginTop = 6;
            compte.style.marginBottom = 22;
            dalle.Add(compte);
            foreach (var s in new[] { "windows", "linux" })
            {
                string systeme = s;
                var b = Ui.BoutonPicto(s == "windows" ? "systeme" : "bios", NomSysteme(s), () => { systemeActif = systeme; Aller(Phase.Chargement); }, s == "windows", 22);
                b.style.width = 420;
                b.style.justifyContent = Justify.FlexStart;
                b.style.marginBottom = 10;
                Ui.Remplissage(b, 20, 14);
                dalle.Add(b);
            }
            animer = dt =>
            {
                int reste = Mathf.CeilToInt(8f - chrono);
                compte.text = Tr.T("Windows 11 démarre dans {0} secondes si tu ne choisis pas.", Mathf.Max(0, reste));
                if (chrono >= 8f) { systemeActif = "windows"; Aller(Phase.Chargement); }
            };
        }

        void SansSysteme()
        {
            dalle.style.backgroundColor = Nuit;
            Ui.Remplissage(dalle, 90, 80);
            VueBios.Police(dalle);
            dalle.Add(Ui.Texte(Tr.T("Aucun système d'exploitation trouvé."), 40, Color.white, true));
            var ssd = Config.Obtenir(Emplacement.Stockage);
            var explication = Ui.Paragraphe(Tr.T("Le PC a démarré, mais son SSD ({0}) est vide. Un PC sans système est une machine en parfait état qui ne sait rien faire : c'est le système d'exploitation qui affiche le bureau, lance les programmes et parle à chaque pièce.", ssd != null ? ssd.nom : "?"), 20, TexteBios);
            explication.style.marginTop = 18;
            explication.style.maxWidth = 1200;
            dalle.Add(explication);
            var suite = Ui.Paragraphe(Tr.T("On l'installe depuis une clé USB préparée sur un autre ordinateur."), 20, TexteBios);
            suite.style.marginTop = 10;
            dalle.Add(suite);
            var boutons = Ui.Ligne();
            boutons.style.marginTop = 34;
            var installer = Ui.BoutonPicto("telecharger", Tr.T("Brancher la clé et installer un système"), () => { etape = 0; progression = 0f; Aller(Phase.Installation); }, true, 20);
            Ui.Remplissage(installer, 22, 14);
            installer.style.marginRight = 12;
            boutons.Add(installer);
            var bios = Ui.BoutonPicto("bios", Tr.T("Entrer dans le BIOS"), () => Aller(Phase.Bios), false, 20);
            Ui.Remplissage(bios, 22, 14);
            boutons.Add(bios);
            dalle.Add(boutons);
        }

        // ------------------------------------------------------------ installation du systeme

        void Installation()
        {
            var c = Config;
            var ssd = c.Obtenir(Emplacement.Stockage);
            Ui.FondDegrade(dalle, new Color(0.05f, 0.09f, 0.17f), new Color(0.03f, 0.05f, 0.09f), true);
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;

            var fenetre = Ui.Panneau();
            fenetre.style.width = 1120;
            Ui.Remplissage(fenetre, 34, 28);
            dalle.Add(fenetre);

            // Les trois temps de l'installation
            var temps = Ui.Ligne();
            temps.style.marginBottom = 18;
            string[] noms = { Tr.T("1. Le système"), Tr.T("2. Le disque"), Tr.T("3. L'installation") };
            for (int i = 0; i < noms.Length; i++)
            {
                var puce = Ui.Puce(noms[i], i == etape ? Palette.Accent : i < etape ? Palette.Valide : Palette.TexteDoux, i == etape);
                puce.style.fontSize = 14;
                Ui.Remplissage(puce, 12, 4);
                temps.Add(puce);
            }
            fenetre.Add(temps);

            if (etape == 0)
            {
                fenetre.Add(Ui.Texte(Tr.T("Quel système installer ?"), 32, Palette.Texte, true));
                var sous = Ui.Paragraphe(Tr.T("Le système d'exploitation fait le lien entre tes programmes et les pièces que tu as montées."), 16, Palette.TexteDoux);
                sous.style.marginTop = 4;
                sous.style.marginBottom = 18;
                fenetre.Add(sous);
                var cartes = new VisualElement();
                cartes.style.flexDirection = FlexDirection.Row;
                fenetre.Add(cartes);
                int prix = 0;
                foreach (var r in References.Setup) if (r.id == "systeme-windows-11") prix = Mathf.RoundToInt(r.prix);
                void Carte(string id, string picto, string titre, string texte, string note)
                {
                    bool choisi = choixSysteme == id;
                    var b = new Button(() => { choixSysteme = id; Dessiner(); });
                    Ui.Nettoyer(b);
                    b.style.flexGrow = 1;
                    b.style.flexBasis = 0;
                    b.style.alignItems = Align.FlexStart;
                    b.style.marginRight = id == "double" ? 0 : 14;
                    b.style.backgroundColor = choisi ? Palette.Alpha(Palette.Accent, 0.14f) : Ui.FondCarte;
                    Ui.Remplissage(b, 18, 16);
                    Ui.Arrondir(b, 16);
                    Ui.Border(b, 2, choisi ? Palette.Accent : Ui.Trait);
                    Ui.Douceur(b);
                    var pastille = Ui.Pastille(picto, 56, Palette.Alpha(Palette.Accent, 0.16f), Palette.Accent);
                    b.Add(pastille);
                    var t = Ui.Texte(titre, 24, Palette.Texte, true);
                    t.pickingMode = PickingMode.Ignore;
                    t.style.marginTop = 12;
                    b.Add(t);
                    var d = Ui.Paragraphe(texte, 14, Palette.Alpha(Palette.Texte, 0.8f));
                    d.pickingMode = PickingMode.Ignore;
                    d.style.marginTop = 6;
                    d.style.minHeight = 96;
                    b.Add(d);
                    var n = Ui.Puce(note, Palette.Or);
                    n.pickingMode = PickingMode.Ignore;
                    n.style.marginTop = 8;
                    b.Add(n);
                    cartes.Add(b);
                }
                Carte("windows", "systeme", "Windows 11", Tr.T("Le plus répandu : presque tous les jeux et les logiciels du commerce sont faits pour lui. Il demande une licence."),
                    prix > 0 ? Tr.T("Licence : {0}, ajoutée à ta liste", Tr.Prix(prix)) : Tr.T("Licence payante"));
                Carte("linux", "bios", "Linux", Tr.T("Libre et gratuit. C'est le système des serveurs et de la plupart des outils d'IA. Beaucoup de jeux y tournent, pas tous."),
                    Tr.T("Gratuit"));
                Carte("double", "copier", Tr.T("Les deux"), Tr.T("Double démarrage : chaque système a sa part du disque, et on choisit à l'allumage. Jouer sous Windows, calculer sous Linux."),
                    prix > 0 ? Tr.T("Licence Windows : {0}", Tr.Prix(prix)) : Tr.T("Une licence Windows"));
                Pied(fenetre, null, () => { etape = 1; Dessiner(); });
            }
            else if (etape == 1)
            {
                fenetre.Add(Ui.Texte(Tr.T("Où l'installer ?"), 32, Palette.Texte, true));
                var sous = Ui.Paragraphe(Tr.T("Le système va sur le SSD le plus rapide : c'est lui qui est lu à chaque démarrage et à chaque lancement de programme."), 16, Palette.TexteDoux);
                sous.style.marginTop = 4;
                sous.style.marginBottom = 16;
                fenetre.Add(sous);
                int go = ssd != null ? ssd.capaciteGo : 0;
                int gio = Mathf.RoundToInt(go * 0.9313f);
                fenetre.Add(Ui.Texte((ssd != null ? ssd.nom : "?") + "  ·  " + Capacite(go), 18, Palette.Texte, true));
                fenetre.Add(Partitions(go, choixSysteme, donneesSeparees));
                var options = Ui.Ligne();
                options.style.marginTop = 14;
                var entier = Ui.PetitBouton(Tr.T("Tout le disque pour le système"), () => { donneesSeparees = false; Dessiner(); }, !donneesSeparees);
                Ui.Remplissage(entier, 14, 8);
                entier.style.marginRight = 8;
                options.Add(entier);
                var separe = Ui.PetitBouton(Tr.T("Une partie à part pour mes fichiers"), () => { donneesSeparees = true; Dessiner(); }, donneesSeparees);
                Ui.Remplissage(separe, 14, 8);
                options.Add(separe);
                fenetre.Add(options);
                var note = Ui.Paragraphe(Tr.T("Ton disque de {0} s'affichera « {1} Go » dans le système : le fabricant compte en milliards d'octets, le système en puissances de deux. Rien n'a disparu.", Capacite(go), Tr.Nombre(gio))
                    + (donneesSeparees ? " " + Tr.T("Avec une partie à part, tes fichiers survivent à une réinstallation du système.") : ""), 14, Palette.TexteDoux);
                note.style.marginTop = 14;
                fenetre.Add(note);
                var second = c.Obtenir(Emplacement.StockageSecondaire);
                if (second != null)
                {
                    var entrepot = Ui.Paragraphe(Tr.T("Ton second disque ({0}) servira d'entrepôt : il n'est pas touché par l'installation.", second.nom), 14, Palette.TexteDoux);
                    entrepot.style.marginTop = 6;
                    fenetre.Add(entrepot);
                }
                Pied(fenetre, () => { etape = 0; Dessiner(); }, () => { etape = 2; progression = 0f; Dessiner(); }, Tr.T("Installer"));
            }
            else
            {
                float vitesse = Mathf.InverseLerp(500f, 14000f, ssd != null ? ssd.debitMo : 500);
                float duree = Mathf.Lerp(12f, 5.5f, vitesse) * (choixSysteme == "double" ? 1.4f : 1f);
                int minutes = Mathf.RoundToInt(Mathf.Lerp(22f, 8f, vitesse) * (choixSysteme == "double" ? 1.7f : 1f));
                fenetre.Add(Ui.Texte(Tr.T("Installation de {0}", NomSysteme(choixSysteme)), 32, Palette.Texte, true));
                var tache = Ui.Texte("", 18, Palette.Accent, true);
                tache.style.marginTop = 14;
                fenetre.Add(tache);
                var rail = Ui.Ligne();
                rail.style.marginTop = 10;
                var plein = Ui.Jauge(rail, 14);
                plein.style.backgroundColor = Palette.Accent;
                fenetre.Add(rail);
                var explication = Ui.Paragraphe("", 15, Palette.Alpha(Palette.Texte, 0.82f));
                explication.style.marginTop = 14;
                explication.style.minHeight = 70;
                fenetre.Add(explication);
                var reel = Ui.Paragraphe(Tr.T("Ici, quelques secondes. Sur un vrai PC avec ce SSD : environ {0} minutes.", minutes), 14, Palette.TexteDoux);
                reel.style.marginTop = 10;
                fenetre.Add(reel);
                string[] taches = { Tr.T("Préparation du disque"), Tr.T("Copie des fichiers du système"), Tr.T("Installation des fonctions"), Tr.T("Pilotes de base"), Tr.T("Derniers réglages") };
                string[] details =
                {
                    Tr.T("Le disque est découpé en parties (partitions) : une petite pour le démarrage, que la carte mère sait lire, et une grande pour le système."),
                    Tr.T("Les fichiers passent de la clé USB au SSD. C'est le débit de la clé, plus que celui du SSD, qui limite cette étape."),
                    Tr.T("Le système déballe ses fichiers et prépare ce dont il a besoin pour démarrer seul."),
                    Tr.T("Chaque pièce a besoin d'un pilote : le petit programme qui explique au système comment lui parler. L'installation n'en pose que des versions de base."),
                    Tr.T("Création du compte, réglage de l'heure et de la langue : le PC va redémarrer sur son propre disque."),
                };
                bool termine = false;
                animer = dt =>
                {
                    progression = Mathf.Clamp01(progression + dt / duree);
                    int i = Mathf.Min(taches.Length - 1, Mathf.FloorToInt(progression * taches.Length));
                    tache.text = taches[i] + "  ·  " + Mathf.RoundToInt(progression * 100f) + " %";
                    explication.text = details[i];
                    plein.style.width = Length.Percent(progression * 100f);
                    if (progression >= 1f && !termine)
                    {
                        termine = true;
                        Config.DefinirSysteme(choixSysteme, false);
                        Sauvegardes.Stats.systemesInstalles++;
                        Sauvegardes.EnregistrerStats();
                        Succes.Debloquer("systeme", atelier);
                        bienvenue = true;
                        Aller(Phase.Demarrage);
                    }
                };
            }
        }

        void Pied(VisualElement fenetre, Action retour, Action suivant, string libelle = null)
        {
            var pied = Ui.Ligne();
            pied.style.marginTop = 24;
            if (retour != null) pied.Add(Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), retour));
            pied.Add(Ui.Ressort());
            pied.Add(Ui.BoutonPicto("fleche-droite", libelle ?? Tr.T("Continuer"), suivant, true));
            fenetre.Add(pied);
        }

        // Le disque dessine en parties, a l'echelle.
        VisualElement Partitions(int go, string systeme, bool donnees)
        {
            var barre = new VisualElement();
            barre.style.flexDirection = FlexDirection.Row;
            barre.style.height = 54;
            barre.style.marginTop = 8;
            barre.style.overflow = Overflow.Hidden;
            Ui.Arrondir(barre, 10);
            void Part(string nom, float part, Color couleur)
            {
                var p = new VisualElement();
                p.style.flexGrow = part;
                p.style.flexBasis = 0;
                p.style.backgroundColor = couleur;
                p.style.justifyContent = Justify.Center;
                p.style.paddingLeft = 10;
                p.style.borderRightWidth = 2;
                p.style.borderRightColor = Ui.FondPlein;
                if (part < 0.06f) p.style.minWidth = 104;
                var t = Ui.Texte(nom, 13, Ui.Encre, true);
                t.style.whiteSpace = WhiteSpace.NoWrap;
                t.style.overflow = Overflow.Hidden;
                p.Add(t);
                barre.Add(p);
            }
            float reste = donnees ? 0.45f : 0f;
            float pourSysteme = 1f - 0.04f - reste;
            Part(Tr.T("Démarrage"), 0.04f, Palette.Or);
            if (systeme == "double")
            {
                Part("Windows 11  ·  " + Capacite(Mathf.RoundToInt(go * pourSysteme * 0.55f)), pourSysteme * 0.55f, Palette.Accent);
                Part("Linux  ·  " + Capacite(Mathf.RoundToInt(go * pourSysteme * 0.45f)), pourSysteme * 0.45f, new Color(0.65f, 0.52f, 1f));
            }
            else Part(NomSysteme(systeme) + "  ·  " + Capacite(Mathf.RoundToInt(go * pourSysteme)), pourSysteme, systeme == "linux" ? new Color(0.65f, 0.52f, 1f) : Palette.Accent);
            if (donnees) Part(Tr.T("Mes fichiers") + "  ·  " + Capacite(Mathf.RoundToInt(go * reste)), reste, Palette.Valide);
            return barre;
        }

        // ------------------------------------------------------------ chargement du systeme

        void Chargement()
        {
            var ssd = Config.Obtenir(Emplacement.Stockage);
            bool linux = systemeActif == "linux";
            dalle.style.backgroundColor = Nuit;
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;
            var logo = Ui.Pastille(linux ? "bios" : "systeme", 120, Color.clear, linux ? new Color(0.75f, 0.6f, 1f) : Palette.Accent);
            dalle.Add(logo);
            var nom = Ui.Texte(NomSysteme(systemeActif), 44, Color.white, true);
            nom.style.marginTop = 10;
            dalle.Add(nom);
            // Cercle d'attente : un arc qui tourne.
            var cercle = new VisualElement();
            cercle.style.width = cercle.style.height = 46;
            cercle.style.marginTop = 34;
            float angle = 0f;
            cercle.generateVisualContent += ctx =>
            {
                var trait = ctx.painter2D;
                trait.lineWidth = 4f;
                trait.lineCap = LineCap.Round;
                trait.strokeColor = Color.white;
                trait.BeginPath();
                trait.Arc(new Vector2(23, 23), 18f, angle, angle + 250f);
                trait.Stroke();
            };
            dalle.Add(cercle);
            float duree = Mathf.Lerp(4.2f, 1.6f, Mathf.InverseLerp(500f, 14000f, ssd != null ? ssd.debitMo : 500));
            int reelles = Mathf.RoundToInt(Mathf.Lerp(14f, 6f, Mathf.InverseLerp(500f, 14000f, ssd != null ? ssd.debitMo : 500)));
            var note = Ui.Texte(Tr.T("Environ {0} secondes sur un vrai PC avec ce SSD ({1} Mo/s).", reelles, Tr.Nombre(ssd != null ? ssd.debitMo : 0)), 15, Palette.Alpha(Color.white, 0.55f));
            note.style.marginTop = 26;
            dalle.Add(note);
            animer = dt =>
            {
                angle += dt * 320f;
                cercle.MarkDirtyRepaint();
                if (chrono >= duree) Aller(Phase.Bureau);
            };
        }

        // ------------------------------------------------------------ BIOS

        void Bios()
        {
            dalle.style.backgroundColor = Nuit;
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;
            var panneau = Ui.Panneau();
            panneau.style.width = 1240;
            Ui.Remplissage(panneau, 30, 24);
            dalle.Add(panneau);
            VueBios.Remplir(panneau, atelier, () => Aller(Phase.Demarrage), () => Aller(Phase.Demarrage));
        }

        // ------------------------------------------------------------ bureau

        static readonly string[] Applications = { "materiel", "moniteur", "jeux", "assistant", "affichage", "disques" };

        string NomApplication(string id)
        {
            switch (id)
            {
                case "materiel": return Tr.T("Matériel");
                case "moniteur": return Tr.T("Moniteur");
                case "jeux": return Tr.T("Jeux");
                case "assistant": return Tr.T("Assistant IA");
                case "affichage": return Tr.T("Affichage");
                case "disques": return Tr.T("Disques");
            }
            return id;
        }

        static string PictoApplication(string id)
        {
            switch (id)
            {
                case "materiel": return "processeur";
                case "moniteur": return "graphique";
                case "jeux": return "manette";
                case "assistant": return "ia";
                case "affichage": return "ecran";
                case "disques": return "stockage";
            }
            return "systeme";
        }

        void Ouvrir(string id)
        {
            application = id;
            questionChoisie = -1;
            installationPilotes = -1f;
            Dessiner();
        }

        void Bureau()
        {
            bool linux = systemeActif == "linux";
            Color haut = linux ? new Color(0.2f, 0.08f, 0.26f) : new Color(0.05f, 0.2f, 0.42f);
            Color bas = linux ? new Color(0.46f, 0.17f, 0.3f) : new Color(0.1f, 0.45f, 0.78f);
            Ui.FondDegrade(dalle, haut, bas, true);
            dalle.style.flexDirection = linux ? FlexDirection.ColumnReverse : FlexDirection.Column;

            // Fond d'ecran et icones
            var plan = new VisualElement();
            plan.style.flexGrow = 1;
            plan.style.flexDirection = FlexDirection.Row;
            Ui.Remplissage(plan, 26, 22);
            dalle.Add(plan);

            var icones = new VisualElement();
            icones.style.width = 130;
            icones.style.flexShrink = 0;
            foreach (var id in Applications)
            {
                string appli = id;
                var b = new Button(() => Ouvrir(appli));
                Ui.Nettoyer(b);
                b.style.alignItems = Align.Center;
                b.style.marginBottom = 14;
                Ui.Remplissage(b, 6, 8);
                Ui.Arrondir(b, 12);
                Ui.Douceur(b);
                b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = new Color(1f, 1f, 1f, 0.14f));
                b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = Color.clear);
                var pastille = Ui.Pastille(PictoApplication(id), 60, new Color(0f, 0f, 0f, 0.35f), Color.white);
                b.Add(pastille);
                var nom = Ui.Texte(NomApplication(id), 14, Color.white, true);
                nom.pickingMode = PickingMode.Ignore;
                nom.style.marginTop = 6;
                nom.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = Color.black };
                b.Add(nom);
                icones.Add(b);
            }
            plan.Add(icones);

            var zone = new VisualElement();
            zone.style.flexGrow = 1;
            zone.style.flexBasis = 0;
            zone.style.alignItems = Align.Center;
            zone.style.justifyContent = Justify.Center;
            plan.Add(zone);

            if (application != null) zone.Add(Fenetre());
            else
            {
                // Bureau vide : un mot d'accueil, et ce qu'il reste a faire.
                var accueil = new VisualElement();
                accueil.style.alignItems = Align.Center;
                accueil.Add(Ui.Pastille(linux ? "bios" : "systeme", 150, Color.clear, new Color(1f, 1f, 1f, 0.3f)));
                var titre = Ui.Texte(bienvenue ? Tr.T("Bienvenue sur ton PC !") : NomSysteme(systemeActif), 42, Color.white, true);
                titre.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 10, color = new Color(0, 0, 0, 0.6f) };
                accueil.Add(titre);
                var sous = Ui.Paragraphe(bienvenue ? Tr.T("Le système démarre maintenant sur ton propre SSD. Ouvre une application à gauche pour voir ce que ta machine a dans le ventre.")
                    : Tr.T("Ouvre une application à gauche : elles lisent toutes le PC que tu as monté."), 17, new Color(1f, 1f, 1f, 0.85f));
                sous.style.unityTextAlign = TextAnchor.MiddleCenter;
                sous.style.maxWidth = 700;
                sous.style.marginTop = 8;
                accueil.Add(sous);
                if (!Config.Pilotes)
                {
                    var alerte = Ui.BoutonPicto("attention", Tr.T("Pilotes manquants : ouvrir « Matériel »"), () => Ouvrir("materiel"), false, 18);
                    alerte.style.marginTop = 22;
                    alerte.style.backgroundColor = Palette.Alpha(Palette.Attention, 0.9f);
                    var texte = alerte.Q<Label>("libelle");
                    if (texte != null) texte.style.color = Ui.Encre;
                    accueil.Add(alerte);
                }
                zone.Add(accueil);
            }

            // Barre des taches : en bas sous Windows, en haut sous Linux
            var barre = Ui.Ligne();
            barre.style.backgroundColor = new Color(0.03f, 0.04f, 0.07f, 0.88f);
            barre.style.flexShrink = 0;
            Ui.Remplissage(barre, 14, 6);
            var depart = Pictos.Creer(linux ? "bios" : "systeme", 22, Color.white);
            depart.style.marginRight = 12;
            barre.Add(depart);
            var nomSysteme = Ui.Texte(NomSysteme(systemeActif), 14, Color.white, true);
            nomSysteme.style.width = 180;
            barre.Add(nomSysteme);
            barre.Add(Ui.Ressort());
            foreach (var id in Applications)
            {
                string appli = id;
                bool ouverte = application == id;
                var b = new Button(() => Ouvrir(appli));
                Ui.Nettoyer(b);
                Ui.Remplissage(b, 9, 6);
                Ui.Arrondir(b, 9);
                b.style.marginLeft = b.style.marginRight = 3;
                b.style.backgroundColor = ouverte ? new Color(1f, 1f, 1f, 0.18f) : Color.clear;
                b.tooltip = NomApplication(id);
                b.Add(Pictos.Creer(PictoApplication(id), 20, ouverte ? Palette.Accent : Color.white));
                barre.Add(b);
            }
            barre.Add(Ui.Ressort());
            horloge = Ui.Texte(DateTime.Now.ToString("HH:mm"), 14, Color.white, true);
            horloge.style.width = 180;
            horloge.style.unityTextAlign = TextAnchor.MiddleRight;
            barre.Add(horloge);
            dalle.Add(barre);
        }

        // Fenetre de l'application ouverte.
        VisualElement Fenetre()
        {
            var f = Ui.Panneau();
            f.style.width = 1180;
            f.style.maxWidth = Length.Percent(100);
            f.style.maxHeight = Length.Percent(100);
            Ui.Remplissage(f, 0, 0);
            f.style.overflow = Overflow.Hidden;
            var titre = Ui.Ligne();
            titre.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.6f);
            Ui.Remplissage(titre, 16, 9);
            var picto = Pictos.Creer(PictoApplication(application), 18, Palette.Accent);
            picto.style.marginRight = 10;
            titre.Add(picto);
            var nom = Ui.Texte(NomApplication(application), 16, Palette.Texte, true);
            nom.style.flexGrow = 1;
            titre.Add(nom);
            var fermer = Ui.BoutonPicto("fermer", null, () => { application = null; bienvenue = false; Dessiner(); }, false, 14);
            Ui.Remplissage(fermer, 7, 6);
            titre.Add(fermer);
            f.Add(titre);
            var defilement = Ui.Defilement();
            f.Add(defilement);
            var corps = defilement.contentContainer;
            Ui.Remplissage(corps, 24, 20);
            switch (application)
            {
                case "materiel": AppMateriel(corps); break;
                case "moniteur": AppMoniteur(corps); break;
                case "jeux": AppJeux(corps); break;
                case "assistant": AppAssistant(corps); break;
                case "affichage": AppAffichage(corps); break;
                case "disques": AppDisques(corps); break;
            }
            return f;
        }

        static Label Titre(VisualElement p, string texte, string sous = null)
        {
            var t = Ui.Texte(texte, 26, Palette.Texte, true);
            p.Add(t);
            if (sous != null)
            {
                var s = Ui.Paragraphe(sous, 14, Palette.TexteDoux);
                s.style.marginTop = 2;
                s.style.marginBottom = 14;
                p.Add(s);
            }
            return t;
        }

        // ---- Materiel : les pieces vues par le systeme, et leurs pilotes
        void AppMateriel(VisualElement p)
        {
            var c = Config;
            Titre(p, Tr.T("Gestionnaire de matériel"), Tr.T("Chaque pièce que tu as montée, telle que le système la voit."));
            bool pilotes = c.Pilotes;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var piece = c.Obtenir(e);
                if (piece == null || e == Emplacement.Boitier || e == Emplacement.Refroidissement || e == Emplacement.Alimentation || e == Emplacement.Ventilation) continue;
                // Sans pilote, ces pieces marchent au ralenti ou pas du tout.
                bool aBesoin = e == Emplacement.CarteGraphique || e == Emplacement.CarteGraphique2 || e == Emplacement.CarteMere || e == Emplacement.Reseau;
                var ligne = Ui.Ligne();
                ligne.style.backgroundColor = Ui.FondCarte;
                Ui.Remplissage(ligne, 12, 8);
                ligne.style.marginBottom = 6;
                Ui.Arrondir(ligne, 10);
                var picto = Pictos.Creer(Pictos.De(e), 20, Palette.Accent);
                picto.style.marginRight = 12;
                ligne.Add(picto);
                var textes = new VisualElement();
                textes.style.flexGrow = 1;
                textes.style.flexBasis = 0;
                string vu = !aBesoin || pilotes || e == Emplacement.CarteMere ? piece.nom
                    : e == Emplacement.Reseau ? Tr.T("Contrôleur réseau inconnu")
                    : systemeActif == "linux" ? Tr.T("Carte vidéo générique") : Tr.T("Carte vidéo de base Microsoft");
                textes.Add(Ui.Texte(vu, 15, Palette.Texte, true));
                textes.Add(Ui.Texte(Catalogue.Nom(e) + (aBesoin && !pilotes && e != Emplacement.CarteMere ? "  ·  " + Tr.T("en réalité : {0}", piece.nom) : ""), 12, Palette.TexteDoux));
                ligne.Add(textes);
                ligne.Add(Ui.Puce(!aBesoin ? Tr.T("pilote intégré au système") : pilotes ? Tr.T("pilote à jour") : Tr.T("pilote de base"), !aBesoin || pilotes ? Palette.Valide : Palette.Attention));
                p.Add(ligne);
            }
            var explication = Ui.Paragraphe(pilotes
                ? Tr.T("Tous les pilotes sont installés : la carte graphique travaille à pleine vitesse, le réseau et le son aussi.")
                : Tr.T("Un pilote est le petit programme qui explique au système comment parler à une pièce. Sans celui de la carte graphique, l'image s'affiche, mais la carte ne calcule presque rien : les jeux rament et l'IA ne l'utilise pas. Sur un vrai PC, on le télécharge sur le site du fabricant."), 14, Palette.Alpha(Palette.Texte, 0.85f));
            explication.style.marginTop = 10;
            p.Add(explication);
            if (pilotes) return;
            var ligneBouton = Ui.Ligne();
            ligneBouton.style.marginTop = 14;
            var installer = Ui.BoutonPicto("telecharger", Tr.T("Installer les pilotes"), () => { installationPilotes = 0f; Dessiner(); }, true);
            installer.SetEnabled(installationPilotes < 0f);
            ligneBouton.Add(installer);
            var rail = Ui.Ligne();
            rail.style.flexGrow = 1;
            rail.style.marginLeft = 16;
            var plein = Ui.Jauge(rail, 12);
            plein.style.backgroundColor = Palette.Accent;
            plein.style.width = Length.Percent(0);
            rail.style.display = installationPilotes >= 0f ? DisplayStyle.Flex : DisplayStyle.None;
            ligneBouton.Add(rail);
            p.Add(ligneBouton);
            if (installationPilotes >= 0f)
                animer = dt =>
                {
                    installationPilotes += dt / 3.2f;
                    plein.style.width = Length.Percent(Mathf.Clamp01(installationPilotes) * 100f);
                    if (installationPilotes >= 1f)
                    {
                        installationPilotes = -1f;
                        Config.DefinirSysteme(Config.Systeme, true);
                        Succes.Debloquer("pilotes", atelier);
                        Dessiner();
                    }
                };
        }

        // ---- Moniteur : temperatures, bruit, consommation, au repos ou en charge
        void AppMoniteur(VisualElement p)
        {
            var c = Config;
            var m = Mesures.Calculer(c);
            Titre(p, Tr.T("Moniteur de ressources"), Tr.T("Ce que mesurent les capteurs de la carte mère. Bascule entre le repos et la pleine charge."));
            var bascule = Ui.Onglets(new[] { Tr.T("Au repos (bureau)"), Tr.T("En charge (jeu ou calcul)") }, enCharge ? 1 : 0, i => { enCharge = i == 1; Dessiner(); });
            bascule.style.marginBottom = 14;
            p.Add(bascule);

            float cpuCharge = m.temperatureProcesseur, gpuCharge = m.temperatureCarteGraphique;
            float cpuVise = enCharge ? cpuCharge : 30f + (cpuCharge - 30f) * 0.22f;
            float gpuVise = enCharge ? gpuCharge : 32f + (gpuCharge - 32f) * 0.18f;
            float bruitVise = enCharge ? m.bruitDb : Mathf.Max(18f, m.bruitDb - 11f);
            float wattsVise = enCharge ? m.wattsPrise : 55f + m.wattsPrise * 0.07f;
            var gpu = c.Obtenir(Emplacement.CarteGraphique);

            var jauges = new List<(VisualElement plein, Label valeur, float vise, float max, string unite, float seuil)>();
            void Jauge(string picto, string nom, float vise, float max, string unite, float seuil)
            {
                var ligne = Ui.Ligne();
                ligne.style.marginBottom = 12;
                var dessin = Pictos.Creer(picto, 20, Palette.Accent);
                dessin.style.marginRight = 12;
                ligne.Add(dessin);
                var n = Ui.Texte(nom, 16, Palette.Texte, true);
                n.style.width = 260;
                ligne.Add(n);
                var plein = Ui.Jauge(ligne, 16);
                var v = Ui.Texte("", 20, Palette.Texte, true);
                v.style.width = 130;
                v.style.unityTextAlign = TextAnchor.MiddleRight;
                ligne.Add(v);
                p.Add(ligne);
                jauges.Add((plein, v, vise, max, unite, seuil));
            }
            if (c.Obtenir(Emplacement.Processeur) != null) Jauge("thermometre", Tr.T("Processeur"), cpuVise, 105f, " °C", 90f);
            if (gpu != null) Jauge("thermometre", Tr.T("Carte graphique"), gpuVise, 105f, " °C", 85f);
            Jauge("son", Tr.T("Bruit des ventilateurs"), bruitVise, 55f, " dB", 42f);
            Jauge("prise", Tr.T("Tiré à la prise"), wattsVise, Mathf.Max(400f, m.wattsPrise * 1.15f), " W", 99999f);

            var mot = Ui.Paragraphe(enCharge
                ? Tr.T("En charge, presque toute l'électricité consommée devient de la chaleur que les ventilateurs doivent évacuer : {0}. À {1} heures par jour, cela fait environ {2} d'électricité par an.", Mesures.MotBruit(m.bruitDb), Mathf.RoundToInt(Mesures.HeuresParJour), Tr.Prix(Mathf.RoundToInt(m.coutAnnuel)))
                : Tr.T("Au repos, le processeur et la carte graphique s'endorment presque : le PC consomme peu et les ventilateurs ralentissent."), 14, Palette.Alpha(Palette.Texte, 0.85f));
            mot.style.marginTop = 6;
            p.Add(mot);

            float part = 0f;
            animer = dt =>
            {
                // Les aiguilles montent en douceur vers leur valeur, avec un leger tremblement de capteur.
                part = Mathf.Lerp(part, 1f, 1f - Mathf.Exp(-2.2f * dt));
                for (int i = 0; i < jauges.Count; i++)
                {
                    var j = jauges[i];
                    float valeur = j.vise * (0.55f + 0.45f * part) + Mathf.Sin(Time.unscaledTime * (1.3f + i * 0.4f)) * j.vise * 0.012f;
                    j.plein.style.width = Length.Percent(Mathf.Clamp01(valeur / j.max) * 100f);
                    j.plein.style.backgroundColor = valeur >= j.seuil ? Palette.Erreur : valeur >= j.seuil * 0.86f ? Palette.Attention : Palette.Valide;
                    j.valeur.text = Mathf.RoundToInt(valeur) + j.unite;
                }
            };
        }

        // ---- Jeux : une scene qui defile au nombre d'images par seconde que ce PC produit
        void AppJeux(VisualElement p)
        {
            var c = Config;
            var m = Mesures.Calculer(c);
            Titre(p, Tr.T("Jeux"), Tr.T("Chaque jeu tourne au nombre d'images par seconde que ton montage sait produire. Regarde la différence."));
            if (m.jeux.Count == 0)
            {
                p.Add(Ui.Avertissement(Tr.T("Il faut un processeur et une carte graphique pour lancer un jeu."), Palette.Attention));
                return;
            }
            jeuChoisi = Mathf.Clamp(jeuChoisi, 0, m.jeux.Count - 1);
            var noms = new string[m.jeux.Count];
            for (int i = 0; i < noms.Length; i++) noms[i] = m.jeux[i].jeu;
            var choix = Ui.Onglets(noms, jeuChoisi, i => { jeuChoisi = i; Dessiner(); });
            choix.style.marginBottom = 12;
            p.Add(choix);

            var jeu = m.jeux[jeuChoisi];
            // Sans pilote graphique, la carte ne calcule presque rien.
            int images = c.Pilotes ? jeu.imagesAffichees : Mathf.Max(4, Mathf.RoundToInt(jeu.imagesAffichees * 0.12f));
            if (!c.Pilotes) p.Add(Ui.Avertissement(Tr.T("Pilote graphique de base : la carte graphique ne travaille presque pas. Installe les pilotes dans « Matériel »."), Palette.Attention));

            var scene = new VisualElement();
            scene.style.height = 330;
            scene.style.backgroundColor = new Color(0.04f, 0.05f, 0.1f);
            scene.style.overflow = Overflow.Hidden;
            Ui.Arrondir(scene, 12);
            float temps = 0f, attente = 0f;
            scene.generateVisualContent += ctx => DessinerScene(ctx.painter2D, scene.contentRect, temps, jeuChoisi);
            var compteur = Ui.Texte(images + " " + Tr.T("images/s"), 30, images >= 55 ? Palette.Valide : images >= 30 ? Palette.Attention : Palette.Erreur, true);
            compteur.style.position = Position.Absolute;
            compteur.style.left = 16;
            compteur.style.top = 10;
            compteur.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 6, color = Color.black };
            scene.Add(compteur);
            p.Add(scene);

            var ecran = m.ecran;
            string limite = !c.Pilotes ? Tr.T("le pilote graphique manquant") : jeu.limite;
            var detail = Ui.Paragraphe(Tr.T("Ton PC calcule {0} images par seconde ; l'écran en affiche {1} ({2}, {3} Hz). Ce qui retient le reste : {4}.", c.Pilotes ? jeu.imagesCalculees : images, images, ecran.definition, ecran.hertz, limite)
                + " " + (images >= 100 ? Tr.T("C'est très fluide.") : images >= 55 ? Tr.T("C'est fluide.") : images >= 30 ? Tr.T("C'est jouable, mais on sent les saccades.") : Tr.T("C'est saccadé : difficile d'y jouer.")), 15, Palette.Alpha(Palette.Texte, 0.88f));
            detail.style.marginTop = 12;
            p.Add(detail);

            animer = dt =>
            {
                // L'image n'avance qu'a chaque « image » produite : a 20 images par seconde, on voit les saccades.
                attente += dt;
                float pas = 1f / Mathf.Max(1, images);
                if (attente < pas) return;
                temps += attente;
                attente = 0f;
                scene.MarkDirtyRepaint();
            };
        }

        // Petite scene dessinee au trait : un sol qui defile vers l'horizon, des montagnes, un vaisseau.
        static void DessinerScene(Painter2D trait, Rect r, float t, int genre)
        {
            float l = r.width, h = r.height, horizon = h * 0.46f;
            Color principale = genre == 0 ? Palette.Valide : genre == 1 ? Palette.Accent : Palette.Or;
            trait.lineCap = LineCap.Round;
            trait.lineJoin = LineJoin.Round;
            // Soleil
            trait.BeginPath();
            trait.Arc(new Vector2(l * 0.72f, horizon - 30f), 46f, 0f, 360f);
            trait.fillColor = Palette.Alpha(principale, 0.35f);
            trait.Fill();
            // Montagnes
            trait.BeginPath();
            trait.MoveTo(new Vector2(0, horizon));
            for (int i = 0; i <= 12; i++)
            {
                float x = l * i / 12f;
                float y = horizon - (i % 2 == 0 ? 18f : 60f + 26f * Mathf.Sin(i * 1.7f));
                trait.LineTo(new Vector2(x, y));
            }
            trait.LineTo(new Vector2(l, horizon));
            trait.strokeColor = Palette.Alpha(principale, 0.8f);
            trait.lineWidth = 2f;
            trait.Stroke();
            // Sol : lignes de fuite et traverses qui avancent
            trait.strokeColor = Palette.Alpha(principale, 0.55f);
            trait.lineWidth = 1.5f;
            Vector2 fuite = new Vector2(l * 0.5f, horizon);
            for (int i = -10; i <= 10; i++)
            {
                trait.BeginPath();
                trait.MoveTo(fuite);
                trait.LineTo(new Vector2(l * 0.5f + i * l * 0.16f, h));
                trait.Stroke();
            }
            float avance = (t * 0.9f) % 1f;
            for (int i = 0; i < 10; i++)
            {
                float z = (i + avance) / 10f;
                float y = horizon + (h - horizon) * z * z;
                trait.BeginPath();
                trait.MoveTo(new Vector2(0, y));
                trait.LineTo(new Vector2(l, y));
                trait.Stroke();
            }
            // Vaisseau qui louvoie
            float x0 = l * 0.5f + Mathf.Sin(t * 1.6f) * l * 0.26f, y0 = h * 0.74f + Mathf.Sin(t * 2.3f) * 10f;
            float penche = Mathf.Cos(t * 1.6f) * 14f;
            trait.BeginPath();
            trait.MoveTo(new Vector2(x0, y0 - 34f));
            trait.LineTo(new Vector2(x0 + 44f, y0 + 16f - penche));
            trait.LineTo(new Vector2(x0, y0 + 4f));
            trait.LineTo(new Vector2(x0 - 44f, y0 + 16f + penche));
            trait.ClosePath();
            trait.fillColor = Palette.Texte;
            trait.Fill();
            trait.BeginPath();
            trait.Arc(new Vector2(x0, y0 + 14f), 7f + 3f * Mathf.Sin(t * 30f), 0f, 360f);
            trait.fillColor = Palette.Or;
            trait.Fill();
        }

        // ---- Assistant IA : un modele de langage qui tourne sur ce PC
        static readonly string[] Questions = { "C'est quoi, la mémoire vidéo ?", "Pourquoi mon PC chauffe ?", "À quoi sert le SSD ?", "Faut-il plus de mémoire vive ?" };
        static readonly string[] Reponses =
        {
            "La mémoire vidéo est la mémoire propre à la carte graphique. Elle est placée tout contre les cœurs de calcul, pour qu'ils y lisent très vite. En jeu, elle garde les images des décors. Pour moi, elle garde tous mes nombres : si j'y tiens en entier, je réponds vite ; si je déborde dans la mémoire vive, je ralentis beaucoup.",
            "Presque toute l'électricité qu'une puce consomme ressort en chaleur. Plus ton processeur et ta carte graphique travaillent, plus ils en dégagent. Le refroidisseur la conduit vers l'air, et les ventilateurs du boîtier l'emportent dehors. Si l'air circule mal, la puce ralentit d'elle-même pour ne pas s'abîmer.",
            "Le SSD est la mémoire qui ne s'efface pas quand on éteint. Il garde le système, tes jeux et tes fichiers. Rien ne s'y exécute : tout est d'abord copié dans la mémoire vive. Un SSD rapide raccourcit donc les démarrages et les chargements, pas le nombre d'images par seconde.",
            "La mémoire vive est l'établi du PC : tout ce qui est ouvert y est posé. Tant qu'il reste de la place, en ajouter ne change rien. Quand elle est pleine, le système range des choses sur le SSD, bien plus lent, et tout se met à ramer. Pour jouer, 32 Go suffisent ; pour l'IA, cela dépend de la taille du modèle.",
        };

        void AppAssistant(VisualElement p)
        {
            var c = Config;
            var m = Mesures.Calculer(c);
            Titre(p, Tr.T("Assistant IA local"), Tr.T("Un modèle de langage qui tourne sur ta machine, sans Internet. Il écrit à la vitesse que ton montage permet."));
            if (m.ia.Count == 0)
            {
                p.Add(Ui.Avertissement(Tr.T("Il faut une carte graphique pour faire tourner un modèle."), Palette.Attention));
                return;
            }
            modeleChoisi = Mathf.Clamp(modeleChoisi, 0, m.ia.Count - 1);
            var noms = new string[m.ia.Count];
            for (int i = 0; i < noms.Length; i++) noms[i] = Tr.T("{0} ({1} Go)", m.ia[i].modele, Mathf.RoundToInt(m.ia[i].tailleGo));
            var choix = Ui.Onglets(noms, modeleChoisi, i => { modeleChoisi = i; questionChoisie = -1; Dessiner(); });
            choix.style.marginBottom = 10;
            p.Add(choix);
            var modele = m.ia[modeleChoisi];
            // Sans pilote, la carte graphique n'est pas utilisable : tout retombe sur le processeur.
            float vitesse = modele.jetonsParSeconde * (c.Pilotes ? 1f : 0.06f);
            var etat = Ui.Ligne();
            etat.style.flexWrap = Wrap.Wrap;
            etat.style.marginBottom = 10;
            if (!modele.seCharge) etat.Add(Ui.Puce(Tr.T("ce modèle ne tient pas dans ta mémoire"), Palette.Erreur));
            else
            {
                etat.Add(Ui.Puce(Tr.T("{0} jetons par seconde", IA.Vitesse(vitesse)), vitesse >= 20 ? Palette.Valide : vitesse >= 5 ? Palette.Accent : Palette.Attention));
                etat.Add(Ui.Puce(modele.toutEnMemoireVideo ? Tr.T("tient en entier dans la mémoire vidéo") : Tr.T("déborde dans la mémoire vive"), modele.toutEnMemoireVideo ? Palette.Valide : Palette.Attention));
                if (!c.Pilotes) etat.Add(Ui.Puce(Tr.T("sans pilote : calculé par le processeur"), Palette.Attention));
            }
            p.Add(etat);

            var fil = new VisualElement();
            fil.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.6f);
            fil.style.minHeight = 250;
            Ui.Remplissage(fil, 18, 14);
            Ui.Arrondir(fil, 12);
            p.Add(fil);
            Label reponse = null;
            if (questionChoisie >= 0 && modele.seCharge)
            {
                var question = Ui.Paragraphe(Tr.T(Questions[questionChoisie]), 15, Ui.Encre, true);
                question.style.alignSelf = Align.FlexEnd;
                question.style.backgroundColor = Palette.Accent;
                Ui.Remplissage(question, 14, 8);
                Ui.Arrondir(question, 14);
                question.style.marginBottom = 10;
                fil.Add(question);
                reponse = Ui.Paragraphe("", 15, Palette.Texte);
                reponse.style.backgroundColor = Ui.FondCarte;
                reponse.style.alignSelf = Align.FlexStart;
                reponse.style.maxWidth = 900;
                Ui.Remplissage(reponse, 14, 10);
                Ui.Arrondir(reponse, 14);
                fil.Add(reponse);
            }
            else fil.Add(Ui.Paragraphe(modele.seCharge ? Tr.T("Choisis une question ci-dessous.") : Tr.T("Ce modèle est trop gros pour ce PC : choisis-en un plus petit, ou ajoute de la mémoire."), 15, Palette.TexteDoux));

            var questions = Ui.Ligne();
            questions.style.flexWrap = Wrap.Wrap;
            questions.style.marginTop = 12;
            for (int i = 0; i < Questions.Length; i++)
            {
                int index = i;
                var b = Ui.PetitBouton(Tr.T(Questions[i]), () => { questionChoisie = index; Dessiner(); }, questionChoisie == i);
                Ui.Remplissage(b, 13, 7);
                Ui.Marges(b, 0, 8, 6, 0);
                Ui.Arrondir(b, 20);
                b.SetEnabled(modele.seCharge);
                questions.Add(b);
            }
            p.Add(questions);

            if (reponse == null) return;
            string texte = Tr.T(Reponses[questionChoisie]);
            float ecrit = 0f;
            bool salue = false;
            var cible = reponse;
            animer = dt =>
            {
                // Un jeton vaut environ quatre caracteres.
                ecrit = Mathf.Min(texte.Length, ecrit + dt * vitesse * 4f);
                int n = Mathf.FloorToInt(ecrit);
                cible.text = texte.Substring(0, n) + (n < texte.Length ? " |" : "");
                if (n >= texte.Length && !salue)
                {
                    salue = true;
                    Succes.Debloquer("assistant", atelier);
                }
            };
        }

        // ---- Affichage : ce que change la frequence de l'ecran
        void AppAffichage(VisualElement p)
        {
            var c = Config;
            var ecran = c.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            Titre(p, Tr.T("Affichage"), Tr.T("{0}  ·  {1}  ·  jusqu'à {2} Hz", ecran.nom, ecran.definition, ecran.hertz) + (string.IsNullOrEmpty(ecran.dalle) ? "" : "  ·  " + Tr.T("dalle {0}", ecran.dalle)));
            bool rapide = ecran.hertz > 60;
            if (rapide)
            {
                var choix = Ui.Onglets(new[] { "60 Hz", ecran.hertz + " Hz" }, Mathf.Clamp(hertzChoisis, 0, 1), i => { hertzChoisis = i; Dessiner(); });
                choix.style.marginBottom = 10;
                p.Add(choix);
            }
            int hertz = rapide && hertzChoisis == 1 ? ecran.hertz : 60;
            var note = Ui.Paragraphe(rapide && hertzChoisis == 0
                ? Tr.T("Ton écran sait afficher {0} images par seconde, mais il est réglé sur 60 : c'est le réglage par défaut après une installation, et beaucoup de joueurs l'oublient.", ecran.hertz)
                : Tr.T("L'écran se redessine {0} fois par seconde. Au-delà, les images en plus que calcule la carte graphique ne se voient pas.", hertz), 14, Palette.Alpha(Palette.Texte, 0.85f));
            note.style.marginBottom = 12;
            p.Add(note);

            p.Add(Ui.TitreSection(Tr.T("Démonstration au ralenti (quatre fois plus lent)")));
            var pistes = new List<(VisualElement bille, float hz, float attente, float position)>();
            void Piste(string nom, float hz, Color couleur)
            {
                var ligne = Ui.Ligne();
                ligne.style.marginTop = 10;
                var n = Ui.Texte(nom, 15, Palette.Texte, true);
                n.style.width = 110;
                ligne.Add(n);
                var rail = new VisualElement();
                rail.style.flexGrow = 1;
                rail.style.height = 44;
                rail.style.backgroundColor = Palette.Alpha(Ui.Encre, 0.6f);
                Ui.Arrondir(rail, 22);
                var bille = new VisualElement();
                bille.style.position = Position.Absolute;
                bille.style.width = bille.style.height = 36;
                bille.style.top = 4;
                bille.style.backgroundColor = couleur;
                Ui.Arrondir(bille, 18);
                rail.Add(bille);
                ligne.Add(rail);
                p.Add(ligne);
                pistes.Add((bille, hz, 0f, 0f));
            }
            Piste("30 Hz", 30f, Palette.Attention);
            Piste("60 Hz", 60f, Palette.Accent);
            if (ecran.hertz > 60) Piste(ecran.hertz + " Hz", ecran.hertz, Palette.Valide);
            var legende = Ui.Paragraphe(Tr.T("Les trois billes vont à la même vitesse ; seule change la fréquence à laquelle leur position est redessinée. Plus la fréquence est haute, plus le mouvement est continu : c'est ce qu'on ressent en déplaçant la souris ou en tournant la caméra d'un jeu."), 14, Palette.TexteDoux);
            legende.style.marginTop = 14;
            p.Add(legende);

            float temps = 0f;
            animer = dt =>
            {
                temps += dt;
                for (int i = 0; i < pistes.Count; i++)
                {
                    var piste = pistes[i];
                    float attente = piste.attente + dt;
                    // Ralenti quatre fois : une piste a 60 Hz se redessine 15 fois par seconde.
                    float pas = 4f / piste.hz;
                    if (attente >= pas)
                    {
                        attente = 0f;
                        float largeur = piste.bille.parent.contentRect.width - 44f;
                        piste.bille.style.left = 4f + Mathf.PingPong(temps * 190f, Mathf.Max(1f, largeur));
                    }
                    pistes[i] = (piste.bille, piste.hz, attente, 0f);
                }
            };
        }

        // ---- Disques : les partitions, et la place qu'il reste
        void AppDisques(VisualElement p)
        {
            var c = Config;
            var ssd = c.Obtenir(Emplacement.Stockage);
            var second = c.Obtenir(Emplacement.StockageSecondaire);
            Titre(p, Tr.T("Disques"), Tr.T("Comment ton stockage est découpé, et ce qu'on peut y ranger."));
            if (ssd == null) return;
            int gio = Mathf.RoundToInt(ssd.capaciteGo * 0.9313f);
            p.Add(Ui.Texte(ssd.nom, 16, Palette.Texte, true));
            p.Add(Ui.Texte(Tr.T("{0} vendus  ·  {1} Go affichés par le système  ·  lecture {2} Mo/s", Capacite(ssd.capaciteGo), Tr.Nombre(gio), Tr.Nombre(ssd.debitMo)), 13, Palette.TexteDoux));
            p.Add(Partitions(ssd.capaciteGo, c.Systeme == "" ? systemeActif : c.Systeme, donneesSeparees));
            // Place prise par le systeme : une soixantaine de Go pour Windows, une vingtaine pour Linux.
            int pris = c.Systeme == "double" ? 85 : c.Systeme == "linux" ? 25 : 60;
            int libre = Mathf.Max(0, gio - pris);
            var place = Ui.Paragraphe(Tr.T("Le système occupe environ {0} Go. Il reste {1} Go : de quoi installer {2} gros jeux de 100 Go, ou {3} modèles d'IA de 20 Go.", pris, Tr.Nombre(libre), libre / 100, libre / 20), 15, Palette.Alpha(Palette.Texte, 0.88f));
            place.style.marginTop = 12;
            p.Add(place);
            if (second != null)
            {
                var titre = Ui.Texte(second.nom, 16, Palette.Texte, true);
                titre.style.marginTop = 18;
                p.Add(titre);
                bool branche = c.Faite(Finition.CableDisque);
                p.Add(Ui.Texte(branche ? Tr.T("{0}  ·  lecture {1} Mo/s  ·  entrepôt pour ce qui n'a pas besoin de vitesse", Capacite(second.capaciteGo), Tr.Nombre(second.debitMo)) : Tr.T("Non détecté : ses câbles ne sont pas branchés."), 13, branche ? Palette.TexteDoux : Palette.Attention));
                if (branche)
                {
                    var barre = new VisualElement();
                    barre.style.height = 40;
                    barre.style.marginTop = 8;
                    barre.style.backgroundColor = Palette.Valide;
                    barre.style.justifyContent = Justify.Center;
                    barre.style.paddingLeft = 10;
                    Ui.Arrondir(barre, 10);
                    barre.Add(Ui.Texte(Tr.T("Mes archives") + "  ·  " + Capacite(second.capaciteGo), 13, Ui.Encre, true));
                    p.Add(barre);
                    float rapport = ssd.debitMo / (float)Mathf.Max(1, second.debitMo);
                    var note = Ui.Paragraphe(Tr.T("Copier 100 Go prend environ {0} depuis le SSD et {1} depuis ce disque : il est {2} fois plus lent, mais bien moins cher au gigaoctet.",
                        Duree(100000f / ssd.debitMo), Duree(100000f / second.debitMo), rapport.ToString("0")), 14, Palette.TexteDoux);
                    note.style.marginTop = 8;
                    p.Add(note);
                }
            }
        }

        static string Duree(float secondes) =>
            secondes < 90f ? Tr.T("{0} secondes", Mathf.RoundToInt(secondes)) : Tr.T("{0} minutes", Mathf.RoundToInt(secondes / 60f));
    }
}
