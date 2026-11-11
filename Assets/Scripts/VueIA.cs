using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Vue IA : on choisit un modele de langage, et on voit ou il se range dans la memoire du PC
    // (cartes graphiques d'abord, memoire vive ensuite), a quelle vitesse il ecrit, ce qu'il coute en electricite,
    // et ce que feraient d'autres machines pour le meme modele.
    public static class VueIA
    {
        static int taille = 2;      // indice dans IA.Tailles
        static int precision = 2;   // indice dans IA.Precisions
        static UsageIA usage = UsageIA.Discuter;
        static int heures = 1;      // indice dans IA.HeuresParJour

        const string Exemple = "Un PC, c'est une équipe. Le processeur donne les ordres, la mémoire vive garde le travail en cours, le SSD range ce qui doit rester, et la carte graphique calcule des milliers de choses à la fois. Pour un modèle de langage, tout se joue dans la mémoire vidéo : chaque mot que j'écris demande de relire tous mes nombres, et ils doivent tenir au plus près des cœurs de calcul. ";

        public static void Remplir(VisualElement p, Atelier a)
        {
            var c = a.Config;
            int milliards = IA.Tailles[taille], bits = IA.Precisions[precision], parJour = IA.HeuresParJour[heures];
            var bilan = IA.PourConfiguration(c, milliards, bits, usage, parJour);
            var gpu = c.Obtenir(Emplacement.CarteGraphique);
            var gpu2 = c.Obtenir(Emplacement.CarteGraphique2);
            var ram = c.Obtenir(Emplacement.Memoire);
            var cpu = c.Obtenir(Emplacement.Processeur);

            p.Add(Ui.EnTete("couches", Tr.T("Vue IA"), () => a.Ouvrir(Outil.Aucun), Tr.T("Où se range un modèle de langage dans ton PC, et à quelle vitesse il répond.")));

            var corps = new VisualElement();
            corps.style.flexDirection = FlexDirection.Row;
            corps.style.flexGrow = 1;
            corps.style.flexShrink = 1;
            p.Add(corps);

            // ---- Colonne de gauche : les choix
            var gauche = Ui.Defilement();
            gauche.style.width = 300;
            gauche.style.flexShrink = 0;
            gauche.style.marginRight = 18;
            corps.Add(gauche);
            var choix = gauche.contentContainer;

            Rubrique(choix, Tr.T("Taille du modèle"), Tr.T("En milliards de nombres (paramètres). Plus il y en a, plus le modèle est fin, et lourd."));
            var tailles = Rangee(choix);
            for (int i = 0; i < IA.Tailles.Length; i++)
            {
                int index = i;
                Choix(tailles, IA.Tailles[i].ToString(), taille == i, () => { taille = index; a.RafraichirInterface(); });
            }
            Rubrique(choix, Tr.T("Précision"), Tr.T("Combien de bits pour écrire chaque nombre. Compresser réduit la taille : {0}.", IA.QualitePrecision(bits)));
            var precisions = Rangee(choix);
            for (int i = 0; i < IA.Precisions.Length; i++)
            {
                int index = i;
                Choix(precisions, Tr.T("{0} bits", IA.Precisions[i]), precision == i, () => { precision = index; a.RafraichirInterface(); });
            }
            Rubrique(choix, Tr.T("Usage"), IA.ExplicationUsage(usage));
            var usages = Rangee(choix);
            foreach (UsageIA u in Enum.GetValues(typeof(UsageIA)))
            {
                var valeur = u;
                Choix(usages, IA.NomUsage(u), usage == u, () => { usage = valeur; a.RafraichirInterface(); });
            }
            Rubrique(choix, Tr.T("Heures de calcul par jour"), null);
            var durees = Rangee(choix);
            for (int i = 0; i < IA.HeuresParJour.Length; i++)
            {
                int index = i;
                Choix(durees, Tr.T("{0} h", IA.HeuresParJour[i]), heures == i, () => { heures = index; a.RafraichirInterface(); });
            }

            // Le NPU : la petite puce d'IA des processeurs recents
            var npu = Ui.Carte(Color.clear);
            npu.style.marginTop = 14;
            var teteNpu = Ui.Ligne();
            var pictoNpu = Pictos.Creer("processeur", 16, Palette.Accent);
            pictoNpu.style.marginRight = 8;
            teteNpu.Add(pictoNpu);
            teteNpu.Add(Ui.Texte(Tr.T("Et le NPU ?"), 15, Palette.Texte, true));
            npu.Add(teteNpu);
            string possede = cpu == null ? "" : cpu.npu ? Tr.T("Ton processeur en a un. ") : Tr.T("Ton processeur n'en a pas. ");
            var texteNpu = Ui.Paragraphe(possede + Tr.T("Le NPU est une petite puce d'IA logée dans le processeur. Elle consomme très peu et sert aux tâches légères et permanentes : flouter le fond de la webcam, transcrire la voix, retoucher une photo. Elle est bien trop modeste pour un modèle de langage : là, c'est la carte graphique qui travaille."), 13, Palette.TexteDoux);
            texteNpu.style.marginTop = 4;
            npu.Add(texteNpu);
            choix.Add(npu);

            // ---- Centre : la memoire du PC, case par case
            var centre = Ui.Defilement();
            centre.style.flexGrow = 1;
            centre.style.flexBasis = 0;
            centre.style.marginRight = 18;
            corps.Add(centre);
            var vue = centre.contentContainer;

            var titre = Ui.Paragraphe(Tr.T("Modèle de {0} milliards de paramètres en {1} bits : {2} Go à loger pour {3}.", milliards, usage == UsageIA.Entrainer ? 16 : bits, Go(bilan.besoinGo), IA.NomUsage(usage).ToLower()), 16, Palette.Texte, true);
            titre.style.marginBottom = 10;
            vue.Add(titre);

            if (gpu == null)
                vue.Add(Ui.Avertissement(Tr.T("Monte d'abord une carte graphique : sans elle, tout le modèle tourne sur le processeur, très lentement."), Palette.Attention));

            // Une case vaut 1, 2, 4 ou 8 Go, pour que la plus grande memoire tienne en quatre rangees.
            float plusGrand = Mathf.Max(ram != null ? ram.capaciteGo : 0f, Mathf.Max(gpu != null ? gpu.vramGo : 0f, gpu2 != null ? gpu2.vramGo : 0f));
            int unite = plusGrand > 192 ? 8 : plusGrand > 96 ? 4 : plusGrand > 48 ? 2 : 1;
            int rang = 0;
            foreach (var carte in new[] { gpu, gpu2 })
            {
                if (carte == null) continue;
                float pris = rang < bilan.parCarte.Count ? bilan.parCarte[rang] : 0f;
                Color couleur = rang == 0 ? Palette.Accent : new Color(0.65f, 0.52f, 1f);
                vue.Add(Memoire(rang == 0 ? Tr.T("Mémoire vidéo de la carte graphique") : Tr.T("Mémoire vidéo de la seconde carte"), carte.genre, carte.vramGo, pris, 0f, couleur, unite, "carte-graphique"));
                rang++;
            }
            if (ram != null)
                vue.Add(Memoire(Tr.T("Mémoire vive"), ram.genre, ram.capaciteGo, bilan.dansViveGo, Mathf.Min(6f, ram.capaciteGo), Palette.Attention, unite, "memoire"));
            var legende = Ui.Texte(Tr.T("Une case = {0} Go. En couleur : le modèle. En gris : le système. Vide : libre.", unite), 12, Palette.TexteDoux);
            legende.style.marginTop = 2;
            legende.style.marginBottom = 10;
            vue.Add(legende);

            // Verdict, en une phrase
            string verdict;
            Color teinte;
            if (!bilan.seCharge)
            {
                verdict = Tr.T("Il manque {0} Go : ce modèle ne peut pas se charger sur ce PC. Compresse-le, prends plus de mémoire vidéo, ou plus de mémoire vive.", Go(bilan.horsMemoireGo));
                teinte = Palette.Erreur;
            }
            else if (bilan.toutEnVideo)
            {
                verdict = gpu2 != null && bilan.parCarte.Count > 1 && bilan.parCarte[1] > 0.01f
                    ? Tr.T("Le modèle se partage entre les deux cartes et tient en entier dans leur mémoire vidéo : chaque mot traverse les deux cartes, au rythme de la plus lente.")
                    : Tr.T("Tout tient dans la mémoire vidéo : c'est le cas idéal, la carte graphique calcule seule.");
                teinte = Palette.Valide;
            }
            else
            {
                verdict = Tr.T("{0} Go débordent dans la mémoire vive : cette partie est calculée par le processeur, bien plus lentement, et elle freine tout le reste.", Go(bilan.dansViveGo));
                teinte = Palette.Attention;
            }
            vue.Add(Ui.Avertissement(verdict, teinte));

            // Chiffres
            var chiffres = new VisualElement();
            chiffres.style.flexDirection = FlexDirection.Row;
            chiffres.style.flexShrink = 0;
            vue.Add(chiffres);
            string vitesse = bilan.seCharge ? IA.Vitesse(bilan.jetonsParSeconde) : "—";
            Chiffre(chiffres, "eclair", vitesse, Tr.T("jetons par seconde"),
                bilan.seCharge ? Tr.T("environ {0} mots par seconde", IA.Vitesse(bilan.jetonsParSeconde * 0.75f)) : Tr.T("ne se charge pas"),
                !bilan.seCharge ? Palette.Erreur : bilan.jetonsParSeconde >= 20 ? Palette.Valide : bilan.jetonsParSeconde >= 5 ? Palette.Accent : Palette.Attention);
            Chiffre(chiffres, "prise", bilan.watts + " W", Tr.T("tirés à la prise"), Tr.T("{0} par mois à {1} h par jour", Tr.Prix(Mathf.RoundToInt(bilan.coutMensuel)), parJour), Palette.Or);
            if (usage != UsageIA.Discuter)
                Chiffre(chiffres, "horloge", bilan.seCharge ? Duree(bilan.heuresPourAjuster) : "—", Tr.T("pour 10 000 exemples"), usage == UsageIA.Ajuster ? Tr.T("un ajustement courant") : Tr.T("une goutte d'eau : un vrai entraînement en lit des milliards"), Palette.Texte);

            // Demonstration : une reponse qui s'ecrit a la vitesse calculee
            if (bilan.seCharge && usage == UsageIA.Discuter)
            {
                var demo = Ui.Carte(Color.clear);
                demo.style.marginTop = 10;
                demo.style.minHeight = 96;
                var tete = Ui.Ligne();
                var picto = Pictos.Creer("ia", 15, Palette.Accent);
                picto.style.marginRight = 8;
                tete.Add(picto);
                tete.Add(Ui.TitreSection(Tr.T("Sa réponse, à cette vitesse")));
                demo.Add(tete);
                var texte = Ui.Paragraphe("", 14, Palette.Texte);
                texte.style.marginTop = 6;
                demo.Add(texte);
                string exemple = Tr.T(Exemple);
                float debut = Time.unscaledTime;
                // Un jeton vaut environ quatre caracteres.
                float caracteresParSeconde = bilan.jetonsParSeconde * 4f;
                texte.schedule.Execute(() =>
                {
                    int n = Mathf.FloorToInt((Time.unscaledTime - debut) * caracteresParSeconde) % (exemple.Length + Mathf.CeilToInt(caracteresParSeconde * 2f) + 1);
                    texte.text = exemple.Substring(0, Mathf.Min(n, exemple.Length)) + (n < exemple.Length ? " |" : "");
                }).Every(40);
                vue.Add(demo);
            }

            // ---- Colonne de droite : d'autres machines pour le meme modele
            var droite = new VisualElement();
            droite.style.width = 350;
            droite.style.flexShrink = 0;
            corps.Add(droite);
            droite.Add(Ui.Texte(Tr.T("Et avec une autre machine ?"), 18, Palette.Texte, true));
            var intro = Ui.Paragraphe(Tr.T("Certaines machines n'ont qu'une seule grande mémoire, partagée entre processeur et puce graphique : moins rapides qu'une grosse carte graphique, mais elles chargent d'énormes modèles."), 13, Palette.TexteDoux);
            intro.style.marginTop = 4;
            intro.style.marginBottom = 8;
            droite.Add(intro);
            var defilement = Ui.Defilement();
            defilement.style.flexGrow = 1;
            droite.Add(defilement);
            var liste = defilement.contentContainer;
            var rapport = Diagnostic.Analyser(c);
            liste.Add(Machine(Tr.T("Ton PC"), (gpu != null ? Tr.T("{0} Go de mémoire vidéo", bilan.memoireVideoGo) : Tr.T("sans carte graphique")) + (ram != null ? "  ·  " + Tr.T("{0} Go de mémoire vive", ram.capaciteGo) : ""),
                rapport.prixTotal, bilan, true, null));
            foreach (var m in IA.Machines)
                liste.Add(Machine(m.nom, m.detail, m.prix, IA.PourMachine(m, milliards, bits, usage, parJour), false, m.fiabilite));
            var note = Ui.Paragraphe(Tr.T("Vitesses : ordres de grandeur. Prix constatés le {0} ; certaines de ces machines ne se vendent plus neuves.", References.DateEnClair()), 12, Palette.TexteDoux);
            note.style.marginTop = 6;
            liste.Add(note);
        }

        static string Go(float go) => go >= 10f ? Mathf.RoundToInt(go).ToString() : go.ToString("0.#");

        static string Duree(float heures) =>
            heures < 1f ? Tr.T("{0} min", Mathf.Max(1, Mathf.RoundToInt(heures * 60f))) : heures < 48f ? Tr.T("{0} h", Mathf.RoundToInt(heures)) : Tr.T("{0} jours", Mathf.RoundToInt(heures / 24f));

        static void Rubrique(VisualElement parent, string titre, string aide)
        {
            var t = Ui.TitreSection(titre);
            t.style.marginTop = parent.childCount > 0 ? 14 : 0;
            parent.Add(t);
            if (string.IsNullOrEmpty(aide)) return;
            var a = Ui.Paragraphe(aide, 13, Palette.TexteDoux);
            a.style.marginTop = 3;
            parent.Add(a);
        }

        static VisualElement Rangee(VisualElement parent)
        {
            var l = Ui.Ligne();
            l.style.flexWrap = Wrap.Wrap;
            l.style.marginTop = 6;
            l.style.flexShrink = 0;
            parent.Add(l);
            return l;
        }

        static void Choix(VisualElement rangee, string nom, bool actif, Action action)
        {
            var b = Ui.PetitBouton(nom, action, actif);
            Ui.Remplissage(b, 12, 6);
            Ui.Marges(b, 0, 6, 6, 0);
            Ui.Arrondir(b, 20);
            rangee.Add(b);
        }

        // Une memoire dessinee case par case : le modele en couleur, le systeme en gris, le reste vide.
        static VisualElement Memoire(string titre, string nom, float capaciteGo, float occupeGo, float systemeGo, Color couleur, int unite, string picto)
        {
            var bloc = new VisualElement();
            bloc.style.flexShrink = 0;
            bloc.style.marginBottom = 10;
            var tete = Ui.Ligne();
            var dessin = Pictos.Creer(picto, 16, couleur);
            dessin.style.marginRight = 8;
            tete.Add(dessin);
            var t = Ui.Texte(titre, 14, Palette.Texte, true);
            t.style.marginRight = 8;
            tete.Add(t);
            var n = Ui.Texte(nom, 13, Palette.TexteDoux);
            n.style.flexGrow = 1;
            n.style.flexBasis = 0;
            n.style.overflow = Overflow.Hidden;
            n.style.whiteSpace = WhiteSpace.NoWrap;
            n.style.textOverflow = TextOverflow.Ellipsis;
            tete.Add(n);
            var v = Ui.Texte(Tr.T("{0} sur {1} Go", Go(occupeGo), Go(capaciteGo)), 13, occupeGo > 0.01f ? couleur : Palette.TexteDoux, true);
            v.style.marginLeft = 8;
            tete.Add(v);
            bloc.Add(tete);

            var grille = new VisualElement();
            grille.style.flexDirection = FlexDirection.Row;
            grille.style.flexWrap = Wrap.Wrap;
            grille.style.marginTop = 6;
            int cases = Mathf.Max(1, Mathf.CeilToInt(capaciteGo / unite));
            int reservees = Mathf.RoundToInt(systemeGo / unite);
            float pleines = occupeGo / unite;
            for (int i = 0; i < cases; i++)
            {
                var c = new VisualElement();
                c.style.width = c.style.height = 15;
                c.style.marginRight = c.style.marginBottom = 3;
                Ui.Arrondir(c, 4);
                // Les cases du systeme sont les premieres ; le modele se range ensuite.
                float part = Mathf.Clamp01(pleines - (i - reservees));
                if (i < reservees) c.style.backgroundColor = Palette.Alpha(Palette.TexteDoux, 0.55f);
                else if (part >= 0.99f) c.style.backgroundColor = couleur;
                else if (part > 0.01f) c.style.backgroundColor = Palette.Alpha(couleur, 0.25f + 0.6f * part);
                else c.style.backgroundColor = Ui.FondDiscret;
                grille.Add(c);
            }
            bloc.Add(grille);
            return bloc;
        }

        static void Chiffre(VisualElement rangee, string picto, string valeur, string unite, string detail, Color couleur)
        {
            var carte = Ui.Carte(Color.clear);
            carte.style.flexGrow = 1;
            carte.style.flexBasis = 0;
            carte.style.marginRight = 8;
            Ui.Remplissage(carte, 12, 10);
            var tete = Ui.Ligne();
            var dessin = Pictos.Creer(picto, 15, couleur);
            dessin.style.marginRight = 6;
            tete.Add(dessin);
            tete.Add(Ui.TitreSection(unite));
            carte.Add(tete);
            var v = Ui.Texte(valeur, 30, couleur, true);
            v.style.marginTop = 2;
            carte.Add(v);
            carte.Add(Ui.Paragraphe(detail, 12, Palette.TexteDoux));
            rangee.Add(carte);
        }

        static VisualElement Machine(string nom, string detail, int prix, BilanIA bilan, bool joueur, string fiabilite)
        {
            var carte = Ui.Carte(Color.clear);
            carte.style.flexShrink = 0;
            if (joueur) Ui.Border(carte, 1, Palette.Alpha(Palette.Accent, 0.6f));
            var tete = Ui.Ligne();
            tete.style.alignItems = Align.FlexStart;
            var n = Ui.Paragraphe(nom, 14, Palette.Texte, true);
            n.style.flexGrow = 1;
            n.style.flexBasis = 0;
            n.style.marginRight = 8;
            tete.Add(n);
            tete.Add(Ui.Texte(Tr.Prix(prix), 15, Palette.Or, true));
            carte.Add(tete);
            var d = Ui.Paragraphe(detail, 12, Palette.TexteDoux);
            d.style.marginTop = 2;
            carte.Add(d);
            var puces = Ui.Ligne();
            puces.style.flexWrap = Wrap.Wrap;
            puces.style.marginTop = 6;
            if (!bilan.seCharge) puces.Add(Ui.Puce(Tr.T("le modèle n'y tient pas"), Palette.Erreur));
            else
            {
                puces.Add(Ui.Puce(Tr.T("{0} jetons/s", IA.Vitesse(bilan.jetonsParSeconde)), bilan.jetonsParSeconde >= 20 ? Palette.Valide : bilan.jetonsParSeconde >= 5 ? Palette.Accent : Palette.Attention));
                if (!bilan.toutEnVideo) puces.Add(Ui.Puce(Tr.T("déborde"), Palette.Attention));
                puces.Add(Ui.Puce(Tr.T("{0} par mois", Tr.Prix(Mathf.RoundToInt(bilan.coutMensuel))), Palette.TexteDoux));
            }
            if (fiabilite == "ancien") puces.Add(Ui.Puce(Tr.T("dernier prix connu"), Palette.TexteDoux));
            if (fiabilite == "estime") puces.Add(Ui.Puce(Tr.T("prix estimé"), Palette.TexteDoux));
            carte.Add(puces);
            return carte;
        }
    }
}
