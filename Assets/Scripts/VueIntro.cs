using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Introduction cinematique d'ouverture (EtatJeu.Intro) :
    // 1. Embleme Studio Atelier + signature sonore procedurale sur travelling 3D du PC vitrine.
    // 2. Revelation du titre PC ARCHITECTE et de la signature visuelle 2026.
    // 3. Invite interactive pulsante (« Appuyer sur une touche ou cliquer pour entrer »),
    //    passable a tout moment des 0,35 s.
    public class VueIntro : MonoBehaviour
    {
        const float DelaiMinimumPassage = 0.35f;
        const float InstantTitre = 1.45f;
        const float InstantInvite = 3.05f;

        Atelier atelier;
        VisualElement racine;
        VisualElement voile, bandeauHaut, bandeauBas, blocEmbleme, blocTitre, filetAccent;
        Button piluleInvite;
        Label texteInvite, indicePasser;
        bool actif;
        float temps;
        bool termine;
        bool sonJoue;

        public void Lier(Atelier a, VisualElement conteneur)
        {
            atelier = a;
            racine = conteneur;
            Construire();
        }

        public void Activer(bool oui)
        {
            bool changement = actif != oui;
            actif = oui;
            if (racine == null) return;
            racine.style.display = oui ? DisplayStyle.Flex : DisplayStyle.None;
            if (oui)
            {
                if (changement)
                {
                    temps = 0f;
                    termine = false;
                    sonJoue = false;
                }
                Construire();
                AppliquerAnimation(temps);
            }
        }

        // Permet au controle visuel automatise de figer un instant precis de la sequence.
        public void ForcerInstant(float secondes)
        {
            temps = Mathf.Max(0f, secondes);
            sonJoue = true;
            AppliquerAnimation(temps);
        }

        void Construire()
        {
            if (racine == null) return;
            racine.Clear();
            racine.style.flexDirection = FlexDirection.Column;
            racine.style.alignItems = Align.Center;
            racine.style.justifyContent = Justify.Center;
            racine.style.overflow = Overflow.Hidden;

            // Voile sombre doux qui s'ouvre pour reveler l'atelier 3D vivant en arriere-plan
            Color encre = Palette.EstClair ? new Color(0.93f, 0.96f, 0.99f) : Ui.Encre;
            voile = new VisualElement { pickingMode = PickingMode.Ignore };
            voile.style.position = Position.Absolute;
            voile.style.left = voile.style.top = voile.style.right = voile.style.bottom = 0;
            voile.style.backgroundColor = encre;
            racine.Add(voile);

            // Degrades cinematiques haut & bas pour garantir la lisibilite sur la scene 3D
            bandeauHaut = new VisualElement { pickingMode = PickingMode.Ignore };
            bandeauHaut.style.position = Position.Absolute;
            bandeauHaut.style.left = bandeauHaut.style.right = bandeauHaut.style.top = 0;
            bandeauHaut.style.height = Length.Percent(28);
            Ui.FondDegrade(bandeauHaut, Palette.Alpha(encre, 0.90f), Palette.Alpha(encre, 0f), true);
            racine.Add(bandeauHaut);

            bandeauBas = new VisualElement { pickingMode = PickingMode.Ignore };
            bandeauBas.style.position = Position.Absolute;
            bandeauBas.style.left = bandeauBas.style.right = bandeauBas.style.bottom = 0;
            bandeauBas.style.height = Length.Percent(38);
            Ui.FondDegrade(bandeauBas, Palette.Alpha(encre, 0f), Palette.Alpha(encre, 0.94f), true);
            racine.Add(bandeauBas);

            // Zone centrale heroique dans un ecran de verre studio subtil pour garantir un contraste 10/10 sur toutes les vitrines (meme blanches)
            var centre = new VisualElement { pickingMode = PickingMode.Ignore };
            centre.style.alignItems = Align.Center;
            centre.style.justifyContent = Justify.Center;
            centre.style.backgroundColor = Palette.Alpha(encre, 0.72f);
            Ui.Remplissage(centre, 48, 30);
            Ui.Arrondir(centre, 24);
            Ui.Border(centre, 1, Palette.Alpha(Palette.Accent, 0.32f));
            centre.style.marginBottom = 36;
            racine.Add(centre);

            // Beat 1 : Embleme Studio
            blocEmbleme = new VisualElement { pickingMode = PickingMode.Ignore };
            blocEmbleme.style.alignItems = Align.Center;
            blocEmbleme.style.marginBottom = 18;
            var badgeTex = Ui.ChargerVisuel("badge_architecte");
            if (badgeTex != null)
            {
                var crest = new Image { image = badgeTex, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                crest.style.width = crest.style.height = 88;
                Ui.Arrondir(crest, 20);
                Ui.Border(crest, 2, Palette.Alpha(Palette.Accent, 0.65f));
                blocEmbleme.Add(crest);
            }
            else
            {
                var pastille = Ui.Pastille("processeur", 76, Palette.Alpha(Palette.Accent, 0.18f), Palette.Accent);
                Ui.Border(pastille, 2, Palette.Accent);
                blocEmbleme.Add(pastille);
            }
            var studio = Ui.Texte(Tr.T("ATELIER D'INGÉNIERIE 3D  ·  ÉDITION ULTIME"), 13, Palette.Accent, true);
            studio.style.letterSpacing = 4.2f;
            studio.style.marginTop = 14;
            blocEmbleme.Add(studio);
            centre.Add(blocEmbleme);

            // Beat 2 : Logotype monumental + filet lumineux + signature
            blocTitre = new VisualElement { pickingMode = PickingMode.Ignore };
            blocTitre.style.alignItems = Align.Center;
            var logotype = Ui.Ligne();
            logotype.pickingMode = PickingMode.Ignore;
            logotype.style.justifyContent = Justify.Center;
            var pc = Ui.Texte("PC", 76, Palette.Accent, true);
            pc.style.letterSpacing = -2.2f;
            pc.style.marginRight = 18;
            logotype.Add(pc);
            var arch = Ui.Texte("ARCHITECTE", 76, Palette.Texte, true);
            arch.style.letterSpacing = -2.5f;
            logotype.Add(arch);
            blocTitre.Add(logotype);

            filetAccent = new VisualElement { pickingMode = PickingMode.Ignore };
            filetAccent.style.height = 3;
            filetAccent.style.width = 160;
            filetAccent.style.marginTop = 10;
            filetAccent.style.marginBottom = 14;
            Ui.Arrondir(filetAccent, 2);
            Ui.FondDegrade(filetAccent, Palette.Accent, Ui.AccentB);
            blocTitre.Add(filetAccent);

            var slogan = Ui.Texte(Tr.T("Conçois. Assemble. Repousse les limites du silicium."), 20, Palette.Texte, true);
            slogan.style.letterSpacing = 0.4f;
            blocTitre.Add(slogan);

            var sous = Ui.Texte(Tr.T("{0} composants 2026  ·  Vision thermique IR  ·  Overclocking  ·  OS 2.0", Catalogue.Pieces.Count), 13, Palette.TexteDoux);
            sous.style.letterSpacing = 1.6f;
            sous.style.marginTop = 8;
            blocTitre.Add(sous);
            centre.Add(blocTitre);

            // Beat 3 : Invite pulsante en bas (conforme au shell cinematique)
            piluleInvite = new Button(() => Sortir());
            Ui.Nettoyer(piluleInvite);
            piluleInvite.style.position = Position.Absolute;
            piluleInvite.style.bottom = Length.Percent(12);
            piluleInvite.style.flexDirection = FlexDirection.Row;
            piluleInvite.style.alignItems = Align.Center;
            piluleInvite.style.backgroundColor = Palette.Alpha(Ui.FondCarte, 0.86f);
            Ui.Remplissage(piluleInvite, 24, 12);
            Ui.Arrondir(piluleInvite, 24);
            Ui.Border(piluleInvite, 1.5f, Palette.Alpha(Palette.Accent, 0.65f));
            var pictoEntrer = Pictos.Creer("jouer", 16, Palette.Accent);
            pictoEntrer.style.marginRight = 10;
            piluleInvite.Add(pictoEntrer);
            texteInvite = Ui.Texte(Tr.T("APPUYER SUR UNE TOUCHE OU CLIQUER POUR ENTRER"), 13, Palette.Texte, true);
            texteInvite.style.letterSpacing = 2.6f;
            piluleInvite.Add(texteInvite);
            racine.Add(piluleInvite);

            // Pied discret : version a gauche, indication passer a droite
            var version = Ui.Texte(Tr.T("Version {0}", Application.version), 12, Palette.Alpha(Palette.TexteDoux, 0.8f));
            version.style.position = Position.Absolute;
            version.style.left = 34;
            version.style.bottom = 22;
            racine.Add(version);

            indicePasser = Ui.Texte(Tr.T("Cliquer ou Échap pour passer"), 12, Palette.Alpha(Palette.TexteDoux, 0.78f));
            indicePasser.style.position = Position.Absolute;
            indicePasser.style.right = 34;
            indicePasser.style.bottom = 22;
            racine.Add(indicePasser);

            // Clic n'importe ou sur l'ecran d'intro pour avancer/entrer
            racine.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (actif && temps >= DelaiMinimumPassage) Sortir();
            });
        }

        void Update()
        {
            if (!actif || termine) return;

            if (!sonJoue && atelier != null && atelier.Sons != null && temps >= 0.12f)
            {
                sonJoue = true;
                atelier.Sons.Jouer(Sons.Type.IntroSignature);
            }

            temps += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            AppliquerAnimation(temps);

            if (temps < DelaiMinimumPassage) return;

            var clavier = Keyboard.current;
            var manette = Gamepad.current;
            bool entreeClavier = clavier != null && clavier.anyKey.wasPressedThisFrame;
            bool entreeManette = manette != null && (manette.buttonSouth.wasPressedThisFrame || manette.startButton.wasPressedThisFrame || manette.buttonEast.wasPressedThisFrame);
            if (entreeClavier || entreeManette)
                Sortir();
        }

        void AppliquerAnimation(float t)
        {
            if (voile == null) return;

            // Le rideau sombre s'ouvre doucement pour laisser apparaitre le PC vitrine 3D lumineux
            float opVoile = Mathf.Lerp(0.92f, 0.44f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.2f)));
            voile.style.opacity = opVoile;

            // Beat 1 : Embleme Studio (0.1 -> 1.1 s)
            float kEmb = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.12f) / 0.95f));
            blocEmbleme.style.opacity = kEmb;
            float sEmb = Mathf.Lerp(0.88f, 1f, kEmb);
            blocEmbleme.style.scale = new Scale(new Vector3(sEmb, sEmb, 1f));

            // Beat 2 : Logotype monumental & filet (1.45 -> 2.45 s)
            float kTit = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - InstantTitre) / 0.95f));
            blocTitre.style.opacity = kTit;
            blocTitre.style.translate = new Translate(0, Mathf.Lerp(24f, 0f, kTit));
            filetAccent.style.width = Mathf.Lerp(20f, 180f, kTit);

            // Beat 3 : Invite pulsante (a partir de 3.05 s)
            float kInv = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - InstantInvite) / 0.65f));
            float pulse = 0.52f + 0.48f * (0.5f + 0.5f * Mathf.Sin((t - InstantInvite) * (2f * Mathf.PI / 1.6f)));
            piluleInvite.style.opacity = kInv * (t >= InstantInvite ? pulse : 1f);
            piluleInvite.style.display = kInv > 0.01f ? DisplayStyle.Flex : DisplayStyle.None;

            // L'indication discrete « Passer » s'efface une fois l'invite principale affichee
            indicePasser.style.opacity = Mathf.Clamp01(1f - kInv) * Mathf.Clamp01((t - 0.5f) / 0.5f);
        }

        void Sortir()
        {
            if (termine) return;
            termine = true;
            if (atelier != null && atelier.Sons != null) atelier.Sons.Jouer(Sons.Type.Ouvrir);
            atelier?.TerminerIntro();
        }
    }
}
