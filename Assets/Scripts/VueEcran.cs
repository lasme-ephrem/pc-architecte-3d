using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Virtual PC OS 2.0 (VueEcran V5) :
    // - Demarrage POST UEFI, double amorcage, installateur OS (Windows 11 / Linux / Dual Boot) et BIOS
    // - Bureau interactif moderne avec fonds d'ecran Nano Banana (Obsidian, Neural, Blueprint, Zen),
    //   menu Demarrer, dock de barre des taches, horloge temps reel et 10 applications completes :
    //   1. Materiel & Pilotes  2. Moniteur Systeme (courbes live)  3. Jeux & Benchmarks (12 jeux)
    //   4. Assistant IA Local (LLM + prompt libre)  5. Test d'Affichage (Hz + HDR/Couleurs)
    //   6. Disques & SpeedTest  7. Reseau & Latence  8. Studio Creatif  9. Energie & Carbone  10. Personnalisation Bureau.
    public class VueEcran : MonoBehaviour
    {
        enum Phase { Eteint, Demarrage, Amorce, SansSysteme, Installation, Chargement, Bureau, Bios }

        public static string NomSysteme(string s) =>
            s == "windows" ? "Windows 11" : s == "linux" ? "Linux" : s == "double" ? Tr.T("Windows 11 et Linux") : Tr.T("aucun système");

        static readonly (string id, string res, string nom, string desc, Color c1, Color c2)[] FondsEcran =
        {
            ("obsidian", "wallpaper_obsidian", "Obsidian Studio", "Titane anodisé et lueur menthe", new Color(0.04f, 0.08f, 0.13f), new Color(0.08f, 0.18f, 0.24f)),
            ("neural", "wallpaper_neural", "Neural Wave", "Ondes lumineuses IA turquoise & violet", new Color(0.06f, 0.06f, 0.16f), new Color(0.18f, 0.10f, 0.30f)),
            ("blueprint", "wallpaper_blueprint", "Blueprint Ingénieur", "Schémas techniques cyan sur bleu nuit", new Color(0.03f, 0.09f, 0.19f), new Color(0.06f, 0.20f, 0.36f)),
            ("zen", "wallpaper_zen", "Studio Zen", "Noyer, ardoise et lumière dorée", new Color(0.14f, 0.10f, 0.07f), new Color(0.26f, 0.19f, 0.12f)),
        };

        static readonly (string id, string nom, Color couleur)[] AccentsOs =
        {
            ("accent", "Menthe", Palette.Hex("#63F5D0")),
            ("ia", "Violet IA", Palette.Hex("#9E7BFF")),
            ("or", "Or Studio", Palette.Hex("#F2BE54")),
            ("cyan", "Cyan Pro", Palette.Hex("#38BDF8")),
            ("corail", "Corail", Palette.Hex("#FF786E")),
        };

        Atelier atelier;
        VisualElement racine, dalle;
        Label horloge;
        bool lie, actif;
        Phase phase = Phase.Eteint;
        float chrono;
        Action<float> animer;
        string systemeActif = "windows";
        string application;
        bool menuDemarrerOuvert;
        bool bienvenue;

        // Installation
        int etape;
        string choixSysteme = "windows";
        bool donneesSeparees;
        float progression;

        // Etat des 10 applications
        bool enCharge = true;
        int jeuChoisi = 2, modeleIaIndex = 1, questionChoisie = -1, hertzChoisis = 1;
        string promptLibre = "";
        string derniereQuestionLibre = "";
        ModeUpscaling upscalingJeu = ModeUpscaling.Natif;
        float installationPilotes = -1f;
        float testDisqueProg = -1f;
        float testReseauProg = -1f;
        float testCreatifProg = -1f;

        static readonly Color Nuit = new Color(0.02f, 0.03f, 0.05f);
        static readonly Color TexteBios = new Color(0.78f, 0.86f, 0.96f);

        Configuration Config => atelier.Config;

        Color AccentActif()
        {
            string id = Sauvegardes.Reglages.accentOs;
            foreach (var a in AccentsOs) if (a.id == id) return a.couleur;
            return Palette.Accent;
        }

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
                menuDemarrerOuvert = false;
                racine?.Clear();
                return;
            }
            Construire();
            Aller(Phase.Demarrage);
        }

        // Utilise par ControleVisuel pour capturer directement le bureau OS 2.0 (avec une app optionnelle).
        public void OuvrirBureauDirect(string appId = null)
        {
            if (!actif) Activer(true);
            if (string.IsNullOrEmpty(Config.Systeme)) Config.DefinirSysteme("windows", true);
            systemeActif = Config.Systeme == "linux" ? "linux" : "windows";
            application = appId;
            menuDemarrerOuvert = false;
            Aller(Phase.Bureau);
        }

        void Construire()
        {
            racine.Clear();
            racine.style.flexDirection = FlexDirection.Column;
            racine.style.backgroundColor = Color.black;

            var bandeau = Ui.Ligne();
            bandeau.style.backgroundColor = Ui.FondPlein;
            bandeau.style.flexShrink = 0;
            bandeau.style.borderBottomWidth = 1;
            bandeau.style.borderBottomColor = Ui.Trait;
            Ui.Remplissage(bandeau, 16, 6);
            var ecran = Config.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            var picto = Pictos.Creer("ecran", 17, Palette.Accent);
            picto.style.marginRight = 9;
            bandeau.Add(picto);
            var nom = Ui.EllipsisPropre(Ui.Texte(ecran.nom + "  ·  " + ecran.definition + "  ·  " + ecran.hertz + " Hz  ·  OS 2.0", 13, Palette.TexteDoux, true));
            nom.style.flexGrow = 1;
            nom.style.flexBasis = 0;
            bandeau.Add(nom);
            var redemarrer = Ui.BoutonPicto("retablir", Tr.T("Redémarrer"), () => Aller(Phase.Demarrage), false, 14);
            Ui.Remplissage(redemarrer, 10, 5);
            redemarrer.style.marginRight = 8;
            bandeau.Add(redemarrer);
            var retour = Ui.BoutonPicto("fleche-gauche", Tr.T("Retour à l'atelier"), () => atelier.AllerA(EtatJeu.Atelier), true, 14);
            Ui.Remplissage(retour, 10, 5);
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
            if (p != Phase.Bureau) { application = null; menuDemarrerOuvert = false; }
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
            dalle.style.unityFontDefinition = StyleKeyword.Null;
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

        // ------------------------------------------------------------ POST UEFI / Amorce / Sans Systeme / Installation / Chargement / BIOS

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
            Ui.Remplissage(dalle, 80, 60);
            VueBios.Police(dalle);

            var marque = Ui.Texte(carte != null && !string.IsNullOrEmpty(carte.fabricant) ? carte.fabricant.ToUpperInvariant() : "UEFI", 76, Color.white, true);
            dalle.Add(marque);
            dalle.Add(Ui.Texte(carte != null ? carte.nom : "", 19, TexteBios));
            var trait = Ui.Separateur(18);
            trait.style.backgroundColor = Palette.Alpha(TexteBios, 0.3f);
            dalle.Add(trait);

            var lignes = new List<Label>();
            void Ligne(string nom, string valeur, Color? couleur = null)
            {
                var l = Ui.Texte(nom.PadRight(18) + valeur, 18, couleur ?? TexteBios);
                l.style.marginBottom = 6;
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
            if (c.Bios.EstOverclocke) Ligne(Tr.T("Overclocking"), Tr.T("CPU {0:+#;-#;0} MHz / {1:+#;-#;0} mV · GPU {2} %", c.Bios.cpuOffsetMhz, c.Bios.cpuUndervoltMv, c.Bios.gpuPowerLimitPct), Palette.OrAccent);

            dalle.Add(Ui.Ressort());
            var bas = Ui.Ligne();
            var aide = Ui.Texte(Tr.T("Suppr : entrer dans le BIOS   ·   Clic ou Entrée : continuer"), 16, Palette.Alpha(TexteBios, 0.7f));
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
                for (int i = 0; i < lignes.Count; i++) lignes[i].style.opacity = chrono > 0.45f + i * 0.24f ? 1f : 0f;
                if (!fini && chrono > 1.4f + lignes.Count * 0.24f) { fini = true; ApresDemarrage(); }
            };
        }

        void ApresDemarrage()
        {
            string s = Config.Systeme;
            if (s == "") Aller(Phase.SansSysteme);
            else if (s == "double") Aller(Phase.Amorce);
            else { systemeActif = s; Aller(Phase.Chargement); }
        }

        void Amorce()
        {
            dalle.style.backgroundColor = Nuit;
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;
            VueBios.Police(dalle);
            dalle.Add(Ui.Texte(Tr.T("Quel système démarrer ?"), 32, Color.white, true));
            var compte = Ui.Texte("", 16, Palette.Alpha(TexteBios, 0.7f));
            compte.style.marginTop = 6;
            compte.style.marginBottom = 20;
            dalle.Add(compte);
            foreach (var s in new[] { "windows", "linux" })
            {
                string systeme = s;
                var b = Ui.BoutonPicto(s == "windows" ? "systeme" : "bios", NomSysteme(s), () => { systemeActif = systeme; Aller(Phase.Chargement); }, s == "windows", 20);
                b.style.width = 400;
                b.style.justifyContent = Justify.FlexStart;
                b.style.marginBottom = 10;
                Ui.Remplissage(b, 18, 12);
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
            Ui.Remplissage(dalle, 80, 70);
            VueBios.Police(dalle);
            dalle.Add(Ui.Texte(Tr.T("Aucun système d'exploitation trouvé."), 36, Color.white, true));
            var ssd = Config.Obtenir(Emplacement.Stockage);
            var explication = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Le PC a démarré, mais son SSD ({0}) est vide. Installe Windows 11 ou Linux pour ouvrir le bureau virtuel OS 2.0 et ses 10 applications.", ssd != null ? ssd.nom : "?"), 19, TexteBios));
            explication.style.marginTop = 16;
            explication.style.maxWidth = 1100;
            dalle.Add(explication);
            var boutons = Ui.Ligne();
            boutons.style.marginTop = 28;
            var installer = Ui.BoutonPicto("telecharger", Tr.T("Brancher la clé et installer un système"), () => { etape = 0; progression = 0f; Aller(Phase.Installation); }, true, 18);
            Ui.Remplissage(installer, 20, 13);
            installer.style.marginRight = 12;
            boutons.Add(installer);
            var bios = Ui.BoutonPicto("bios", Tr.T("Entrer dans le BIOS"), () => Aller(Phase.Bios), false, 18);
            Ui.Remplissage(bios, 20, 13);
            boutons.Add(bios);
            dalle.Add(boutons);
        }

        void Installation()
        {
            var c = Config;
            var ssd = c.Obtenir(Emplacement.Stockage);
            Ui.FondDegrade(dalle, new Color(0.05f, 0.09f, 0.17f), new Color(0.03f, 0.05f, 0.09f), true);
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;

            var fenetre = Ui.Panneau();
            fenetre.style.width = 1080;
            fenetre.style.maxWidth = Length.Percent(92);
            Ui.Remplissage(fenetre, 30, 24);
            dalle.Add(fenetre);

            var temps = Ui.Ligne();
            temps.style.marginBottom = 16;
            string[] noms = { Tr.T("1. Le système"), Tr.T("2. Le disque"), Tr.T("3. L'installation") };
            for (int i = 0; i < noms.Length; i++)
            {
                var puce = Ui.Puce(noms[i], i == etape ? Palette.Accent : i < etape ? Palette.Valide : Palette.TexteDoux, i == etape);
                puce.style.fontSize = 13;
                Ui.Remplissage(puce, 11, 4);
                temps.Add(puce);
            }
            fenetre.Add(temps);

            if (etape == 0)
            {
                fenetre.Add(Ui.Texte(Tr.T("Quel système installer ?"), 30, Palette.Texte, true));
                var sous = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Le système d'exploitation fait le lien entre tes programmes et les pièces que tu as montées."), 15, Palette.TexteDoux));
                sous.style.marginTop = 4;
                sous.style.marginBottom = 16;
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
                    b.style.marginRight = id == "double" ? 0 : 12;
                    b.style.backgroundColor = choisi ? Palette.Alpha(Palette.Accent, 0.14f) : Ui.FondCarte;
                    Ui.Remplissage(b, 16, 14);
                    Ui.Arrondir(b, 14);
                    Ui.Border(b, 2, choisi ? Palette.Accent : Ui.Trait);
                    b.Add(Ui.Pastille(picto, 50, Palette.Alpha(Palette.Accent, 0.16f), Palette.Accent));
                    var t = Ui.Texte(titre, 22, Palette.Texte, true);
                    t.pickingMode = PickingMode.Ignore;
                    t.style.marginTop = 10;
                    b.Add(t);
                    var d = Ui.SansTroncature(Ui.Paragraphe(texte, 13, Palette.Alpha(Palette.Texte, 0.82f)));
                    d.pickingMode = PickingMode.Ignore;
                    d.style.marginTop = 5;
                    d.style.minHeight = 84;
                    b.Add(d);
                    var n = Ui.Puce(note, Palette.OrAccent);
                    n.pickingMode = PickingMode.Ignore;
                    n.style.marginTop = 6;
                    b.Add(n);
                    cartes.Add(b);
                }
                Carte("windows", "systeme", "Windows 11", Tr.T("Le plus répandu : presque tous les jeux et logiciels du commerce sont faits pour lui."),
                    prix > 0 ? Tr.T("Licence : {0}", Tr.Prix(prix)) : Tr.T("Licence payante"));
                Carte("linux", "bios", "Linux", Tr.T("Libre et gratuit. Idéal pour les serveurs, le code et l'IA locale."), Tr.T("Gratuit"));
                Carte("double", "copier", Tr.T("Les deux"), Tr.T("Double démarrage : jouer sous Windows, développer et calculer sous Linux."),
                    prix > 0 ? Tr.T("Licence Windows : {0}", Tr.Prix(prix)) : Tr.T("Une licence Windows"));
                Pied(fenetre, null, () => { etape = 1; Dessiner(); });
            }
            else if (etape == 1)
            {
                fenetre.Add(Ui.Texte(Tr.T("Où l'installer ?"), 30, Palette.Texte, true));
                int go = ssd != null ? ssd.capaciteGo : 0;
                int gio = Mathf.RoundToInt(go * 0.9313f);
                fenetre.Add(Ui.Texte((ssd != null ? ssd.nom : "?") + "  ·  " + Capacite(go), 17, Palette.Texte, true));
                fenetre.Add(Partitions(go, choixSysteme, donneesSeparees));
                var options = Ui.Ligne();
                options.style.marginTop = 12;
                var entier = Ui.PetitBouton(Tr.T("Tout le disque pour le système"), () => { donneesSeparees = false; Dessiner(); }, !donneesSeparees);
                Ui.Remplissage(entier, 12, 7);
                entier.style.marginRight = 8;
                options.Add(entier);
                var separe = Ui.PetitBouton(Tr.T("Une partie à part pour mes fichiers"), () => { donneesSeparees = true; Dessiner(); }, donneesSeparees);
                Ui.Remplissage(separe, 12, 7);
                options.Add(separe);
                fenetre.Add(options);
                var note = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Ton disque de {0} s'affichera « {1} Go » dans le système (puissances de deux).", Capacite(go), Tr.Nombre(gio)), 13, Palette.TexteDoux));
                note.style.marginTop = 12;
                fenetre.Add(note);
                Pied(fenetre, () => { etape = 0; Dessiner(); }, () => { etape = 2; progression = 0f; Dessiner(); }, Tr.T("Installer"));
            }
            else
            {
                float vitesse = Mathf.InverseLerp(500f, 14000f, ssd != null ? ssd.debitMo : 500);
                float duree = Mathf.Lerp(9f, 4.2f, vitesse) * (choixSysteme == "double" ? 1.35f : 1f);
                fenetre.Add(Ui.Texte(Tr.T("Installation de {0}", NomSysteme(choixSysteme)), 30, Palette.Texte, true));
                var tache = Ui.Texte("", 17, Palette.Accent, true);
                tache.style.marginTop = 12;
                fenetre.Add(tache);
                var barre = Ui.BarreJauge(0f, Palette.Accent, Ui.AccentB, 12);
                barre.style.marginTop = 10;
                fenetre.Add(barre);
                var explication = Ui.SansTroncature(Ui.Paragraphe("", 14, Palette.Alpha(Palette.Texte, 0.85f)));
                explication.style.marginTop = 12;
                explication.style.minHeight = 60;
                fenetre.Add(explication);
                string[] taches = { Tr.T("Préparation du disque"), Tr.T("Copie des fichiers"), Tr.T("Configuration OS 2.0"), Tr.T("Pilotes de base"), Tr.T("Finalisation") };
                string[] details =
                {
                    Tr.T("Découpage des partitions GPT : amorçage EFI + système."),
                    Tr.T("Copie rapide depuis la clé USB vers le SSD NVMe."),
                    Tr.T("Déploiement de l'environnement de bureau et des outils de diagnostic."),
                    Tr.T("Installation des pilotes génériques en attendant les pilotes constructeurs."),
                    Tr.T("Création du profil et redémarrage sur le SSD.")
                };
                bool termine = false;
                animer = dt =>
                {
                    progression = Mathf.Clamp01(progression + dt / duree);
                    int i = Mathf.Min(taches.Length - 1, Mathf.FloorToInt(progression * taches.Length));
                    tache.text = taches[i] + "  ·  " + Mathf.RoundToInt(progression * 100f) + " %";
                    explication.text = details[i];
                    Ui.MettreAJourBarreJauge(barre, progression);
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
            pied.style.marginTop = 20;
            if (retour != null) pied.Add(Ui.BoutonPicto("fleche-gauche", Tr.T("Retour"), retour));
            pied.Add(Ui.Ressort());
            pied.Add(Ui.BoutonPicto("fleche-droite", libelle ?? Tr.T("Continuer"), suivant, true));
            fenetre.Add(pied);
        }

        VisualElement Partitions(int go, string systeme, bool donnees)
        {
            var barre = new VisualElement();
            barre.style.flexDirection = FlexDirection.Row;
            barre.style.height = 50;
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
                if (part < 0.06f) p.style.minWidth = 98;
                var t = Ui.EllipsisPropre(Ui.Texte(nom, 12, Ui.TexteSurAccent, true));
                p.Add(t);
                barre.Add(p);
            }
            float reste = donnees ? 0.45f : 0f;
            float pourSysteme = 1f - 0.04f - reste;
            Part(Tr.T("EFI"), 0.04f, Palette.OrAccent);
            if (systeme == "double")
            {
                Part("Windows 11 · " + Capacite(Mathf.RoundToInt(go * pourSysteme * 0.55f)), pourSysteme * 0.55f, Palette.Accent);
                Part("Linux · " + Capacite(Mathf.RoundToInt(go * pourSysteme * 0.45f)), pourSysteme * 0.45f, Palette.AccentIA);
            }
            else Part(NomSysteme(systeme) + " · " + Capacite(Mathf.RoundToInt(go * pourSysteme)), pourSysteme, systeme == "linux" ? Palette.AccentIA : Palette.Accent);
            if (donnees) Part(Tr.T("Mes fichiers") + " · " + Capacite(Mathf.RoundToInt(go * reste)), reste, Palette.Valide);
            return barre;
        }

        void Chargement()
        {
            var ssd = Config.Obtenir(Emplacement.Stockage);
            bool linux = systemeActif == "linux";
            dalle.style.backgroundColor = Nuit;
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;
            dalle.Add(Ui.Pastille(linux ? "bios" : "systeme", 110, Color.clear, linux ? Palette.AccentIA : Palette.Accent));
            var nom = Ui.Texte(NomSysteme(systemeActif), 40, Color.white, true);
            nom.style.marginTop = 8;
            dalle.Add(nom);
            var cercle = new VisualElement();
            cercle.style.width = cercle.style.height = 44;
            cercle.style.marginTop = 28;
            float angle = 0f;
            cercle.generateVisualContent += ctx =>
            {
                var trait = ctx.painter2D;
                trait.lineWidth = 4f;
                trait.lineCap = LineCap.Round;
                trait.strokeColor = AccentActif();
                trait.BeginPath();
                trait.Arc(new Vector2(22, 22), 17f, angle, angle + 250f);
                trait.Stroke();
            };
            dalle.Add(cercle);
            float duree = Mathf.Lerp(3.6f, 1.4f, Mathf.InverseLerp(500f, 14000f, ssd != null ? ssd.debitMo : 500));
            int reelles = Mathf.RoundToInt(Mathf.Lerp(14f, 5f, Mathf.InverseLerp(500f, 14000f, ssd != null ? ssd.debitMo : 500)));
            var note = Ui.Texte(Tr.T("Environ {0} secondes sur un vrai PC avec ce SSD ({1} Mo/s).", reelles, Tr.Nombre(ssd != null ? ssd.debitMo : 0)), 14, Palette.Alpha(Color.white, 0.58f));
            note.style.marginTop = 22;
            dalle.Add(note);
            animer = dt =>
            {
                angle += dt * 330f;
                cercle.MarkDirtyRepaint();
                if (chrono >= duree) Aller(Phase.Bureau);
            };
        }

        void Bios()
        {
            dalle.style.backgroundColor = Nuit;
            dalle.style.alignItems = Align.Center;
            dalle.style.justifyContent = Justify.Center;
            var panneau = Ui.Panneau();
            panneau.style.width = 1180;
            panneau.style.maxWidth = Length.Percent(92);
            Ui.Remplissage(panneau, 28, 22);
            dalle.Add(panneau);
            VueBios.Remplir(panneau, atelier, () => Aller(Phase.Demarrage), () => Aller(Phase.Demarrage));
        }

        // ------------------------------------------------------------ VIRTUAL PC OS 2.0 DESKTOP (10 APPS + NANO BANANA WALLPAPERS)

        static readonly string[] Applications =
        {
            "materiel", "moniteur", "jeux", "assistant", "affichage",
            "disques", "reseau", "creatif", "energie", "bureau"
        };

        string NomApplication(string id)
        {
            switch (id)
            {
                case "materiel": return Tr.T("Matériel");
                case "moniteur": return Tr.T("Moniteur");
                case "jeux": return Tr.T("Jeux (12)");
                case "assistant": return Tr.T("IA Locale");
                case "affichage": return Tr.T("Affichage");
                case "disques": return Tr.T("Disques");
                case "reseau": return Tr.T("Réseau");
                case "creatif": return Tr.T("Créatif");
                case "energie": return Tr.T("Énergie");
                case "bureau": return Tr.T("Bureau");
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
                case "reseau": return "reseau_vitesse";
                case "creatif": return "studio_crea";
                case "energie": return "carbone";
                case "bureau": return "wallpaper";
            }
            return "systeme";
        }

        void Ouvrir(string id)
        {
            application = id;
            menuDemarrerOuvert = false;
            questionChoisie = -1;
            installationPilotes = -1f;
            testDisqueProg = -1f;
            testReseauProg = -1f;
            testCreatifProg = -1f;
            if (!string.IsNullOrEmpty(id))
            {
                int vues = Sauvegardes.MarquerAppOsVue(id);
                if (vues >= 5) Succes.Debloquer("os-explorateur", atelier);
            }
            Dessiner();
        }

        void AppliquerFondBureau()
        {
            string fondId = Sauvegardes.Reglages.fondEcranOs;
            var entree = FondsEcran[0];
            foreach (var f in FondsEcran) if (f.id == fondId) { entree = f; break; }
            var tex = Ui.ChargerVisuel(entree.res);
            if (tex != null) Ui.AppliquerImageFond(dalle, tex, false);
            else Ui.FondDegrade(dalle, entree.c1, entree.c2, true);
        }

        void Bureau()
        {
            bool linux = systemeActif == "linux";
            Color accentOs = AccentActif();
            AppliquerFondBureau();
            dalle.style.flexDirection = linux ? FlexDirection.ColumnReverse : FlexDirection.Column;

            // Zone principale : 2 colonnes d'icones de bureau (10 apps) + fenetre active / widgets bureau
            var plan = new VisualElement();
            plan.style.flexGrow = 1;
            plan.style.flexDirection = FlexDirection.Row;
            Ui.Remplissage(plan, 20, 18);
            dalle.Add(plan);

            var grilleIcones = new VisualElement();
            grilleIcones.style.width = 212;
            grilleIcones.style.flexShrink = 0;
            grilleIcones.style.flexDirection = FlexDirection.Row;
            grilleIcones.style.flexWrap = Wrap.Wrap;
            grilleIcones.style.alignContent = Align.FlexStart;
            foreach (var id in Applications)
            {
                string appli = id;
                bool active = application == id;
                var b = new Button(() => Ouvrir(appli));
                Ui.Nettoyer(b);
                b.style.width = 98;
                b.style.alignItems = Align.Center;
                b.style.marginRight = 6;
                b.style.marginBottom = 8;
                Ui.Remplissage(b, 5, 7);
                Ui.Arrondir(b, 12);
                Ui.Douceur(b);
                Color repos = active ? Palette.Alpha(accentOs, 0.25f) : new Color(0f, 0f, 0f, 0.22f);
                b.style.backgroundColor = repos;
                Ui.Border(b, 1, active ? accentOs : new Color(1f, 1f, 1f, 0.08f));
                b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = new Color(1f, 1f, 1f, 0.18f));
                b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = repos);
                var pastille = Ui.Pastille(PictoApplication(id), 44, new Color(0f, 0f, 0f, 0.42f), active ? accentOs : Color.white);
                b.Add(pastille);
                var nom = Ui.Texte(NomApplication(id), 12, Color.white, true);
                nom.pickingMode = PickingMode.Ignore;
                nom.style.marginTop = 4;
                nom.style.unityTextAlign = TextAnchor.MiddleCenter;
                nom.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = Color.black };
                b.Add(nom);
                grilleIcones.Add(b);
            }
            plan.Add(grilleIcones);

            var zone = new VisualElement();
            zone.style.flexGrow = 1;
            zone.style.flexBasis = 0;
            zone.style.alignItems = Align.Center;
            zone.style.justifyContent = Justify.Center;
            zone.style.paddingLeft = 12;
            plan.Add(zone);

            if (application != null) zone.Add(Fenetre());
            else zone.Add(WidgetBureauAccueil(linux, accentOs));

            // Menu Demarrer flottant si ouvert
            if (menuDemarrerOuvert)
            {
                var startMenu = Ui.Panneau();
                startMenu.style.position = Position.Absolute;
                startMenu.style.left = 18;
                if (linux) startMenu.style.top = 56; else startMenu.style.bottom = 56;
                startMenu.style.width = 420;
                Ui.Remplissage(startMenu, 16, 14);
                startMenu.Add(Ui.TitreSection(Tr.T("Applications OS 2.0"), accentOs));
                var grid = Ui.GrilleSouple(6);
                grid.style.marginTop = 8;
                foreach (var id in Applications)
                {
                    string appli = id;
                    var item = Ui.BoutonPicto(PictoApplication(id), NomApplication(id), () => Ouvrir(appli), application == id, 15);
                    item.style.width = Length.Percent(48.5f);
                    item.style.justifyContent = Justify.FlexStart;
                    item.style.marginRight = 5;
                    item.style.marginBottom = 6;
                    grid.Add(item);
                }
                startMenu.Add(grid);
                startMenu.Add(Ui.Separateur(8));
                var foot = Ui.Ligne();
                foot.style.justifyContent = Justify.SpaceBetween;
                foot.Add(Ui.PetitBouton(Tr.T("Redémarrer"), () => Aller(Phase.Demarrage)));
                foot.Add(Ui.PetitBouton(Tr.T("Éteindre"), () => { atelier.Banc.Eteindre(); atelier.AllerA(EtatJeu.Atelier); }));
                startMenu.Add(foot);
                dalle.Add(startMenu);
            }

            // ---- Barre des taches verre depoli + Dock 10 apps + Tray live
            var barre = Ui.Ligne();
            barre.style.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 0.88f);
            barre.style.flexShrink = 0;
            barre.style.borderTopWidth = linux ? 0 : 1;
            barre.style.borderBottomWidth = linux ? 1 : 0;
            barre.style.borderTopColor = barre.style.borderBottomColor = new Color(1f, 1f, 1f, 0.14f);
            Ui.Remplissage(barre, 12, 5);

            var btnStart = Ui.BoutonPicto(linux ? "bios" : "systeme", NomSysteme(systemeActif), () => { menuDemarrerOuvert = !menuDemarrerOuvert; Dessiner(); }, menuDemarrerOuvert, 18);
            Ui.Remplissage(btnStart, 10, 5);
            barre.Add(btnStart);

            barre.Add(Ui.Ressort());
            foreach (var id in Applications)
            {
                string appli = id;
                bool ouverte = application == id;
                var b = new Button(() => Ouvrir(appli));
                Ui.Nettoyer(b);
                Ui.Remplissage(b, 8, 5);
                Ui.Arrondir(b, 8);
                b.style.marginLeft = b.style.marginRight = 2;
                b.style.backgroundColor = ouverte ? Palette.Alpha(accentOs, 0.25f) : Color.clear;
                b.style.borderBottomWidth = ouverte ? 2 : 0;
                b.style.borderBottomColor = accentOs;
                b.tooltip = NomApplication(id);
                b.Add(Pictos.Creer(PictoApplication(id), 18, ouverte ? accentOs : Color.white));
                barre.Add(b);
            }
            barre.Add(Ui.Ressort());

            var tray = Ui.Ligne();
            tray.style.alignItems = Align.Center;
            if (!Config.Pilotes)
            {
                var warn = Ui.PetitBouton(Tr.T("Pilotes !"), () => Ouvrir("materiel"));
                warn.style.backgroundColor = Palette.Attention;
                warn.style.color = Ui.TexteSurAccent;
                warn.style.marginRight = 8;
                tray.Add(warn);
            }
            var icoNet = Pictos.Creer("reseau_vitesse", 15, accentOs);
            icoNet.style.marginRight = 10;
            tray.Add(icoNet);
            horloge = Ui.Texte(DateTime.Now.ToString("HH:mm"), 14, Color.white, true);
            horloge.style.minWidth = 48;
            horloge.style.unityTextAlign = TextAnchor.MiddleRight;
            tray.Add(horloge);
            barre.Add(tray);
            dalle.Add(barre);
        }

        VisualElement WidgetBureauAccueil(bool linux, Color accentOs)
        {
            var m = Mesures.Calculer(Config);
            var rapport = Diagnostic.Analyser(Config);
            var wrap = new VisualElement();
            wrap.style.alignItems = Align.Center;
            wrap.style.maxWidth = 780;

            var carte = Ui.Panneau();
            carte.style.backgroundColor = new Color(0.05f, 0.08f, 0.13f, 0.80f);
            Ui.Remplissage(carte, 26, 22);
            carte.style.alignItems = Align.Center;
            Ui.Border(carte, 1, Palette.Alpha(accentOs, 0.45f));

            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var img = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                img.style.width = img.style.height = 64;
                Ui.Arrondir(img, 14);
                carte.Add(img);
            }
            else carte.Add(Ui.Pastille(linux ? "bios" : "systeme", 64, Palette.Alpha(accentOs, 0.18f), accentOs));

            var titre = Ui.Texte(bienvenue ? Tr.T("Bienvenue sur ton PC OS 2.0 !") : NomSysteme(systemeActif) + " · PC Architecte", 30, Color.white, true);
            titre.style.marginTop = 8;
            carte.Add(titre);
            var sous = Ui.SansTroncature(Ui.Paragraphe(Tr.T("10 applications interactives connectées à ton vrai matériel simulé. Ouvre une icône à gauche ou dans le dock."), 14, new Color(0.84f, 0.90f, 0.96f)));
            sous.style.unityTextAlign = TextAnchor.MiddleCenter;
            sous.style.marginTop = 4;
            carte.Add(sous);

            var stats = Ui.Ligne();
            stats.style.marginTop = 14;
            stats.style.flexWrap = Wrap.Wrap;
            stats.style.justifyContent = Justify.Center;
            void P(string txt, Color c, string pic)
            {
                var p = Ui.Pilule(txt, c, pic);
                p.style.marginRight = 6;
                p.style.marginBottom = 4;
                stats.Add(p);
            }
            P(Tr.T("Score {0}/100", rapport.score), Palette.CouleurScore(rapport.score), "graphique");
            P(Tr.T("{0} FPS 1440p", m.FpsMoyen1440p), accentOs, "manette");
            P(Tr.T("Éco {0} · {1} W", m.energie.noteEco, m.wattsPrise), Palette.Valide, "carbone");
            P(Tr.T("CPU {0}°C · GPU {1}°C", Mathf.RoundToInt(m.TempCpu), Mathf.RoundToInt(m.TempGpu)), Palette.CouleurThermique(Mathf.Max(m.TempCpu, m.TempGpu)), "thermique");
            carte.Add(stats);

            var actions = Ui.Ligne();
            actions.style.marginTop = 14;
            actions.style.flexWrap = Wrap.Wrap;
            actions.style.justifyContent = Justify.Center;
            if (!Config.Pilotes)
            {
                var alerte = Ui.BoutonPicto("attention", Tr.T("Installer les pilotes"), () => Ouvrir("materiel"), true, 16);
                alerte.style.marginRight = 8;
                actions.Add(alerte);
            }
            var btnMon = Ui.BoutonPicto("graphique", Tr.T("Moniteur live"), () => Ouvrir("moniteur"), Config.Pilotes, 15);
            btnMon.style.marginRight = 8;
            actions.Add(btnMon);
            var btnPerso = Ui.BoutonPicto("wallpaper", Tr.T("Fonds d'écran"), () => Ouvrir("bureau"), false, 15);
            actions.Add(btnPerso);
            carte.Add(actions);

            wrap.Add(carte);
            return wrap;
        }

        VisualElement Fenetre()
        {
            var f = Ui.Panneau();
            f.style.width = 1140;
            f.style.maxWidth = Length.Percent(100);
            f.style.maxHeight = Length.Percent(100);
            Ui.Remplissage(f, 0, 0);
            f.style.overflow = Overflow.Hidden;
            var titre = Ui.Ligne();
            titre.style.backgroundColor = Ui.FondRail;
            titre.style.borderBottomWidth = 1;
            titre.style.borderBottomColor = Ui.Trait;
            Ui.Remplissage(titre, 16, 8);
            var picto = Pictos.Creer(PictoApplication(application), 17, AccentActif());
            picto.style.marginRight = 10;
            titre.Add(picto);
            var nom = Ui.Texte(NomApplication(application), 15, Palette.Texte, true);
            nom.style.flexGrow = 1;
            titre.Add(nom);
            var fermer = Ui.Fermer(() => { application = null; bienvenue = false; Dessiner(); });
            titre.Add(fermer);
            f.Add(titre);
            var defilement = Ui.Defilement();
            f.Add(defilement);
            var corps = defilement.contentContainer;
            Ui.Remplissage(corps, 22, 18);
            switch (application)
            {
                case "materiel": AppMateriel(corps); break;
                case "moniteur": AppMoniteur(corps); break;
                case "jeux": AppJeux(corps); break;
                case "assistant": AppAssistant(corps); break;
                case "affichage": AppAffichage(corps); break;
                case "disques": AppDisques(corps); break;
                case "reseau": AppReseau(corps); break;
                case "creatif": AppCreatif(corps); break;
                case "energie": AppEnergie(corps); break;
                case "bureau": AppBureau(corps); break;
            }
            return f;
        }

        static Label Titre(VisualElement p, string texte, string sous = null)
        {
            var t = Ui.Texte(texte, 24, Palette.Texte, true);
            p.Add(t);
            if (sous != null)
            {
                var s = Ui.SansTroncature(Ui.Paragraphe(sous, 13, Palette.TexteDoux));
                s.style.marginTop = 2;
                s.style.marginBottom = 12;
                p.Add(s);
            }
            return t;
        }

        // ---- 1. Materiel & Pilotes
        void AppMateriel(VisualElement p)
        {
            var c = Config;
            Titre(p, Tr.T("Gestionnaire de matériel & pilotes"), Tr.T("Chaque composant détecté par le système d'exploitation et l'état de son pilote."));
            bool pilotes = c.Pilotes;
            foreach (Emplacement e in Enum.GetValues(typeof(Emplacement)))
            {
                var piece = c.Obtenir(e);
                if (piece == null || e == Emplacement.Boitier || e == Emplacement.Refroidissement || e == Emplacement.Alimentation || e == Emplacement.Ventilation) continue;
                bool aBesoin = e == Emplacement.CarteGraphique || e == Emplacement.CarteGraphique2 || e == Emplacement.CarteMere || e == Emplacement.Reseau;
                var ligne = Ui.Ligne();
                ligne.style.backgroundColor = Ui.FondCarte;
                Ui.Remplissage(ligne, 11, 7);
                ligne.style.marginBottom = 5;
                Ui.Arrondir(ligne, 9);
                Ui.Border(ligne, 1, Ui.Trait);
                var picto = Pictos.Creer(Pictos.De(e), 19, AccentActif());
                picto.style.marginRight = 10;
                ligne.Add(picto);
                var textes = new VisualElement();
                textes.style.flexGrow = 1;
                textes.style.flexBasis = 0;
                string vu = !aBesoin || pilotes || e == Emplacement.CarteMere ? piece.nom
                    : e == Emplacement.Reseau ? Tr.T("Contrôleur réseau inconnu")
                    : systemeActif == "linux" ? Tr.T("Carte vidéo générique") : Tr.T("Carte vidéo de base Microsoft");
                textes.Add(Ui.Texte(vu, 14, Palette.Texte, true));
                textes.Add(Ui.Texte(Catalogue.Nom(e) + (aBesoin && !pilotes && e != Emplacement.CarteMere ? " · " + Tr.T("matériel : {0}", piece.nom) : ""), 11, Palette.TexteDoux));
                ligne.Add(textes);
                ligne.Add(Ui.Puce(!aBesoin ? Tr.T("intégré OS") : pilotes ? Tr.T("pilote à jour") : Tr.T("pilote de base"), !aBesoin || pilotes ? Palette.Valide : Palette.Attention));
                p.Add(ligne);
            }
            if (pilotes)
            {
                p.Add(Ui.Avertissement(Tr.T("Tous les pilotes sont à jour : GPU, réseau, chipset et audio fonctionnent à 100 %."), Palette.Valide));
                return;
            }
            var ligneBouton = Ui.Ligne();
            ligneBouton.style.marginTop = 12;
            var installer = Ui.BoutonPicto("telecharger", Tr.T("Installer tous les pilotes"), () => { installationPilotes = 0f; Dessiner(); }, true);
            installer.SetEnabled(installationPilotes < 0f);
            ligneBouton.Add(installer);
            var barre = Ui.BarreJauge(0f, AccentActif(), Palette.Valide, 11);
            barre.style.flexGrow = 1;
            barre.style.marginLeft = 14;
            barre.style.display = installationPilotes >= 0f ? DisplayStyle.Flex : DisplayStyle.None;
            ligneBouton.Add(barre);
            p.Add(ligneBouton);
            if (installationPilotes >= 0f)
                animer = dt =>
                {
                    installationPilotes += dt / 2.6f;
                    Ui.MettreAJourBarreJauge(barre, Mathf.Clamp01(installationPilotes));
                    if (installationPilotes >= 1f)
                    {
                        installationPilotes = -1f;
                        Config.DefinirSysteme(Config.Systeme, true);
                        Succes.Debloquer("pilotes", atelier);
                        Dessiner();
                    }
                };
        }

        // ---- 2. Moniteur Systeme (courbes live Painter2D + tuiles KPI)
        void AppMoniteur(VisualElement p)
        {
            var c = Config;
            var m = Mesures.Calculer(c);
            Titre(p, Tr.T("Moniteur Système temps réel"), Tr.T("Capteurs en direct : températures CPU/GPU/VRM, watts à la prise et acoustique."));
            var bascule = Ui.Onglets(new[] { Tr.T("Au repos (bureau)"), Tr.T("En charge (jeu / calcul)") }, enCharge ? 1 : 0, i => { enCharge = i == 1; Dessiner(); });
            bascule.style.marginBottom = 12;
            p.Add(bascule);

            float cpuVise = enCharge ? m.TempCpu : 30f + (m.TempCpu - 30f) * 0.22f;
            float gpuVise = enCharge ? m.TempGpu : 32f + (m.TempGpu - 32f) * 0.18f;
            float bruitVise = enCharge ? m.bruitDb : Mathf.Max(18f, m.bruitDb - 11f);
            float wattsVise = enCharge ? m.wattsPrise : 55f + m.wattsPrise * 0.07f;

            var tuiles = Ui.GrilleSouple(8);
            tuiles.style.marginBottom = 10;
            VisualElement T(string etiq, string val, string sub, string pic, Color col)
            {
                var t = Ui.TuileStat(etiq, val, "", sub, pic, col);
                t.style.flexGrow = 1; t.style.flexBasis = 180; t.style.marginRight = 6; t.style.marginBottom = 6;
                return t;
            }
            var tCpu = T(Tr.T("CPU"), Mathf.RoundToInt(cpuVise) + " °C", Tr.T("VRM : {0}°C", Mathf.RoundToInt(m.TempVrm)), "cpu_badge", Palette.CouleurThermique(cpuVise));
            var tGpu = T(Tr.T("GPU"), Mathf.RoundToInt(gpuVise) + " °C", Tr.T("Boîtier : {0}°C", Mathf.RoundToInt(m.TempBoitier)), "gpu_badge", Palette.CouleurThermique(gpuVise));
            var tW = T(Tr.T("Puissance"), Mathf.RoundToInt(wattsVise) + " W", Tr.T("Charge alim : {0}%", Mathf.RoundToInt(m.chargeAlimentation * 100f)), "eclair", Palette.OrAccent);
            var tDb = T(Tr.T("Bruit"), bruitVise.ToString("0.0") + " dB", Mesures.MotBruit(bruitVise), "son", Palette.Accent);
            tuiles.Add(tCpu); tuiles.Add(tGpu); tuiles.Add(tW); tuiles.Add(tDb);
            p.Add(tuiles);

            // Graphique multi-courbes defilant en direct
            var histCpu = new List<float>();
            var histGpu = new List<float>();
            var histW = new List<float>();
            for (int i = 0; i < 32; i++)
            {
                histCpu.Add(cpuVise + Mathf.Sin(i * 0.4f) * 1.4f);
                histGpu.Add(gpuVise + Mathf.Cos(i * 0.35f) * 1.2f);
                histW.Add(wattsVise * 0.1f);
            }
            var carteGraph = Ui.CarteVitree(AccentActif());
            carteGraph.Add(Ui.TitreSection(Tr.T("Historique thermique temps réel (CPU °C orange · GPU °C cyan)"), AccentActif()));
            var graph = Ui.GraphiqueCourbeMulti(new List<CourbeTelemetry.SerieCourbe>
            {
                new CourbeTelemetry.SerieCourbe { nom = "CPU °C", couleur = Palette.ThermiqueChaud, valeurs = histCpu.ToArray() },
                new CourbeTelemetry.SerieCourbe { nom = "GPU °C", couleur = Palette.Accent, valeurs = histGpu.ToArray() }
            }, 150, 20f, 100f, 88f, Palette.Erreur);
            graph.style.marginTop = 6;
            carteGraph.Add(graph);
            p.Add(carteGraph);

            float timer = 0f;
            animer = dt =>
            {
                timer += dt;
                if (timer < 0.18f) return;
                timer = 0f;
                float tc = cpuVise + Mathf.Sin(Time.unscaledTime * 1.9f) * 1.8f + UnityEngine.Random.Range(-0.5f, 0.5f);
                float tg = gpuVise + Mathf.Cos(Time.unscaledTime * 1.5f) * 1.5f + UnityEngine.Random.Range(-0.4f, 0.4f);
                float w = wattsVise + Mathf.Sin(Time.unscaledTime * 2.2f) * wattsVise * 0.02f;
                histCpu.RemoveAt(0); histCpu.Add(tc);
                histGpu.RemoveAt(0); histGpu.Add(tg);
                graph.DefinirSeries(new List<CourbeTelemetry.SerieCourbe>
                {
                    new CourbeTelemetry.SerieCourbe { nom = "CPU °C", couleur = Palette.ThermiqueChaud, valeurs = histCpu.ToArray() },
                    new CourbeTelemetry.SerieCourbe { nom = "GPU °C", couleur = Palette.Accent, valeurs = histGpu.ToArray() }
                }, 20f, 100f);
                Ui.MettreAJourTuileStat(tCpu, Mathf.RoundToInt(tc) + " °C");
                Ui.MettreAJourTuileStat(tGpu, Mathf.RoundToInt(tg) + " °C");
                Ui.MettreAJourTuileStat(tW, Mathf.RoundToInt(w) + " W");
            };
        }

        // ---- 3. Jeux & Benchmarks (12 jeux V5 + Upscaling + 1% Low + scene animee au vrai FPS)
        void AppJeux(VisualElement p)
        {
            var c = Config;
            var m = Mesures.Calculer(c, 25f, null, upscalingJeu);
            Titre(p, Tr.T("Jeux & Benchmarks ({0} titres)", m.jeuxDetailles.Count), Tr.T("Choisis un jeu et un mode d'upscaling : la scène tourne au vrai FPS de ton PC."));
            if (m.jeuxDetailles.Count == 0)
            {
                p.Add(Ui.Avertissement(Tr.T("Il faut un processeur et une carte graphique pour lancer un jeu."), Palette.Attention));
                return;
            }
            jeuChoisi = Mathf.Clamp(jeuChoisi, 0, m.jeuxDetailles.Count - 1);

            var barreUp = Ui.Ligne();
            barreUp.style.marginBottom = 8;
            barreUp.style.justifyContent = Justify.SpaceBetween;
            barreUp.Add(Ui.TitreSection(Tr.T("Upscaling IA (DLSS / FSR / XeSS)")));
            barreUp.Add(Ui.Onglets(new[] { Tr.T("Natif"), Tr.T("Qualité"), Tr.T("Équilibré"), Tr.T("Perf") }, (int)upscalingJeu, i => { upscalingJeu = (ModeUpscaling)i; Dessiner(); }));
            p.Add(barreUp);

            var selJeux = Ui.Ligne();
            selJeux.style.flexWrap = Wrap.Wrap;
            selJeux.style.marginBottom = 10;
            for (int i = 0; i < m.jeuxDetailles.Count; i++)
            {
                int idx = i;
                var b = Ui.PetitBouton(m.jeuxDetailles[i].nom, () => { jeuChoisi = idx; Dessiner(); }, i == jeuChoisi);
                Ui.Remplissage(b, 8, 4);
                Ui.Marges(b, 0, 5, 4, 0);
                selJeux.Add(b);
            }
            p.Add(selJeux);

            var jeu = m.jeuxDetailles[jeuChoisi];
            int fps = c.Pilotes ? jeu.fpsAffiches : Mathf.Max(4, Mathf.RoundToInt(jeu.fpsAffiches * 0.12f));
            int low1 = c.Pilotes ? jeu.low1PctEcran : Mathf.Max(2, Mathf.RoundToInt(jeu.low1PctEcran * 0.1f));
            if (!c.Pilotes) p.Add(Ui.Avertissement(Tr.T("Pilote de base actif : installe les pilotes dans « Matériel » pour libérer la carte graphique."), Palette.Attention));

            var scene = new VisualElement();
            scene.style.height = 260;
            scene.style.backgroundColor = new Color(0.03f, 0.05f, 0.1f);
            scene.style.overflow = Overflow.Hidden;
            Ui.Arrondir(scene, 11);
            Ui.Border(scene, 1, Ui.Trait);
            float temps = 0f, attente = 0f;
            scene.generateVisualContent += ctx => DessinerScene(ctx.painter2D, scene.contentRect, temps, jeuChoisi % 3);

            var hud = Ui.Ligne();
            hud.style.position = Position.Absolute;
            hud.style.left = 14; hud.style.top = 10;
            var compteur = Ui.Texte(fps + " FPS", 28, fps >= 60 ? Palette.Valide : fps >= 35 ? Palette.Attention : Palette.Erreur, true);
            compteur.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 6, color = Color.black };
            hud.Add(compteur);
            var lowPill = Ui.Pilule(Tr.T("1% Low : {0} FPS", low1), Palette.Accent);
            lowPill.style.marginLeft = 10;
            hud.Add(lowPill);
            scene.Add(hud);
            p.Add(scene);

            var detail = Ui.SansTroncature(Ui.Paragraphe(Tr.T("{0} · Calculés : {1} FPS · Affichés ({2} {3} Hz) : {4} FPS · 1080p: {5} · 1440p: {6} · 4K: {7} · Limite : {8}.",
                jeu.nom, jeu.fpsEcran, m.ecran.definition, m.ecran.hertz, fps, jeu.fps1080p, jeu.fps1440p, jeu.fps4K, !c.Pilotes ? Tr.T("pilote manquant") : jeu.limite), 13, Palette.TexteDoux));
            detail.style.marginTop = 10;
            p.Add(detail);

            animer = dt =>
            {
                attente += dt;
                float pas = 1f / Mathf.Max(1, fps);
                if (attente < pas) return;
                temps += attente;
                attente = 0f;
                scene.MarkDirtyRepaint();
            };
        }

        static void DessinerScene(Painter2D trait, Rect r, float t, int genre)
        {
            float l = r.width, h = r.height, horizon = h * 0.45f;
            Color principale = genre == 0 ? Palette.Valide : genre == 1 ? Palette.Accent : Palette.OrAccent;
            trait.lineCap = LineCap.Round;
            trait.lineJoin = LineJoin.Round;
            trait.BeginPath();
            trait.Arc(new Vector2(l * 0.72f, horizon - 26f), 40f, 0f, 360f);
            trait.fillColor = Palette.Alpha(principale, 0.35f);
            trait.Fill();
            trait.BeginPath();
            trait.MoveTo(new Vector2(0, horizon));
            for (int i = 0; i <= 12; i++)
            {
                float x = l * i / 12f;
                float y = horizon - (i % 2 == 0 ? 15f : 50f + 22f * Mathf.Sin(i * 1.7f));
                trait.LineTo(new Vector2(x, y));
            }
            trait.LineTo(new Vector2(l, horizon));
            trait.strokeColor = Palette.Alpha(principale, 0.8f);
            trait.lineWidth = 2f;
            trait.Stroke();
            trait.strokeColor = Palette.Alpha(principale, 0.5f);
            trait.lineWidth = 1.4f;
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
            float x0 = l * 0.5f + Mathf.Sin(t * 1.6f) * l * 0.25f, y0 = h * 0.74f + Mathf.Sin(t * 2.3f) * 9f;
            float penche = Mathf.Cos(t * 1.6f) * 12f;
            trait.BeginPath();
            trait.MoveTo(new Vector2(x0, y0 - 30f));
            trait.LineTo(new Vector2(x0 + 38f, y0 + 14f - penche));
            trait.LineTo(new Vector2(x0, y0 + 4f));
            trait.LineTo(new Vector2(x0 - 38f, y0 + 14f + penche));
            trait.ClosePath();
            trait.fillColor = Palette.BlancMateriau;
            trait.Fill();
            trait.BeginPath();
            trait.Arc(new Vector2(x0, y0 + 12f), 6f + 2.5f * Mathf.Sin(t * 30f), 0f, 360f);
            trait.fillColor = Palette.OrAccent;
            trait.Fill();
        }

        // ---- 4. Assistant IA Local (selecteur modeles LLM + questions rapides + prompt libre + streaming reel)
        static readonly string[] Questions = { "C'est quoi la VRAM ?", "Pourquoi mon PC chauffe ?", "À quoi sert l'undervolt ?", "Mon PC est-il équilibré ?" };

        void AppAssistant(VisualElement p)
        {
            var c = Config;
            Titre(p, Tr.T("Assistant IA Local (hors ligne)"), Tr.T("Exécute un vrai modèle de langage sur ta carte graphique à sa vitesse réelle de jetons par seconde."));
            if (c.Obtenir(Emplacement.CarteGraphique) == null)
            {
                p.Add(Ui.Avertissement(Tr.T("Il faut une carte graphique pour exécuter un modèle local."), Palette.Attention));
                return;
            }
            var llms = IA.Modeles.FindAll(x => x.famille == FamilleModeleIA.LLM);
            int maxAff = Mathf.Min(6, llms.Count);
            modeleIaIndex = Mathf.Clamp(modeleIaIndex, 0, maxAff - 1);
            var noms = new string[maxAff];
            for (int i = 0; i < maxAff; i++) noms[i] = llms[i].nom;
            var choix = Ui.Onglets(noms, modeleIaIndex, i => { modeleIaIndex = i; questionChoisie = -1; derniereQuestionLibre = ""; Dessiner(); });
            choix.style.marginBottom = 8;
            p.Add(choix);

            var mod = llms[modeleIaIndex];
            var bilan = IA.EvaluerModele(c, mod, 4, 8192, UsageIA.Discuter, 2);
            float vitesse = bilan.jetonsParSeconde * (c.Pilotes ? 1f : 0.06f);

            var etat = Ui.Ligne();
            etat.style.flexWrap = Wrap.Wrap;
            etat.style.marginBottom = 8;
            if (!bilan.seCharge) etat.Add(Ui.Pilule(Tr.T("Trop lourd ({0} Go requis)", Mathf.RoundToInt(bilan.besoinGo)), Palette.Erreur));
            else
            {
                etat.Add(Ui.Pilule(Tr.T("{0} tok/s", IA.Vitesse(vitesse)), vitesse >= 20 ? Palette.Valide : Palette.Accent, "eclair"));
                var pMem = Ui.Pilule(bilan.toutEnVideo ? Tr.T("100 % VRAM ({0:0.#} Go)", bilan.besoinGo) : Tr.T("Déborde en RAM"), bilan.toutEnVideo ? Palette.Valide : Palette.Attention, "memoire");
                pMem.style.marginLeft = 6;
                etat.Add(pMem);
            }
            p.Add(etat);

            var fil = new VisualElement();
            fil.style.backgroundColor = Ui.FondRail;
            fil.style.minHeight = 200;
            Ui.Remplissage(fil, 16, 12);
            Ui.Arrondir(fil, 10);
            Ui.Border(fil, 1, Ui.Trait);
            p.Add(fil);

            Label reponseLbl = null;
            string texteReponse = null;
            string texteQuestion = null;
            if (bilan.seCharge && (questionChoisie >= 0 || !string.IsNullOrEmpty(derniereQuestionLibre)))
            {
                texteQuestion = !string.IsNullOrEmpty(derniereQuestionLibre) ? derniereQuestionLibre : Tr.T(Questions[questionChoisie]);
                texteReponse = ConstruireReponseIA(c, mod, questionChoisie, derniereQuestionLibre);
                var qBulle = Ui.SansTroncature(Ui.Paragraphe(texteQuestion, 14, Ui.TexteSurAccent, true));
                qBulle.style.alignSelf = Align.FlexEnd;
                qBulle.style.backgroundColor = AccentActif();
                Ui.Remplissage(qBulle, 12, 7);
                Ui.Arrondir(qBulle, 12);
                qBulle.style.marginBottom = 8;
                fil.Add(qBulle);

                reponseLbl = Ui.SansTroncature(Ui.Paragraphe("", 14, Palette.Texte));
                reponseLbl.style.backgroundColor = Ui.FondCarte;
                reponseLbl.style.alignSelf = Align.FlexStart;
                reponseLbl.style.maxWidth = 860;
                Ui.Remplissage(reponseLbl, 13, 9);
                Ui.Arrondir(reponseLbl, 12);
                fil.Add(reponseLbl);
            }
            else fil.Add(Ui.SansTroncature(Ui.Paragraphe(bilan.seCharge ? Tr.T("Choisis une question ci-dessous ou écris ton propre prompt.") : Tr.T("Choisis un modèle plus compact ou augmente la VRAM."), 14, Palette.TexteDoux)));

            // Questions rapides
            var qs = Ui.Ligne();
            qs.style.flexWrap = Wrap.Wrap;
            qs.style.marginTop = 10;
            for (int i = 0; i < Questions.Length; i++)
            {
                int idx = i;
                var b = Ui.PetitBouton(Tr.T(Questions[i]), () => { derniereQuestionLibre = ""; questionChoisie = idx; Dessiner(); }, questionChoisie == i);
                Ui.Marges(b, 0, 6, 5, 0);
                b.SetEnabled(bilan.seCharge);
                qs.Add(b);
            }
            p.Add(qs);

            // Prompt libre
            var barrePrompt = Ui.Ligne();
            barrePrompt.style.marginTop = 8;
            var champ = InterfaceMenus.ChampTexte(promptLibre);
            champ.textEdition.placeholder = Tr.T("Pose une question à l'assistant local…");
            champ.RegisterValueChangedCallback(evt => promptLibre = evt.newValue);
            barrePrompt.Add(champ);
            var envoyer = Ui.BoutonPicto("fleche-droite", Tr.T("Envoyer"), () =>
            {
                if (string.IsNullOrWhiteSpace(promptLibre)) return;
                derniereQuestionLibre = promptLibre.Trim();
                questionChoisie = -1;
                promptLibre = "";
                Dessiner();
            }, true, 15);
            envoyer.SetEnabled(bilan.seCharge);
            barrePrompt.Add(envoyer);
            p.Add(barrePrompt);

            if (reponseLbl == null || string.IsNullOrEmpty(texteReponse)) return;
            float ecrit = 0f;
            bool salue = false;
            animer = dt =>
            {
                ecrit = Mathf.Min(texteReponse.Length, ecrit + dt * Mathf.Max(1.5f, vitesse) * 4f);
                int n = Mathf.FloorToInt(ecrit);
                reponseLbl.text = texteReponse.Substring(0, n) + (n < texteReponse.Length ? " ▌" : "");
                if (n >= texteReponse.Length && !salue) { salue = true; Succes.Debloquer("assistant", atelier); }
            };
        }

        static string ConstruireReponseIA(Configuration c, ModeleIA mod, int qIdx, string libre)
        {
            var m = Mesures.Calculer(c);
            var cpu = c.Obtenir(Emplacement.Processeur);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            if (!string.IsNullOrEmpty(libre))
            {
                return Tr.T("Analyse locale ({0}) pour « {1} » : ton PC équipé d'un {2} et d'une {3} ({4} Go VRAM) affiche un équilibre de {5} % et tourne à {6} FPS en moyenne 1440p pour {7} W à la prise.",
                    mod.nom, libre, cpu != null ? cpu.genre : "CPU", gpu != null ? gpu.genre : "GPU", IA.MemoireVideo(c), m.goulot.equilibrePct, m.FpsMoyen1440p, m.wattsPrise);
            }
            switch (qIdx)
            {
                case 0: return Tr.T("La VRAM (mémoire vidéo) est soudée autour du GPU avec une bande passante massive. Ton PC dispose de {0} Go : tant que les poids + le KV-Cache y tiennent, la génération reste instantanée.", IA.MemoireVideo(c));
                case 1: return Tr.T("Chaque watt consommé se transforme en chaleur. Ici ton PC consomme {0} W : le CPU monte à {1} °C et le GPU à {2} °C avec une aération de {3}/100.", m.wattsComposants, Mathf.RoundToInt(m.TempCpu), Mathf.RoundToInt(m.TempGpu), m.aeration);
                case 2: return Tr.T("L'undervolting abaisse légèrement la tension du CPU (-15 à -30 mV) sans réduire sa fréquence : moins de chaleur, ventilateurs plus discrets et parfois même un boost plus élevé ! Essaie-le dans le Labo Overclock (touche O).");
                default: return Tr.T("Verdict équilibre : {0} % ({1}). {2}", m.goulot.equilibrePct, m.goulot.facteurPrincipal, m.goulot.explication);
            }
        }

        // ---- 5. Test d'Affichage (Multi-Hz + Barres HDR / Gamut)
        void AppAffichage(VisualElement p)
        {
            var ecran = Config.Obtenir(Emplacement.Ecran) ?? Atelier.EcranPrete;
            Titre(p, Tr.T("Test d'Affichage · Fluidité & Couleurs HDR"),
                Tr.T("{0}  ·  {1}  ·  {2} Hz", ecran.nom, ecran.definition, ecran.hertz) + (string.IsNullOrEmpty(ecran.dalle) ? "" : "  ·  " + ecran.dalle));

            bool rapide = ecran.hertz > 60;
            if (rapide)
            {
                var choix = Ui.Onglets(new[] { "60 Hz", ecran.hertz + " Hz" }, Mathf.Clamp(hertzChoisis, 0, 1), i => { hertzChoisis = i; Dessiner(); });
                choix.style.marginBottom = 10;
                p.Add(choix);
            }
            p.Add(Ui.TitreSection(Tr.T("Comparaison fluidité au ralenti (4× plus lent)")));
            var pistes = new List<(VisualElement bille, float hz, float attente)>();
            void Piste(string nom, float hz, Color couleur)
            {
                var ligne = Ui.Ligne();
                ligne.style.marginTop = 8;
                var n = Ui.Texte(nom, 14, Palette.Texte, true);
                n.style.width = 96;
                ligne.Add(n);
                var rail = new VisualElement();
                rail.style.flexGrow = 1; rail.style.height = 36;
                rail.style.backgroundColor = Ui.FondRail;
                Ui.Arrondir(rail, 18);
                var bille = new VisualElement();
                bille.style.position = Position.Absolute;
                bille.style.width = bille.style.height = 28;
                bille.style.top = 4;
                bille.style.backgroundColor = couleur;
                Ui.Arrondir(bille, 14);
                rail.Add(bille);
                ligne.Add(rail);
                p.Add(ligne);
                pistes.Add((bille, hz, 0f));
            }
            Piste("30 Hz", 30f, Palette.Attention);
            Piste("60 Hz", 60f, Palette.Accent);
            if (ecran.hertz > 60) Piste(ecran.hertz + " Hz", ecran.hertz, Palette.Valide);

            // Mire HDR & Gamut Couleurs
            var tHdr = Ui.TitreSection(Tr.T("Mire HDR & Contraste ({0})", string.IsNullOrEmpty(ecran.dalle) ? "IPS" : ecran.dalle));
            Ui.Marges(tHdr, 16, 0, 6, 0);
            p.Add(tHdr);
            var mire = Ui.Ligne();
            mire.style.height = 36;
            mire.style.overflow = Overflow.Hidden;
            Ui.Arrondir(mire, 8);
            Color[] cols = { Color.red, new Color(1f, 0.5f, 0f), Color.yellow, Color.green, Color.cyan, Color.blue, new Color(0.6f, 0.2f, 1f), Color.white };
            foreach (var col in cols)
            {
                var b = new VisualElement();
                b.style.flexGrow = 1; b.style.height = 36; b.style.backgroundColor = col;
                mire.Add(b);
            }
            p.Add(mire);

            var niveaux = Ui.Ligne();
            niveaux.style.height = 22;
            niveaux.style.marginTop = 6;
            niveaux.style.overflow = Overflow.Hidden;
            Ui.Arrondir(niveaux, 6);
            bool oled = !string.IsNullOrEmpty(ecran.dalle) && ecran.dalle.IndexOf("OLED", StringComparison.OrdinalIgnoreCase) >= 0;
            for (int i = 0; i <= 10; i++)
            {
                float lum = oled ? i / 10f : Mathf.Lerp(0.06f, 1f, i / 10f);
                var step = new VisualElement();
                step.style.flexGrow = 1; step.style.height = 22; step.style.backgroundColor = new Color(lum, lum, lum);
                niveaux.Add(step);
            }
            p.Add(niveaux);
            p.Add(Ui.SansTroncature(Ui.Paragraphe(oled
                ? Tr.T("Dalle OLED détectée : noirs absolus (0 nit), contraste infini et temps de réponse quasi instantané.")
                : Tr.T("Dalle LCD rétroéclairée : bonne luminosité SDR/HDR, contraste natif plus doux dans les noirs profonds."), 13, Palette.TexteDoux)));

            float temps = 0f;
            animer = dt =>
            {
                temps += dt;
                for (int i = 0; i < pistes.Count; i++)
                {
                    var piste = pistes[i];
                    float attente = piste.attente + dt;
                    if (attente >= 4f / piste.hz)
                    {
                        attente = 0f;
                        float largeur = piste.bille.parent.contentRect.width - 36f;
                        piste.bille.style.left = 4f + Mathf.PingPong(temps * 185f, Mathf.Max(1f, largeur));
                    }
                    pistes[i] = (piste.bille, piste.hz, attente);
                }
            };
        }

        // ---- 6. Disques & SpeedTest NVMe/SATA anime
        void AppDisques(VisualElement p)
        {
            var c = Config;
            var ssd = c.Obtenir(Emplacement.Stockage);
            var second = c.Obtenir(Emplacement.StockageSecondaire);
            Titre(p, Tr.T("Disques & SpeedTest NVMe"), Tr.T("Partitions et mesure séquentielle Lecture / Écriture de ton stockage."));
            if (ssd == null) return;
            int gio = Mathf.RoundToInt(ssd.capaciteGo * 0.9313f);
            p.Add(Ui.Texte(ssd.nom + "  ·  " + Capacite(ssd.capaciteGo) + " (" + Tr.T("{0} Go", Tr.Nombre(gio)) + ")", 15, Palette.Texte, true));
            p.Add(Partitions(ssd.capaciteGo, c.Systeme == "" ? systemeActif : c.Systeme, donneesSeparees));

            int lectureMax = ssd.debitMo;
            int ecritureMax = ssd.ecritureMo > 0 ? ssd.ecritureMo : Mathf.RoundToInt(ssd.debitMo * 0.85f);
            var carteBench = Ui.CarteVitree(AccentActif());
            carteBench.style.marginTop = 12;
            var topB = Ui.Ligne();
            topB.style.justifyContent = Justify.SpaceBetween;
            topB.Add(Ui.TitreSection(Tr.T("SpeedTest Séquentiel ({0})", ssd.norme), AccentActif()));
            var btnBench = Ui.PetitBouton(testDisqueProg >= 0f && testDisqueProg < 1f ? Tr.T("Mesure…") : Tr.T("Lancer SpeedTest"), () => { testDisqueProg = 0f; Dessiner(); }, true);
            btnBench.SetEnabled(testDisqueProg < 0f || testDisqueProg >= 1f);
            topB.Add(btnBench);
            carteBench.Add(topB);

            float part = testDisqueProg < 0f ? 0f : Mathf.Clamp01(testDisqueProg);
            var barreL = Ui.JaugeDegradee(Tr.T("Lecture séquentielle"), (lectureMax / 15000f) * part,
                part > 0.01f ? Tr.T("{0} Mo/s", Tr.Nombre(Mathf.RoundToInt(lectureMax * part))) : "—", AccentActif(), Palette.Valide, 10);
            barreL.style.marginTop = 8;
            carteBench.Add(barreL);
            var barreE = Ui.JaugeDegradee(Tr.T("Écriture séquentielle"), (ecritureMax / 15000f) * part,
                part > 0.01f ? Tr.T("{0} Mo/s", Tr.Nombre(Mathf.RoundToInt(ecritureMax * part))) : "—", Palette.AccentIA, AccentActif(), 10);
            barreE.style.marginTop = 8;
            carteBench.Add(barreE);
            p.Add(carteBench);

            if (second != null && c.Faite(Finition.CableDisque))
            {
                var p2 = Ui.SansTroncature(Ui.Paragraphe(Tr.T("Second disque actif : {0} ({1} · {2} Mo/s). Copier 100 Go prend ~{3} sur le SSD contre ~{4} sur ce disque.",
                    second.nom, Capacite(second.capaciteGo), Tr.Nombre(second.debitMo), Duree(100000f / Mathf.Max(1, lectureMax)), Duree(100000f / Mathf.Max(1, second.debitMo))), 13, Palette.TexteDoux));
                p2.style.marginTop = 10;
                p.Add(p2);
            }

            if (testDisqueProg >= 0f && testDisqueProg < 1f)
            {
                animer = dt =>
                {
                    testDisqueProg = Mathf.Clamp01(testDisqueProg + dt / 2.2f);
                    if (testDisqueProg >= 1f) Dessiner();
                    else
                    {
                        var lL = barreL.Q<Label>("jauge-valeur");
                        var lE = barreE.Q<Label>("jauge-valeur");
                        var bL = barreL.childCount > 1 ? barreL.ElementAt(1) : null;
                        var bE = barreE.childCount > 1 ? barreE.ElementAt(1) : null;
                        if (bL != null) Ui.MettreAJourBarreJauge(bL, (lectureMax / 15000f) * testDisqueProg);
                        if (bE != null) Ui.MettreAJourBarreJauge(bE, (ecritureMax / 15000f) * testDisqueProg);
                        if (lL != null) lL.text = Tr.T("{0} Mo/s", Tr.Nombre(Mathf.RoundToInt(lectureMax * testDisqueProg)));
                        if (lE != null) lE.text = Tr.T("{0} Mo/s", Tr.Nombre(Mathf.RoundToInt(ecritureMax * testDisqueProg)));
                    }
                };
            }
        }

        // ---- 7. Reseau & Latence (Wi-Fi 7 / 2.5GbE / 10GbE Speed & Ping Test)
        void AppReseau(VisualElement p)
        {
            var cm = Config.Obtenir(Emplacement.CarteMere);
            var net = Config.Obtenir(Emplacement.Reseau);
            bool a10g = (net != null && net.norme.Contains("10")) || (cm != null && cm.ethernet != null && cm.ethernet.Contains("10"));
            bool wifi7 = (net != null && net.norme.Contains("7")) || (cm != null && cm.nom.Contains("WIFI7"));
            bool wifi = (net != null && net.wifi) || (cm != null && cm.wifi);
            string techno = a10g ? "Ethernet 10 Gb/s" : wifi7 ? "Wi-Fi 7 (320 MHz)" : wifi ? "Wi-Fi 6E / Ethernet 2.5G" : "Ethernet 2.5 Gb/s";
            int dlMbps = a10g ? 9400 : wifi7 ? 4200 : 2350;
            int ulMbps = a10g ? 9100 : wifi7 ? 2600 : 1200;
            float pingMs = a10g ? 2.1f : wifi ? 6.4f : 3.2f;

            Titre(p, Tr.T("Réseau & Latence"), Tr.T("Interface active : {0}. Teste le débit local, le ping et le temps de téléchargement d'un jeu de 100 Go.", techno));

            var kpis = Ui.GrilleSouple(8);
            kpis.style.marginBottom = 10;
            float f = testReseauProg < 0f ? 1f : Mathf.Clamp01(testReseauProg);
            VisualElement K(string e, string v, string sub, string pic, Color col)
            {
                var t = Ui.TuileStat(e, v, "", sub, pic, col);
                t.style.flexGrow = 1; t.style.flexBasis = 190; t.style.marginRight = 6; t.style.marginBottom = 6;
                return t;
            }
            var tDl = K(Tr.T("Téléchargement"), Tr.Nombre(Mathf.RoundToInt(dlMbps * f)) + " Mb/s", techno, "reseau_vitesse", AccentActif());
            var tUl = K(Tr.T("Envoi (Upload)"), Tr.Nombre(Mathf.RoundToInt(ulMbps * f)) + " Mb/s", Tr.T("Streaming 4K60 prêt"), "reseau_vitesse", Palette.AccentIA);
            var tPing = K(Tr.T("Latence (Ping)"), pingMs.ToString("0.0") + " ms", pingMs < 5f ? Tr.T("Compétitif e-sport") : Tr.T("Très réactif"), "eclair", Palette.Valide);
            kpis.Add(tDl); kpis.Add(tUl); kpis.Add(tPing);
            p.Add(kpis);

            float sec100Go = 100f * 8000f / Mathf.Max(100, dlMbps);
            p.Add(Ui.Avertissement(Tr.T("Un jeu de 100 Go se télécharge en ~{0} à débit maximal ({1}).", Duree(sec100Go), techno), Palette.Valide));

            var btn = Ui.BoutonPicto("reseau_vitesse", Tr.T("Relancer le test réseau"), () => { testReseauProg = 0f; Dessiner(); }, true, 15);
            btn.style.alignSelf = Align.FlexStart;
            p.Add(btn);

            if (testReseauProg >= 0f && testReseauProg < 1f)
            {
                animer = dt =>
                {
                    testReseauProg = Mathf.Clamp01(testReseauProg + dt / 2f);
                    Ui.MettreAJourTuileStat(tDl, Tr.Nombre(Mathf.RoundToInt(dlMbps * testReseauProg)) + " Mb/s");
                    Ui.MettreAJourTuileStat(tUl, Tr.Nombre(Mathf.RoundToInt(ulMbps * testReseauProg)) + " Mb/s");
                    if (testReseauProg >= 1f) Dessiner();
                };
            }
        }

        // ---- 8. Studio Creatif (Blender 3D / Export 4K / Compilation / Flux IA)
        void AppCreatif(VisualElement p)
        {
            var m = Mesures.Calculer(Config);
            Titre(p, Tr.T("Studio Créatif · Rendu 3D & Montage 4K"), Tr.T("Chronomètre les 4 benchmarks de production lourde sur ton CPU + GPU."));

            var btn = Ui.BoutonPicto("studio_crea", testCreatifProg >= 0f && testCreatifProg < 1f ? Tr.T("Rendu en cours…") : Tr.T("Lancer la suite créative"), () => { testCreatifProg = 0f; Dessiner(); }, true, 16);
            btn.style.alignSelf = Align.FlexStart;
            btn.style.marginBottom = 10;
            btn.SetEnabled(testCreatifProg < 0f || testCreatifProg >= 1f);
            p.Add(btn);

            float f = testCreatifProg < 0f ? 1f : Mathf.Clamp01(testCreatifProg);
            var barres = new List<EntreeBarre>();
            foreach (var cr in m.creatif)
            {
                barres.Add(new EntreeBarre
                {
                    libelle = cr.nom,
                    valeur = cr.scoreSur100 * f,
                    texteValeur = cr.tempsSecondes > 0 ? Tr.T("{0} s ({1}/100)", Mathf.RoundToInt(cr.tempsSecondes), Mathf.RoundToInt(cr.scoreSur100 * f)) : Mathf.RoundToInt(cr.scoreSur100 * f) + "/100",
                    sousDetail = cr.detail,
                    couleur = Palette.AccentIA
                });
            }
            var carte = Ui.CarteVitree(Palette.AccentIA);
            carte.Add(Ui.BarresHorizontales(barres, 100f, 220, 140, 11));
            p.Add(carte);

            if (testCreatifProg >= 0f && testCreatifProg < 1f)
            {
                animer = dt =>
                {
                    testCreatifProg = Mathf.Clamp01(testCreatifProg + dt / 2.4f);
                    if (testCreatifProg >= 1f) Dessiner();
                };
            }
        }

        // ---- 9. Energie & Carbone
        void AppEnergie(VisualElement p)
        {
            var m = Mesures.Calculer(Config);
            var e = m.energie;
            Titre(p, Tr.T("Énergie, Coût sur 5 ans & Empreinte Carbone"), Tr.T("Consommation réelle à la prise, rendement de l'alimentation et bilan écologique."));

            var kpis = Ui.GrilleSouple(8);
            kpis.style.marginBottom = 12;
            VisualElement K(string etiq, string val, string sub, string pic, Color col)
            {
                var t = Ui.TuileStat(etiq, val, "", sub, pic, col);
                t.style.flexGrow = 1; t.style.flexBasis = 175; t.style.marginRight = 6; t.style.marginBottom = 6;
                return t;
            }
            Color cEco = e.noteEco == "A+" || e.noteEco == "A" ? Palette.Valide : e.noteEco == "B" ? Palette.Accent : Palette.OrAccent;
            kpis.Add(K(Tr.T("Classe Éco"), e.noteEco, Tr.T("{0} W à la prise", m.wattsPrise), "carbone", cEco));
            kpis.Add(K(Tr.T("Électricité / an"), Tr.Prix(Mathf.RoundToInt(e.coutElectriciteAnnuel)), Tr.T("{0} kWh / an", Mathf.RoundToInt(e.kwhAnnuel)), "eclair", Palette.OrAccent));
            kpis.Add(K(Tr.T("TCO 5 ans"), Tr.Prix(Mathf.RoundToInt(e.tco5Ans)), Tr.T("Achat {0} + 5 ans élec.", Tr.Prix(e.coutAchat)), "prix", AccentActif()));
            kpis.Add(K(Tr.T("CO₂ / an (FR)"), Mathf.RoundToInt(e.co2KgAnnuelFr) + " kg", Tr.T("Moyenne UE : {0} kg", Mathf.RoundToInt(e.co2KgAnnuelUe)), "carbone", Palette.Valide));
            p.Add(kpis);

            var segments = new List<SegmentJauge>
            {
                new SegmentJauge { libelle = Tr.T("Composants"), valeur = m.wattsComposants, couleur = AccentActif(), texte = m.wattsComposants + " W" },
                new SegmentJauge { libelle = Tr.T("Pertes alim (chaleur)"), valeur = Mathf.Max(5, m.wattsPrise - m.wattsComposants), couleur = Palette.Attention, texte = (m.wattsPrise - m.wattsComposants) + " W" }
            };
            var carte = Ui.CarteVitree(cEco);
            carte.Add(Ui.TitreSection(Tr.T("Répartition électrique (rendement {0} %)", Mathf.RoundToInt(m.rendement * 100f)), cEco));
            var barre = Ui.BarreEmpilee(segments, 14, true);
            barre.style.marginTop = 8;
            carte.Add(barre);
            p.Add(carte);
        }

        // ---- 10. Personnalisation Bureau (4 Nano Banana Wallpapers + Couleur d'accent + Badge Architecte)
        void AppBureau(VisualElement p)
        {
            Titre(p, Tr.T("Personnalisation du Bureau OS 2.0"), Tr.T("Choisis un fond d'écran studio haute définition et ta couleur d'accent système."));

            var options = new List<OptionVisuelle>();
            int actifWall = 0;
            for (int i = 0; i < FondsEcran.Length; i++)
            {
                if (FondsEcran[i].id == Sauvegardes.Reglages.fondEcranOs) actifWall = i;
                options.Add(new OptionVisuelle
                {
                    titre = Tr.T(FondsEcran[i].nom),
                    sousTitre = Tr.T(FondsEcran[i].desc),
                    badge = FondsEcran[i].id == Sauvegardes.Reglages.fondEcranOs ? Tr.T("Actif") : "",
                    picto = "wallpaper",
                    apercu = Ui.ChargerVisuel(FondsEcran[i].res),
                    couleurFond = FondsEcran[i].c1,
                    couleurAccent = AccentActif()
                });
            }
            p.Add(Ui.SelecteurVisuel(options, actifWall, i =>
            {
                Sauvegardes.Reglages.fondEcranOs = FondsEcran[i].id;
                Sauvegardes.EnregistrerReglages();
                Dessiner();
            }, 220));

            var tAcc = Ui.TitreSection(Tr.T("Couleur d'accent du bureau"));
            Ui.Marges(tAcc, 14, 0, 6, 0);
            p.Add(tAcc);
            var rowAcc = Ui.Ligne();
            rowAcc.style.flexWrap = Wrap.Wrap;
            foreach (var acc in AccentsOs)
            {
                var item = acc;
                bool sel = Sauvegardes.Reglages.accentOs == item.id;
                var b = Ui.PetitBouton(Tr.T(item.nom), () =>
                {
                    Sauvegardes.Reglages.accentOs = item.id;
                    Sauvegardes.EnregistrerReglages();
                    Dessiner();
                }, sel);
                b.style.borderBottomWidth = 3;
                b.style.borderBottomColor = item.couleur;
                Ui.Marges(b, 0, 6, 6, 0);
                rowAcc.Add(b);
            }
            p.Add(rowAcc);

            // Badge Systeme & Architecte
            var rang = Carriere.RangPourXp(Sauvegardes.XpCarriere);
            var carteBadge = Ui.CarteVitree(Palette.OrAccent);
            carteBadge.style.marginTop = 10;
            carteBadge.style.flexDirection = FlexDirection.Row;
            carteBadge.style.alignItems = Align.Center;
            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var img = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit };
                img.style.width = img.style.height = 56;
                img.style.marginRight = 14;
                Ui.Arrondir(img, 12);
                carteBadge.Add(img);
            }
            var colB = new VisualElement();
            colB.Add(Ui.TitreSection(Tr.T("Certificat système · PC Architecte 5.0"), Palette.OrAccent));
            colB.Add(Ui.Texte(rang.titre + "  ·  " + Tr.T("{0} XP", Sauvegardes.XpCarriere), 18, Palette.Texte, true));
            colB.Add(Ui.Texte(Tr.T("{0} commandes clients · {1} défis étoilés · Meilleur examen {2}/15",
                Sauvegardes.CommandesReussies, Sauvegardes.TotalEtoiles, Sauvegardes.MeilleurExamen), 12, Palette.TexteDoux));
            carteBadge.Add(colB);
            p.Add(carteBadge);
        }

        static string Duree(float secondes) =>
            secondes < 90f ? Tr.T("{0} secondes", Mathf.Max(1, Mathf.RoundToInt(secondes))) : Tr.T("{0} minutes", Mathf.RoundToInt(secondes / 60f));
    }
}
