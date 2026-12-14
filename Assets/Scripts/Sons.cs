using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace PCArchitecte
{
    // Tous les sons du jeu sont fabriques par le code : aucun fichier audio a importer.
    // Quatre sources : les effets, les clics, la musique, et le souffle des ventilateurs quand le PC tourne.
    // Le joueur choisit une palette de sons (Reglages) : chacune a son instrument, son clic et sa musique.
    // Parti pris commun : des sons ronds et doux. Chaque note s'installe en quelques millisecondes (pas de claquement)
    // et s'eteint en s'arrondissant.
    public class Sons : MonoBehaviour
    {
        public enum Type
        {
            Selection, Pose, Retrait, Erreur, Reussite, Etoile, Demarrage, Bip, Clic,
            Onglet, Ouvrir, Fermer, Saisir, Lacher, Visser, Clip, Brancher, Pate, Levier, Ajout, Photo,
            Thermique, OverclockBoost, OverclockAlerte, OverclockCrash, CarriereFanfare, RgbClic,
            IntroSignature, SuccesToast
        }

        // Les palettes, dans l'ordre du reglage. Le code est garde dans les reglages ; les noms sont traduits a l'affichage.
        // Direction artistique douce, chaleureuse et tranquille sur l'ensemble des 14 ambiances (Atelier refondu par defaut).
        public static readonly string[] Codes =
        {
            "atelier", "detente", "lofi", "cafe", "nuage", "jardin", "lagon", "veillee", "synth", "pluie",
            "aurore", "brise", "cosmos", "bibliotheque"
        };
        public static readonly string[] Palettes =
        {
            "Atelier", "Détente", "Lo-fi", "Café", "Nuage", "Jardin zen", "Lagon", "Veillée", "Studio Synth", "Pluie Nocturne",
            "Aurore Boréale", "Brise d'Été", "Nébuleuse Douce", "Bibliothèque & Bois"
        };
        public static readonly string[] Descriptions =
        {
            "Piano feutré, arpèges de guitare douce, nappes velours et basse chaude : calme et lumineux.",
            "Piano électrique sur un rythme tranquille : posé et chaleureux.",
            "Piano feutré, batterie douce et basse ronde : idéal pour se concentrer.",
            "Guitare nylon, contrebasse et flûte, façon bossa-nova : léger et ensoleillé.",
            "Nappes qui flottent et cloches de verre, sans batterie : très calme.",
            "Kalimba, flûte douce et carillon à vent : paisible et lumineux.",
            "Steel-drum, ukulélé et percussions légères : une brise tropicale.",
            "Harpe et cordes en valse lente : doux comme une fin de soirée.",
            "Synthétiseur analogique chaleureux, arpèges doux et basse profonde : moderne et inspirant.",
            "Pluie fine sur la vitre, Rhodes feutré et accords de jazz doux : cocon nocturne.",
            "Piano nordique feutré, violoncelle doux et éclats de verre, sans batterie : paisible et pur.",
            "Guitare acoustique arpégée, Rhodes chaleureux et flûte boisée : solaire et tranquille.",
            "Nappes spatiales velours et harpe céleste en apesanteur, sans percussions : profond et serein.",
            "Piano jazz feutré, contrebasse ronde, balais doux et vibraphone : chaleur d'un salon d'étude.",
        };

        // La palette choisie. Jusqu'a la version 3.1, le reglage etait un numero (Atelier, Arcade, Detente, Neon) :
        // Atelier reste Atelier ; Arcade et Neon n'existent plus, et passent a Detente comme Detente elle-meme.
        public static int Palette
        {
            get
            {
                var r = Sauvegardes.Reglages;
                int i = System.Array.IndexOf(Codes, r.ambianceSons);
                if (i >= 0) return i;
                return r.paletteSons == 0 ? 0 : 1;
            }
        }

        const int Frequence = 44100;
        const float Tau = 2f * Mathf.PI;

        AudioSource effets, clics, musique, souffle;
        AudioClip[] clips;
        float[] dernier;                // dernier depart de chaque son (deux fois le meme son d'affilee n'en font qu'un)
        int paletteChargee = -1;
        Task<float[]> composition;      // musique en cours de fabrication, hors du fil principal
        int paletteComposee, imagesComposees;
        AudioClip suivante;             // musique prete, qui attend la fin du fondu
        static readonly float[] Hauteurs = { 1f, 1.06f, 0.94f, 1.03f };
        int rangClic;

        // Un autre composant peut avoir demande les sons avant notre Awake : on ne les cree qu'une fois.
        void Awake()
        {
            if (effets == null) Preparer();
        }

        // Refait aussi les sons si l'editeur a recharge les scripts en pleine lecture.
        void Preparer()
        {
            effets = Source("Effets", false);
            clics = Source("Clics", false);
            musique = Source("Musique", true);
            souffle = Source("Souffle", true);
            souffle.clip = CreerSouffle();
            souffle.volume = 0f;
            souffle.Play();
            musique.volume = 0f;
            ChargerPalette();
            AppliquerVolumes();
        }

        AudioSource Source(string nom, bool boucle)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = boucle;
            return s;
        }

        // A appeler quand les reglages changent (volumes, palette, profil).
        public void AppliquerVolumes()
        {
            if (effets == null) Preparer();
            var r = Sauvegardes.Reglages;
            AudioListener.volume = 1f;
            effets.volume = r.volumeSons;
            clics.volume = r.volumeSons;
            if (paletteChargee != Palette) ChargerPalette();
        }

        // Change de palette : les effets tout de suite, la musique des qu'elle est prete (fondu enchaine).
        public void ChoisirPalette(int palette)
        {
            Sauvegardes.Reglages.ambianceSons = Codes[Mathf.Clamp(palette, 0, Codes.Length - 1)];
            Sauvegardes.EnregistrerReglages();
            if (effets == null) Preparer();
            else if (paletteChargee != Palette) ChargerPalette();
        }

        void ChargerPalette()
        {
            paletteChargee = Palette;
            if (clips != null)
                foreach (var c in clips) if (c != null) Destroy(c);
            clips = CreerEffets(paletteChargee);
            dernier = new float[clips.Length];
            for (int i = 0; i < dernier.Length; i++) dernier[i] = -1f;
            // La musique dure plus d'une demi-minute : on la fabrique a cote, sans figer l'image.
            int palette = paletteChargee;
            paletteComposee = palette;
            composition = Task.Run(() =>
            {
                var donnees = Musique.Composer(palette, out int images);
                imagesComposees = images;
                return donnees;
            });
        }

        public void Jouer(Type type)
        {
            if (effets == null || clips == null) Preparer();
            // Le meme son demande deux fois dans le meme instant (un bouton et l'action qu'il lance) ne s'entend qu'une fois.
            if (Time.unscaledTime - dernier[(int)type] < 0.05f) return;
            dernier[(int)type] = Time.unscaledTime;
            effets.PlayOneShot(clips[(int)type]);
        }

        // Joue un son un peu plus tard : le temps que l'outil arrive sur la piece.
        public void JouerDans(Type type, float delai)
        {
            if (delai <= 0f) Jouer(type);
            else StartCoroutine(Differer(type, delai));
        }

        IEnumerator Differer(Type type, float delai)
        {
            yield return new WaitForSecondsRealtime(delai);
            Jouer(type);
        }

        // Le son d'un geste de montage, au moment ou l'outil touche la piece.
        public void Geste(Finition f)
        {
            switch (f)
            {
                case Finition.PateThermique: JouerDans(Type.Pate, 0.45f); break;
                case Finition.LevierSocket: JouerDans(Type.Levier, 0.6f); break;
                case Finition.ClipsMemoire: JouerDans(Type.Clip, 0.4f); break;
                case Finition.VisStockage:
                case Finition.VisCarteGraphique: JouerDans(Type.Visser, 0.33f); break;
                case Finition.RangerCables: JouerDans(Type.Lacher, 0.3f); break;
                default: JouerDans(Type.Brancher, 0.55f); break;   // les cables : la prise s'enfonce a la fin
            }
        }

        // Clic d'un bouton de l'interface. Deux clics tres rapproches n'en font qu'un,
        // et la hauteur change un peu d'un clic a l'autre : une suite de clics ne sonne pas comme une machine.
        public void Clic()
        {
            if (effets == null || clips == null) Preparer();
            if (Time.unscaledTime - dernier[(int)Type.Clic] < 0.05f) return;
            dernier[(int)Type.Clic] = Time.unscaledTime;
            clics.pitch = Hauteurs[rangClic++ % Hauteurs.Length];
            clics.PlayOneShot(clips[(int)Type.Clic]);
        }

        void Update()
        {
            if (souffle == null) return;
            // Le souffle suit la vitesse des ventilateurs : plus fort et plus aigu pendant le test.
            float cible = Mathf.Clamp01(Rotor.Vitesse / 9f);
            souffle.volume = Mathf.MoveTowards(souffle.volume, cible * 0.3f * Sauvegardes.Reglages.volumeSons, Time.unscaledDeltaTime * 0.4f);
            souffle.pitch = Mathf.Lerp(0.7f, 1.2f, cible);

            // La musique fabriquee a cote est prete : elle attend que l'ancienne se soit effacee.
            if (composition != null && composition.IsCompleted)
            {
                if (composition.Status == TaskStatus.RanToCompletion && paletteComposee == paletteChargee)
                {
                    if (suivante != null) Destroy(suivante);
                    suivante = AudioClip.Create("Musique " + Palettes[paletteComposee], imagesComposees, 2, Musique.Frequence, false);
                    suivante.SetData(composition.Result, 0);
                }
                else if (composition.IsFaulted) Debug.LogError("[PC Architecte] Musique non fabriquée : " + composition.Exception?.GetBaseException().Message);
                composition = null;
            }
            float visee = Sauvegardes.Reglages.volumeMusique * 0.5f;
            if (suivante != null)
            {
                musique.volume = Mathf.MoveTowards(musique.volume, 0f, Time.unscaledDeltaTime * 1.6f);
                if (musique.volume <= 0.001f || !musique.isPlaying)
                {
                    var ancienne = musique.clip;
                    musique.Stop();
                    musique.clip = suivante;
                    suivante = null;
                    musique.Play();
                    if (ancienne != null) Destroy(ancienne);
                }
            }
            else musique.volume = Mathf.MoveTowards(musique.volume, visee, Time.unscaledDeltaTime * 0.7f);
        }

        // ------------------------------------------------------------ briques sonores

        // Enveloppe d'une note : montee douce (attaque), puis extinction qui s'arrondit.
        static float Note(float t, float attaque, float extinction) =>
            t < 0f ? 0f : (1f - Mathf.Exp(-t / attaque)) * Mathf.Exp(-t / extinction);

        // L'instrument de chaque palette : (hauteur, instant, extinction) -> onde.
        delegate float Voix(float hauteur, float t, float extinction);

        // Marimba : lame de bois frappee, ronde et brillante a la fois.
        static float Marimba(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w) * Mathf.Exp(-t / e) + Mathf.Sin(w * 4f) * Mathf.Exp(-t / (e * 0.14f)) * 0.3f + Mathf.Sin(w * 9.2f) * Mathf.Exp(-t / (e * 0.05f)) * 0.1f)
                 * (1f - Mathf.Exp(-t / 0.002f));
        }

        // Piano electrique : la note s'ouvre brillante puis s'arrondit.
        static float Piano(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w + 1.1f * Mathf.Exp(-t / 0.25f) * Mathf.Sin(w)) * Mathf.Exp(-t / e) + Mathf.Sin(w * 2f) * 0.18f * Mathf.Exp(-t / (e * 0.5f))
                  + Mathf.Sin(w * 7f) * 0.05f * Mathf.Exp(-t / 0.02f)) * (1f - Mathf.Exp(-t / 0.004f));
        }

        // Piano feutre : sourd et doux, les aigus s'eteignent tres vite.
        static float Feutre(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w) * Mathf.Exp(-t / e) + Mathf.Sin(w * 2.002f) * 0.3f * Mathf.Exp(-t / (e * 0.5f)) + Mathf.Sin(w * 3.006f) * 0.1f * Mathf.Exp(-t / (e * 0.3f)))
                 * (1f - Mathf.Exp(-t / 0.005f));
        }

        // Corde pincee (guitare nylon, harpe) : « position » dit ou le doigt pince la corde, les aigus s'eteignent les premiers.
        static float Corde(float h, float t, float e, float position)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t, s = 0f, premiere = Mathf.Sin(Mathf.PI * position);
            for (int k = 1; k <= 6; k++)
                s += Mathf.Sin(w * k) * Mathf.Abs(Mathf.Sin(Mathf.PI * k * position)) / premiere / Mathf.Pow(k, 1.4f) * Mathf.Exp(-t * (1f + 0.55f * (k - 1)) / e);
            return s * 0.75f * (1f - Mathf.Exp(-t / 0.0025f));
        }

        static float Guitare(float h, float t, float e) => Corde(h, t, e, 0.18f);
        static float Harpe(float h, float t, float e) => Corde(h, t, e * 1.4f, 0.27f);

        // Cloche de verre : presque pure, avec une octave legere.
        static float Verre(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w) * Mathf.Exp(-t / (e * 1.3f)) + Mathf.Sin(w * 2f) * 0.22f * Mathf.Exp(-t / (e * 0.6f)) + Mathf.Sin(w * 3.01f) * 0.07f * Mathf.Exp(-t / (e * 0.3f)))
                 * (1f - Mathf.Exp(-t / 0.003f));
        }

        // Kalimba : lame de metal pincee, avec son tintement aigu tres bref.
        static float Kalimba(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w) * Mathf.Exp(-t / e) + (h * 5.93f < 16000f ? Mathf.Sin(w * 5.93f) * 0.28f * Mathf.Exp(-t / 0.03f) : 0f))
                 * (1f - Mathf.Exp(-t / 0.0012f));
        }

        // Steel-drum : l'octave chante presque autant que la note.
        static float SteelPan(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w) * Mathf.Exp(-t / e) + Mathf.Sin(w * 2f) * 0.55f * Mathf.Exp(-t / (e * 0.75f)) + Mathf.Sin(w * 3f) * 0.2f * Mathf.Exp(-t / (e * 0.45f)))
                 * 0.75f * (1f - Mathf.Exp(-t / 0.003f));
        }

        // Synth analogique chaleureux : filtre qui se referme doucement sur deux oscillateurs a peine desaccordes.
        static float SynthAnalogue(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            float filtre = Mathf.Exp(-t / (e * 0.45f));
            return (Mathf.Sin(w) * 0.65f + Mathf.Sin(w * 1.004f) * 0.35f + Mathf.Sin(w * 2f) * 0.32f * filtre + Mathf.Sin(w * 3f) * 0.14f * filtre)
                 * Mathf.Exp(-t / e) * (1f - Mathf.Exp(-t / 0.005f)) * 0.8f;
        }

        // Rhodes feutre pour Pluie Nocturne : timbre chaud et clochette tres legere.
        static float RhodesPluie(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            return (Mathf.Sin(w + 0.65f * Mathf.Exp(-t / 0.22f) * Mathf.Sin(w)) * Mathf.Exp(-t / (e * 1.25f))
                  + Mathf.Sin(w * 2f) * 0.12f * Mathf.Exp(-t / (e * 0.55f))
                  + Mathf.Sin(w * 5f) * 0.04f * Mathf.Exp(-t / 0.03f)) * (1f - Mathf.Exp(-t / 0.005f));
        }

        // Note grave et ronde : presque une sinusoide, a peine epaissie.
        static float Ronde(float hauteur, float t, float extinction)
        {
            if (t < 0f) return 0f;
            return (Mathf.Sin(Tau * hauteur * t) + Mathf.Sin(Tau * hauteur * 3f * t) * 0.08f) * Note(t, 0.012f, extinction);
        }

        // Bruit adouci : chaque valeur glisse vers un nouveau hasard. Plus « vivacite » est petit, plus le son est sourd.
        static readonly System.Random hasard = new System.Random(11);
        static float etatSouffle;

        static float Souffle(float vivacite)
        {
            etatSouffle = Mathf.Lerp(etatSouffle, (float)hasard.NextDouble() * 2f - 1f, Mathf.Clamp01(vivacite));
            return etatSouffle;
        }

        // Petit choc sec : un grain de bruit et une resonance breve (vis, clip, prise).
        static float Choc(float t, float hauteur, float duree)
        {
            if (t < 0f) return 0f;
            return Souffle(0.9f) * Note(t, 0.0004f, duree * 0.5f) * 0.6f + Mathf.Sin(Tau * hauteur * t) * Note(t, 0.0004f, duree);
        }

        static AudioClip Creer(string nom, float duree, System.Func<float, float> onde)
        {
            int n = Mathf.CeilToInt(duree * Frequence);
            var donnees = new float[n];
            etatSouffle = 0f;
            // Les derniers milliemes de seconde sont ramenes a zero : aucun son ne se termine sur un claquement.
            int fin = Frequence / 200;
            for (int i = 0; i < n; i++)
            {
                float sortie = i >= n - fin ? (n - 1 - i) / (float)fin : 1f;
                donnees[i] = onde(i / (float)Frequence) * sortie;
            }
            var clip = AudioClip.Create(nom, n, 1, Frequence, false);
            clip.SetData(donnees, 0);
            return clip;
        }

        // ------------------------------------------------------------ les effets d'une palette

        // Vibraphone soyeux : onde pure avec leger tremolo doux, pour la palette Bibliotheque & Bois.
        static float VibraphoneVoix(float h, float t, float e)
        {
            if (t < 0f) return 0f;
            float w = Tau * h * t;
            float trem = 0.86f + 0.14f * Mathf.Sin(Tau * 4.2f * t);
            return (Mathf.Sin(w) * Mathf.Exp(-t / e) + Mathf.Sin(w * 4f) * 0.08f * Mathf.Exp(-t / 0.04f))
                 * (1f - Mathf.Exp(-t / 0.004f)) * trem;
        }

        // Notes utiles (en hertz).
        const float Sol4 = 392f, Do5 = 523.25f, Mi5 = 659.25f, Sol5 = 783.99f, Si5 = 987.77f, Do6 = 1046.5f, Re6 = 1174.66f, Mi6 = 1318.5f, Sol6 = 1567.98f, Do7 = 2093f;

        static AudioClip[] CreerEffets(int palette)
        {
            string code = Codes[Mathf.Clamp(palette, 0, Codes.Length - 1)];
            Voix v;
            switch (code)
            {
                case "detente": v = Piano; break;
                case "lofi": v = Feutre; break;
                case "cafe": v = Guitare; break;
                case "nuage": v = Verre; break;
                case "jardin": v = Kalimba; break;
                case "lagon": v = SteelPan; break;
                case "veillee": v = Harpe; break;
                case "synth": v = SynthAnalogue; break;
                case "pluie": v = RhodesPluie; break;
                case "aurore": v = Feutre; break;
                case "brise": v = Guitare; break;
                case "cosmos": v = Verre; break;
                case "bibliotheque": v = VibraphoneVoix; break;
                default: v = RhodesPluie; break;   // Atelier 5.1.1 : voix Rhodes feutree douce et lumineuse
            }
            var c = new AudioClip[System.Enum.GetValues(typeof(Type)).Length];

            // Clic : chaque palette a le sien, toujours bref et doux.
            switch (code)
            {
                case "detente":   // un petit bloc de bois
                    c[(int)Type.Clic] = Creer("Clic", 0.08f, t =>
                        (Mathf.Sin(Tau * 880f * t) * Note(t, 0.0006f, 0.014f) + Mathf.Sin(Tau * 1980f * t) * Note(t, 0.0004f, 0.006f) * 0.5f + Souffle(0.6f) * Note(t, 0.0003f, 0.003f) * 0.4f) * 0.2f);
                    break;
                case "lofi":      // une touche feutree, comme un clavier qu'on effleure
                    c[(int)Type.Clic] = Creer("Clic", 0.09f, t =>
                        (Mathf.Sin(Tau * 520f * t) * Note(t, 0.0015f, 0.016f) + Souffle(0.3f) * Note(t, 0.0008f, 0.005f) * 0.5f) * 0.24f);
                    break;
                case "cafe":      // le « toc » d'une baguette sur le bord de la caisse
                    c[(int)Type.Clic] = Creer("Clic", 0.07f, t =>
                        (Mathf.Sin(Tau * 1650f * t) * Note(t, 0.0004f, 0.009f) + Mathf.Sin(Tau * 3900f * t) * Note(t, 0.0003f, 0.004f) * 0.35f + Souffle(0.8f) * Note(t, 0.0002f, 0.002f) * 0.3f) * 0.23f);
                    break;
                case "nuage":     // une goutte d'eau
                    c[(int)Type.Clic] = Creer("Clic", 0.1f, t => Mathf.Sin(Tau * (700f * t + 4500f * t * t)) * Note(t, 0.001f, 0.022f) * 0.22f);
                    break;
                case "jardin":    // une lame de kalimba effleuree
                    c[(int)Type.Clic] = Creer("Clic", 0.12f, t => Kalimba(Sol6, t, 0.04f) * 0.12f + Souffle(0.5f) * Note(t, 0.0003f, 0.002f) * 0.05f);
                    break;
                case "lagon":     // une noix de coco creuse
                    c[(int)Type.Clic] = Creer("Clic", 0.09f, t =>
                        (Mathf.Sin(Tau * (640f + 120f * Mathf.Exp(-t / 0.01f)) * t) * Note(t, 0.0008f, 0.018f) + Mathf.Sin(Tau * 1500f * t) * Note(t, 0.0005f, 0.006f) * 0.35f) * 0.22f);
                    break;
                case "veillee":   // la lame d'une boite a musique
                    c[(int)Type.Clic] = Creer("Clic", 0.15f, t =>
                        (Mathf.Sin(Tau * Do7 * t) * Note(t, 0.0008f, 0.05f) + Mathf.Sin(Tau * Do7 * 2f * t) * Note(t, 0.0005f, 0.02f) * 0.15f) * 0.115f);
                    break;
                case "synth":     // petit « blip » analogique precis
                    c[(int)Type.Clic] = Creer("Clic", 0.09f, t =>
                        (SynthAnalogue(1174.66f, t, 0.024f) * 0.18f + Souffle(0.45f) * Note(t, 0.0004f, 0.003f) * 0.07f));
                    break;
                case "pluie":     // goutte douce sur du bois humide
                    c[(int)Type.Clic] = Creer("Clic", 0.1f, t =>
                        (Mathf.Sin(Tau * (620f * t + 3200f * t * t)) * Note(t, 0.001f, 0.02f) * 0.18f + RhodesPluie(Do6, t, 0.03f) * 0.07f));
                    break;
                case "aurore":    // touche de piano feutre nordique tres douce
                    c[(int)Type.Clic] = Creer("Clic", 0.11f, t =>
                        Feutre(Sol5, t, 0.042f) * 0.17f + Souffle(0.25f) * Note(t, 0.001f, 0.006f) * 0.08f);
                    break;
                case "brise":     // petit toc boise sur la caisse d'une guitare
                    c[(int)Type.Clic] = Creer("Clic", 0.09f, t =>
                        (Mathf.Sin(Tau * (440f + 90f * Mathf.Exp(-t / 0.008f)) * t) * Note(t, 0.001f, 0.018f) * 0.2f + Guitare(Do6, t - 0.003f, 0.028f) * 0.07f));
                    break;
                case "cosmos":    // souffle cristallin aerien
                    c[(int)Type.Clic] = Creer("Clic", 0.12f, t =>
                        Verre(Re6, t, 0.045f) * 0.14f + Souffle(0.2f) * Note(t, 0.0015f, 0.008f) * 0.06f);
                    break;
                case "bibliotheque": // maillet feutre sur vibraphone
                    c[(int)Type.Clic] = Creer("Clic", 0.11f, t =>
                        VibraphoneVoix(Sol5, t, 0.045f) * 0.18f + Souffle(0.28f) * Note(t, 0.0008f, 0.005f) * 0.07f);
                    break;
                default:          // Atelier (defaut) : touche studio feutree, ronde et chaleureuse
                    c[(int)Type.Clic] = Creer("Clic", 0.1f, t =>
                        Mathf.Sin(Tau * (540f + 60f * Mathf.Exp(-t / 0.008f)) * t) * Note(t, 0.0012f, 0.018f) * 0.17f
                        + RhodesPluie(Do6, t - 0.003f, 0.032f) * 0.085f
                        + Souffle(0.25f) * Note(t, 0.0008f, 0.005f) * 0.06f);
                    break;
            }

            // Onglet : deux notes minuscules, a peine un tic.
            c[(int)Type.Onglet] = Creer("Onglet", 0.14f, t => (v(Sol5, t, 0.035f) + v(Do6, t - 0.03f, 0.05f) * 0.8f) * 0.065f);

            // Selection : une quinte qui monte, comme un « oui ».
            c[(int)Type.Selection] = Creer("Selection", 0.32f, t => (v(Do5, t, 0.09f) + v(Sol5, t - 0.05f, 0.13f) * 0.8f) * 0.12f);

            // Pose : un appui sourd, puis deux notes claires (la piece est en place).
            c[(int)Type.Pose] = Creer("Pose", 0.5f, t =>
                Mathf.Sin(Tau * (150f * t - 420f * t * t)) * Note(t, 0.003f, 0.06f) * (t < 0.17f ? 0.4f : 0f)
                + Souffle(0.15f) * Note(t, 0.001f, 0.012f) * 0.2f
                + v(Mi5, t - 0.03f, 0.11f) * 0.09f + v(Do6, t - 0.1f, 0.16f) * 0.08f);

            // Retrait : la meme quinte, a l'envers.
            c[(int)Type.Retrait] = Creer("Retrait", 0.34f, t => (v(Sol5, t, 0.08f) + v(Do5, t - 0.06f, 0.13f) * 0.8f) * 0.11f);

            // Erreur : deux notes graves et rondes qui descendent. On comprend « non » sans sursauter.
            c[(int)Type.Erreur] = Creer("Erreur", 0.5f, t => (Ronde(233.08f, t, 0.12f) + Ronde(174.61f, t - 0.13f, 0.2f)) * 0.2f);

            // Reussite : un accord majeur egrene vers l'aigu, vif et joyeux.
            c[(int)Type.Reussite] = Creer("Reussite", 1.3f, t =>
                (v(Do5, t, 0.25f) + v(Mi5, t - 0.07f, 0.25f) + v(Sol5, t - 0.14f, 0.28f) + v(Do6, t - 0.21f, 0.4f) + v(Mi6, t - 0.3f, 0.5f) * 0.7f) * 0.1f);

            // Etoile : trois notes hautes qui scintillent.
            c[(int)Type.Etoile] = Creer("Etoile", 0.9f, t => (v(Mi6, t, 0.2f) + v(Sol6, t - 0.05f, 0.22f) * 0.7f + v(Do7, t - 0.1f, 0.3f) * 0.5f) * 0.085f);

            // Ouvrir, fermer : trois notes rapides qui montent ou qui redescendent, sur un filet d'air.
            c[(int)Type.Ouvrir] = Creer("Ouvrir", 0.4f, t =>
                (v(Sol4, t, 0.06f) * 0.6f + v(Do5, t - 0.04f, 0.08f) * 0.7f + v(Mi5, t - 0.08f, 0.13f)) * 0.07f
                + Souffle(0.35f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.16f)), 2f) * 0.035f);
            c[(int)Type.Fermer] = Creer("Fermer", 0.36f, t => (v(Mi5, t, 0.06f) + v(Do5, t - 0.04f, 0.08f) * 0.8f + v(Sol4, t - 0.08f, 0.1f) * 0.7f) * 0.06f);

            // Saisir : un petit « hop » qui monte. Lacher : le meme qui se pose.
            c[(int)Type.Saisir] = Creer("Saisir", 0.14f, t => Mathf.Sin(Tau * (300f * t + 3000f * t * t)) * Note(t, 0.002f, 0.03f) * 0.2f + Souffle(0.5f) * Note(t, 0.0005f, 0.004f) * 0.06f);
            c[(int)Type.Lacher] = Creer("Lacher", 0.2f, t =>
                Mathf.Sin(Tau * (220f * t - 520f * t * t)) * Note(t, 0.002f, 0.045f) * (t < 0.2f ? 0.3f : 0f) + Souffle(0.3f) * Note(t, 0.0006f, 0.008f) * 0.12f);

            // Les gestes du montage : des bruits d'atelier, les memes pour toutes les palettes.
            c[(int)Type.Visser] = Creer("Visser", 0.34f, t =>
            {
                float s = 0f;
                for (int i = 0; i < 5; i++) s += Choc(t - i * 0.055f, 2300f + i * 90f, 0.006f) * (0.75f + 0.06f * i);
                return s * 0.2f;
            });
            c[(int)Type.Clip] = Creer("Clip", 0.3f, t =>
                (Choc(t, 3100f, 0.006f) + Mathf.Sin(Tau * 1500f * t) * Note(t, 0.0005f, 0.012f) * 0.8f
               + Choc(t - 0.11f, 3300f, 0.006f) + Mathf.Sin(Tau * 1600f * Mathf.Max(0f, t - 0.11f)) * Note(t - 0.11f, 0.0005f, 0.012f) * 0.8f) * 0.2f);
            c[(int)Type.Brancher] = Creer("Brancher", 0.25f, t =>
                Mathf.Sin(Tau * (160f * t - 380f * t * t)) * Note(t, 0.002f, 0.05f) * (t < 0.2f ? 0.34f : 0f) + Choc(t - 0.018f, 2200f, 0.005f) * 0.16f);
            c[(int)Type.Pate] = Creer("Pate", 0.42f, t =>
            {
                float forme = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f));
                return Souffle(0.04f + 0.22f * forme) * forme * forme * 0.3f + Mathf.Sin(Tau * (300f + 900f * (t - 0.26f)) * (t - 0.26f)) * Note(t - 0.26f, 0.002f, 0.03f) * 0.12f;
            });
            c[(int)Type.Levier] = Creer("Levier", 0.3f, t =>
                (Mathf.Sin(Tau * 1870f * t) + Mathf.Sin(Tau * 2930f * t) * 0.6f + Mathf.Sin(Tau * 4410f * t) * 0.3f) * Note(t, 0.0004f, 0.02f) * 0.1f
                + Mathf.Sin(Tau * 140f * t) * Note(t, 0.002f, 0.05f) * 0.3f + Souffle(0.7f) * Note(t, 0.0003f, 0.004f) * 0.15f);

            // Ajout a la liste : deux notes claires, comme une piece qu'on gagne.
            c[(int)Type.Ajout] = Creer("Ajout", 0.6f, t => (v(Si5, t, 0.07f) + v(Mi6, t - 0.07f, 0.25f)) * 0.1f);

            // Photo : l'obturateur s'ouvre et se referme.
            c[(int)Type.Photo] = Creer("Photo", 0.2f, t =>
                (Souffle(0.8f) * Note(t, 0.0004f, 0.007f) + Souffle(0.6f) * Note(t - 0.07f, 0.0004f, 0.012f) + Mathf.Sin(Tau * 2900f * t) * Note(t - 0.07f, 0.0004f, 0.008f) * 0.3f) * 0.28f);

            // Demarrage : un souffle qui s'ouvre et une note grave qui monte, comme des ventilateurs qui se lancent.
            c[(int)Type.Demarrage] = Creer("Demarrage", 1.4f, t =>
            {
                float forme = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.4f));
                return (Souffle(0.02f + 0.1f * t) * 0.5f + Mathf.Sin(Tau * (55f + 45f * t) * t) * 0.28f) * forme * forme * 0.32f;
            });

            // Bip de la carte mere : trois notes breves, arrondies au debut et a la fin.
            c[(int)Type.Bip] = Creer("Bip", 0.9f, t =>
            {
                float local = t % 0.3f;
                return local < 0.18f ? Mathf.Sin(Tau * 880f * t) * Mathf.Sin(Mathf.PI * local / 0.18f) * 0.13f : 0f;
            });

            // Vision Thermique IR : declic optique de lentille + balayage infrarouge feutre.
            c[(int)Type.Thermique] = Creer("Thermique", 0.38f, t =>
                Choc(t, 2600f, 0.006f) * 0.14f
                + Mathf.Sin(Tau * (960f - 480f * Mathf.Clamp01(t / 0.34f)) * t) * Note(t, 0.008f, 0.11f) * 0.14f
                + Mathf.Sin(Tau * (480f + 160f * Mathf.Clamp01(t / 0.34f)) * t) * Note(t - 0.04f, 0.012f, 0.12f) * 0.08f);

            // Overclock Boost : montee harmonique energique et fluide.
            c[(int)Type.OverclockBoost] = Creer("OverclockBoost", 0.55f, t =>
                (Mathf.Sin(Tau * (260f + 540f * t) * t) * Note(t, 0.015f, 0.2f) * 0.14f
                 + SynthAnalogue(Sol5, t - 0.06f, 0.18f) * 0.10f
                 + SynthAnalogue(Do6, t - 0.14f, 0.22f) * 0.11f));

            // Overclock Alerte : double impulsion thermique grave mais non stridente.
            c[(int)Type.OverclockAlerte] = Creer("OverclockAlerte", 0.44f, t =>
                (Ronde(587.33f, t, 0.07f) + Ronde(493.88f, t - 0.16f, 0.12f)) * 0.19f);

            // Overclock Crash : chute de tension progressive + coupure digitale sourde.
            c[(int)Type.OverclockCrash] = Creer("OverclockCrash", 0.62f, t =>
                Mathf.Sin(Tau * Mathf.Max(45f, 340f - 460f * t) * t) * Note(t, 0.004f, 0.22f) * 0.24f
                + Souffle(0.4f) * Note(t, 0.001f, 0.055f) * 0.16f
                + Ronde(110f, t - 0.18f, 0.16f) * 0.18f);

            // Carriere Fanfare : accord triomphant a 5 notes pour une commande client reussie.
            c[(int)Type.CarriereFanfare] = Creer("CarriereFanfare", 1.48f, t =>
                (v(Do5, t, 0.28f) + v(Mi5, t - 0.08f, 0.28f) + v(Sol5, t - 0.16f, 0.34f)
                 + v(Si5, t - 0.24f, 0.36f) + v(Do6, t - 0.34f, 0.58f) + v(Sol6, t - 0.42f, 0.52f) * 0.65f) * 0.105f);

            // RgbClic : interrupteur tactile lumineux + micro-etincelle cristalline.
            c[(int)Type.RgbClic] = Creer("RgbClic", 0.13f, t =>
                Choc(t, 3400f, 0.004f) * 0.12f + Verre(Mi6, t - 0.005f, 0.045f) * 0.12f);

            // IntroSignature : ouverture cinematique d'atelier (nappe harmonique chaude + arpege cristallin de 4 notes).
            c[(int)Type.IntroSignature] = Creer("IntroSignature", 2.15f, t =>
            {
                float nappe = (SynthAnalogue(130.81f, t, 1.05f) * 0.45f
                             + SynthAnalogue(196.00f, t - 0.06f, 0.98f) * 0.35f
                             + SynthAnalogue(261.63f, t - 0.14f, 0.95f) * 0.30f) * Note(t, 0.18f, 1.15f);
                float arpege = Verre(Do5, t - 0.12f, 0.42f) * 0.38f
                             + Verre(Sol5, t - 0.34f, 0.48f) * 0.42f
                             + Verre(Si5, t - 0.56f, 0.52f) * 0.40f
                             + Verre(Do6, t - 0.78f, 0.85f) * 0.52f;
                return (nappe + arpege) * 0.145f;
            });

            // SuccesToast : double tintement cristallin chaleureux pour les notifications de succes, rang ou mise a jour.
            c[(int)Type.SuccesToast] = Creer("SuccesToast", 0.78f, t =>
                (Verre(Sol5, t, 0.18f) * 0.52f + Verre(Si5, t - 0.09f, 0.24f) * 0.52f + Verre(Re6, t - 0.18f, 0.44f) * 0.58f) * 0.14f);

            return c;
        }

        // Souffle d'air : bruit adouci (chaque echantillon moyenne avec les precedents), en boucle de 2 secondes.
        static AudioClip CreerSouffle()
        {
            const int frequence = 22050;
            int n = frequence * 2;
            var donnees = new float[n];
            var alea = new System.Random(7);
            float lisse = 0f;
            for (int i = 0; i < n; i++)
            {
                lisse = Mathf.Lerp(lisse, (float)alea.NextDouble() * 2f - 1f, 0.045f);
                donnees[i] = lisse;
            }
            // Fondu entre la fin et le debut pour que la boucle ne s'entende pas.
            int fondu = frequence / 10;
            for (int i = 0; i < fondu; i++)
            {
                float k = i / (float)fondu;
                donnees[i] = Mathf.Lerp(donnees[n - fondu + i], donnees[i], k);
            }
            var boucle = new float[n - fondu];
            System.Array.Copy(donnees, boucle, boucle.Length);
            var clip = AudioClip.Create("Souffle", boucle.Length, 1, frequence, false);
            clip.SetData(boucle, 0);
            return clip;
        }

#if UNITY_EDITOR
        // Controle des sons sans les ecouter : ecrit chaque son et chaque musique en fichier WAV dans un dossier.
        public static void EcrireFichiers(string dossier)
        {
            System.IO.Directory.CreateDirectory(dossier);
            for (int p = 0; p < Palettes.Length; p++)
            {
                var donnees = Musique.Composer(p, out int images);
                Wav(System.IO.Path.Combine(dossier, "musique-" + Codes[p] + ".wav"), donnees, 2, Musique.Frequence);
                var effets = CreerEffets(p);
                for (int i = 0; i < effets.Length; i++)
                {
                    var echantillons = new float[effets[i].samples];
                    effets[i].GetData(echantillons, 0);
                    Wav(System.IO.Path.Combine(dossier, "effet-" + Codes[p] + "-" + (Type)i + ".wav"), echantillons, 1, Frequence);
                    DestroyImmediate(effets[i]);
                }
            }
        }

        static void Wav(string chemin, float[] donnees, int canaux, int frequence)
        {
            using (var f = new System.IO.BinaryWriter(System.IO.File.Create(chemin)))
            {
                int octets = donnees.Length * 2;
                f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + octets); f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                f.Write(16); f.Write((short)1); f.Write((short)canaux); f.Write(frequence); f.Write(frequence * canaux * 2); f.Write((short)(canaux * 2)); f.Write((short)16);
                f.Write(System.Text.Encoding.ASCII.GetBytes("data")); f.Write(octets);
                foreach (float v in donnees) f.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
            }
        }
#endif
    }
}
