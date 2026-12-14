using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Notifications flottantes globales (succes debloques, rang d'Architecte franchi, mise a jour disponible, compte cree).
    // Se superpose proprement en haut a droite par-dessus tous les ecrans sans jamais interrompre le jeu.
    public class NotificationsToast : MonoBehaviour
    {
        const float DureeAffichage = 5.2f;
        const float DureeTransition = 0.28f;
        const int MaxSimultanes = 3;

        class Entree
        {
            public VisualElement carte;
            public VisualElement jauge;
            public float age;
            public float duree;
            public bool fermeture;
        }

        VisualElement conteneur;
        readonly List<Entree> actives = new List<Entree>();

        public void Lier(VisualElement racine)
        {
            if (conteneur != null) conteneur.RemoveFromHierarchy();
            conteneur = new VisualElement { pickingMode = PickingMode.Ignore };
            conteneur.style.position = Position.Absolute;
            conteneur.style.top = 74;
            conteneur.style.right = 24;
            conteneur.style.width = 368;
            conteneur.style.maxWidth = Length.Percent(42);
            conteneur.style.flexDirection = FlexDirection.Column;
            conteneur.style.alignItems = Align.Stretch;
            racine.Add(conteneur);
        }

        public void Afficher(ToastMessage msg)
        {
            if (conteneur == null) return;
            while (actives.Count >= MaxSimultanes)
            {
                actives[0].carte.RemoveFromHierarchy();
                actives.RemoveAt(0);
            }

            Color accent = msg.accent.a > 0.01f ? msg.accent : Palette.Accent;
            var carte = Ui.CarteVitree(accent);
            carte.style.marginBottom = 8;
            carte.style.paddingLeft = carte.style.paddingRight = 14;
            carte.style.paddingTop = 11;
            carte.style.paddingBottom = 8;
            carte.style.opacity = 0f;
            carte.style.translate = new Translate(28f, 0f);
            Ui.Border(carte, 1.5f, Palette.Alpha(accent, 0.72f));

            var ligne = Ui.Ligne();
            ligne.style.alignItems = Align.FlexStart;
            string picto = Pictos.Existe(msg.picto) ? msg.picto : "etoile";
            var pastille = Ui.Pastille(picto, 36, Palette.Alpha(accent, 0.2f), accent);
            pastille.style.marginRight = 11;
            ligne.Add(pastille);

            var textes = Ui.Colonne();
            textes.style.flexGrow = 1;
            textes.style.flexBasis = 0;
            textes.Add(Ui.SansTroncature(Ui.Paragraphe(msg.titre ?? "", 14, Palette.Texte, true)));
            if (!string.IsNullOrEmpty(msg.detail))
            {
                var d = Ui.SansTroncature(Ui.Paragraphe(msg.detail, 12, Palette.TexteDoux));
                d.style.marginTop = 2;
                textes.Add(d);
            }
            if (msg.action != null && !string.IsNullOrEmpty(msg.libelleAction))
            {
                var btn = Ui.PetitBouton(msg.libelleAction, () =>
                {
                    FermerCarte(carte);
                    msg.action();
                }, true);
                btn.style.alignSelf = Align.FlexStart;
                btn.style.marginTop = 6;
                textes.Add(btn);
            }
            ligne.Add(textes);

            var fermer = Ui.BoutonPicto("fermer", null, () => FermerCarte(carte), false, 12);
            Ui.Remplissage(fermer, 4, 4);
            fermer.style.marginLeft = 6;
            ligne.Add(fermer);
            carte.Add(ligne);

            // Fine barre de progression d'auto-fermeture en bas de la notification
            var rail = new VisualElement { pickingMode = PickingMode.Ignore };
            rail.style.height = 3;
            rail.style.marginTop = 8;
            rail.style.backgroundColor = Ui.FondDiscret;
            Ui.Arrondir(rail, 2);
            var jauge = new VisualElement { pickingMode = PickingMode.Ignore };
            jauge.style.height = 3;
            jauge.style.width = Length.Percent(100);
            jauge.style.backgroundColor = accent;
            Ui.Arrondir(jauge, 2);
            rail.Add(jauge);
            carte.Add(rail);

            conteneur.Add(carte);
            actives.Add(new Entree
            {
                carte = carte,
                jauge = jauge,
                age = 0f,
                duree = msg.action != null ? 7.5f : DureeAffichage
            });
        }

        void FermerCarte(VisualElement carte)
        {
            for (int i = 0; i < actives.Count; i++)
                if (actives[i].carte == carte) { actives[i].fermeture = true; actives[i].age = Mathf.Max(actives[i].age, actives[i].duree); break; }
        }

        void Update()
        {
            if (actives.Count == 0) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            for (int i = actives.Count - 1; i >= 0; i--)
            {
                var e = actives[i];
                e.age += dt;
                if (!e.fermeture && e.age < DureeTransition)
                {
                    float k = Mathf.SmoothStep(0f, 1f, e.age / DureeTransition);
                    e.carte.style.opacity = k;
                    e.carte.style.translate = new Translate(Mathf.Lerp(28f, 0f, k), 0f);
                }
                else if (e.age <= e.duree && !e.fermeture)
                {
                    e.carte.style.opacity = 1f;
                    e.carte.style.translate = new Translate(0f, 0f);
                    float reste = Mathf.Clamp01(1f - e.age / e.duree);
                    e.jauge.style.width = Length.Percent(reste * 100f);
                }
                else
                {
                    float fin = Mathf.Clamp01((e.age - e.duree) / DureeTransition);
                    e.carte.style.opacity = 1f - fin;
                    e.carte.style.translate = new Translate(Mathf.Lerp(0f, 24f, fin), 0f);
                    if (fin >= 1f)
                    {
                        e.carte.RemoveFromHierarchy();
                        actives.RemoveAt(i);
                    }
                }
            }
        }
    }
}
