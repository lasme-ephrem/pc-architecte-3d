using System.Collections.Generic;
using UnityEngine;

namespace PCArchitecte
{
    // L'atelier autour du PC : etabli, mur, panneau a outils, lampe.
    // Sa forme vient du modele "decor" (Outils/generer_modeles.py) ; ici on lui donne ses couleurs et sa lumiere.
    public static class Decor
    {
        // Centre de la dalle de l'ecran en place : la que finissent les flux d'image.
        public static Vector3 CentreEcran { get; private set; } = new Vector3(-4.5f, 1.65f, 2.6f);
        public static Transform Racine { get; private set; }
        public static bool MurArriereVisible { get; private set; } = true;
        public static int NombreMursArriere => mursArriere.Count;

        static Renderer dalle;
        static int indiceDalle;
        static bool allume;
        static Vector2 tailleDalle = new Vector2(3.2f, 1.8f);
        static Light lampePrincipale;
        static Light refletEtabli;
        static Light lumiereArriere;
        static Light lumiereArriereGauche;
        static readonly List<GameObject> mursArriere = new List<GameObject>();
        static float intensiteLampeBase = 58f;
        static float intensiteRefletBase = 5.2f;
        static float facteurAttenuation = 1f;
        static float partVueArriere;

        // Attenue doucement l'eclairage du decor (ex. mode Vision Thermique IR pour faire ressortir le PC).
        public static void Attenuer(float facteur01)
        {
            facteurAttenuation = Mathf.Clamp(facteur01, 0.05f, 1.2f);
            if (lampePrincipale != null) lampePrincipale.intensity = intensiteLampeBase * facteurAttenuation;
            if (refletEtabli != null) refletEtabli.intensity = intensiteRefletBase * facteurAttenuation;
            AppliquerLumieresArriere();
        }

        // Adapte automatiquement le mur arriere et l'eclairage studio arriere selon la position de la camera.
        // Quand la camera passe derriere le PC (vue ArriereCables / F5 ou rotation 360), le mur arriere
        // s'efface proprement pour ne jamais boucher la vue en noir, tout en gardant l'etabli visible.
        public static void AdapterPourCamera(Vector3 positionCamera)
        {
            bool afficherMur = positionCamera.z < 3.4f;
            MurArriereVisible = afficherMur;
            for (int i = mursArriere.Count - 1; i >= 0; i--)
            {
                if (mursArriere[i] == null) { mursArriere.RemoveAt(i); continue; }
                if (mursArriere[i].activeSelf != afficherMur) mursArriere[i].SetActive(afficherMur);
            }
            partVueArriere = Mathf.InverseLerp(0.6f, 3.6f, positionCamera.z);
            AppliquerLumieresArriere();
        }

        static void AppliquerLumieresArriere()
        {
            if (lumiereArriere != null)
                lumiereArriere.intensity = Mathf.Lerp(2.4f, 22f, partVueArriere) * facteurAttenuation;
            if (lumiereArriereGauche != null)
                lumiereArriereGauche.intensity = Mathf.Lerp(1.8f, 17f, partVueArriere) * facteurAttenuation;
        }

        // Teinte subtile du reflet studio sur l'etabli selon l'ambiance RGB choisie.
        public static void TeinterReflet(Color couleur, float part = 0.25f)
        {
            if (refletEtabli == null) return;
            var neutre = Color.Lerp(Palette.CielAmbiant, Color.white, 0.45f);
            refletEtabli.color = Color.Lerp(neutre, couleur, Mathf.Clamp01(part));
        }

        // Appele quand un modele d'ecran est pose : on retient ou se trouve sa dalle.
        public static void DeclarerDalle(Renderer rendu, int indiceMateriau, Vector3 centre, Vector2 taille)
        {
            tailleDalle = taille;
            dalle = rendu;
            indiceDalle = indiceMateriau;
            CentreEcran = centre;
            AllumerEcran(allume);
        }

        public static void AllumerEcran(bool etat)
        {
            allume = etat;
            if (dalle == null) return;
            var materiaux = dalle.sharedMaterials;
            if (indiceDalle >= materiaux.Length) return;
            materiaux[indiceDalle] = etat ? Formes.Image("ecran_a", CentreEcran, tailleDalle, 1.25f) : Formes.Mat(Palette.Ombre, 0.88f);
            dalle.sharedMaterials = materiaux;
        }

        public static void Construire(Transform parent)
        {
            allume = false;
            mursArriere.Clear();
            MurArriereVisible = true;
            partVueArriere = 0f;
            var modele = Resources.Load<GameObject>("Modeles/decor");
            if (modele == null)
            {
                Debug.LogError("[PC Architecte] Modele du decor introuvable : Resources/Modeles/decor. Relancer Outils/generer_modeles.py.");
                return;
            }
            var decor = Object.Instantiate(modele, parent);
            decor.name = "Decor";
            decor.transform.localPosition = Vector3.zero;
            Racine = decor.transform;
            foreach (var rendu in decor.GetComponentsInChildren<MeshRenderer>())
            {
                var materiaux = rendu.sharedMaterials;
                for (int i = 0; i < materiaux.Length; i++)
                    materiaux[i] = Matiere(materiaux[i] != null ? materiaux[i].name : "");
                rendu.sharedMaterials = materiaux;
            }
            SeparerMurArriere(decor);

            // Lampe d'etabli : la source de lumiere chaude de la scene (memes cotes que le modele).
            var tete = new Vector3(4.6f, 5.6f, 1.2f);
            var vers = (new Vector3(0, 2.2f, 0) - tete).normalized;
            lampePrincipale = new GameObject("Lumiere lampe").AddComponent<Light>();
            lampePrincipale.transform.SetParent(decor.transform, false);
            lampePrincipale.transform.position = tete + vers * 0.5f;
            lampePrincipale.transform.rotation = Quaternion.LookRotation(vers);
            lampePrincipale.type = LightType.Spot;
            lampePrincipale.color = Palette.LumiereCle;
            lampePrincipale.intensity = intensiteLampeBase;
            lampePrincipale.range = 16.5f;
            lampePrincipale.spotAngle = 72f;
            lampePrincipale.innerSpotAngle = 42f;
            lampePrincipale.shadows = LightShadows.Soft;

            // Remplissage doux cote etabli, eloigne de la vitre pour eviter tout reflet speculaire ponctuel.
            refletEtabli = new GameObject(@"Reflet etabli").AddComponent<Light>();
            refletEtabli.transform.SetParent(decor.transform, false);
            refletEtabli.transform.position = new Vector3(-4.2f, 2.2f, -3.6f);
            refletEtabli.type = LightType.Point;
            refletEtabli.color = Color.Lerp(Palette.CielAmbiant, Color.white, 0.45f);
            refletEtabli.intensity = intensiteRefletBase;
            refletEtabli.range = 13f;
            refletEtabli.shadows = LightShadows.None;

            // Eclairage studio arriere : eclaire proprement le plateau arriere, les passe-cables et le panneau I/O en vue Cables (F5).
            lumiereArriere = new GameObject("Lumiere arriere cables").AddComponent<Light>();
            lumiereArriere.transform.SetParent(decor.transform, false);
            lumiereArriere.transform.position = new Vector3(0.4f, 3.6f, 4.3f);
            lumiereArriere.type = LightType.Point;
            lumiereArriere.color = Color.Lerp(Palette.LumiereCle, Color.white, 0.55f);
            lumiereArriere.range = 15f;
            lumiereArriere.shadows = LightShadows.None;

            lumiereArriereGauche = new GameObject("Lumiere arriere IO").AddComponent<Light>();
            lumiereArriereGauche.transform.SetParent(decor.transform, false);
            lumiereArriereGauche.transform.position = new Vector3(-4.2f, 2.8f, 3.4f);
            lumiereArriereGauche.type = LightType.Point;
            lumiereArriereGauche.color = Color.Lerp(Palette.CielAmbiant, Color.white, 0.55f);
            lumiereArriereGauche.range = 14f;
            lumiereArriereGauche.shadows = LightShadows.None;

            facteurAttenuation = 1f;
            AppliquerLumieresArriere();
        }

        // Separe les triangles du mur arriere et des elements muraux (z > 3.95, hors plateau de l'etabli)
        // dans un objet enfant « MurArriere » que l'on peut masquer sans toucher a l'etabli ni au PC.
        static void SeparerMurArriere(GameObject decor)
        {
            var filtres = decor.GetComponentsInChildren<MeshFilter>();
            foreach (var filtre in filtres)
            {
                var source = filtre.sharedMesh;
                var rendu = filtre.GetComponent<MeshRenderer>();
                if (source == null || rendu == null || !source.isReadable) continue;

                var sommets = source.vertices;
                if (sommets == null || sommets.Length == 0) continue;

                var tr = filtre.transform;
                var racines = decor.transform;
                var sommetsDecor = new Vector3[sommets.Length];
                for (int i = 0; i < sommets.Length; i++)
                    sommetsDecor[i] = racines.InverseTransformPoint(tr.TransformPoint(sommets[i]));

                int nbSub = source.subMeshCount;
                var matsSource = rendu.sharedMaterials;
                var trisEtabli = new List<int[]>();
                var matsEtabli = new List<Material>();
                var trisMur = new List<int[]>();
                var matsMur = new List<Material>();
                bool contientMur = false;

                for (int s = 0; s < nbSub; s++)
                {
                    var tris = source.GetTriangles(s);
                    var listeEtabli = new List<int>(tris.Length);
                    var listeMur = new List<int>(tris.Length / 4);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                        Vector3 va = sommetsDecor[a], vb = sommetsDecor[b], vc = sommetsDecor[c];
                        float minZ = Mathf.Min(va.z, Mathf.Min(vb.z, vc.z));
                        float maxY = Mathf.Max(va.y, Mathf.Max(vb.y, vc.y));
                        bool estMur = (minZ > 3.95f && maxY > 0.02f) || (minZ > 4.72f && maxY < -0.45f);
                        if (estMur)
                        {
                            listeMur.Add(a); listeMur.Add(b); listeMur.Add(c);
                            contientMur = true;
                        }
                        else
                        {
                            listeEtabli.Add(a); listeEtabli.Add(b); listeEtabli.Add(c);
                        }
                    }
                    var mat = s < matsSource.Length ? matsSource[s] : null;
                    if (listeEtabli.Count > 0) { trisEtabli.Add(listeEtabli.ToArray()); matsEtabli.Add(mat); }
                    if (listeMur.Count > 0) { trisMur.Add(listeMur.ToArray()); matsMur.Add(mat); }
                }

                if (!contientMur) continue;

                Mesh ConstruirePart(string nomMesh, List<int[]> sousMaillages)
                {
                    var m = new Mesh { name = nomMesh, indexFormat = source.indexFormat };
                    m.vertices = sommets;
                    if (source.normals != null && source.normals.Length == sommets.Length) m.normals = source.normals;
                    if (source.uv != null && source.uv.Length == sommets.Length) m.uv = source.uv;
                    if (source.tangents != null && source.tangents.Length == sommets.Length) m.tangents = source.tangents;
                    if (source.colors != null && source.colors.Length == sommets.Length) m.colors = source.colors;
                    m.subMeshCount = sousMaillages.Count;
                    for (int s = 0; s < sousMaillages.Count; s++) m.SetTriangles(sousMaillages[s], s, false);
                    m.RecalculateBounds();
                    return m;
                }

                filtre.sharedMesh = ConstruirePart(source.name + "_Etabli", trisEtabli);
                rendu.sharedMaterials = matsEtabli.ToArray();

                var murGo = new GameObject("MurArriere");
                murGo.transform.SetParent(tr.parent, false);
                murGo.transform.localPosition = tr.localPosition;
                murGo.transform.localRotation = tr.localRotation;
                murGo.transform.localScale = tr.localScale;
                var murFiltre = murGo.AddComponent<MeshFilter>();
                murFiltre.sharedMesh = ConstruirePart(source.name + "_MurArriere", trisMur);
                var murRendu = murGo.AddComponent<MeshRenderer>();
                murRendu.sharedMaterials = matsMur.ToArray();
                murRendu.shadowCastingMode = rendu.shadowCastingMode;
                murRendu.receiveShadows = rendu.receiveShadows;
                mursArriere.Add(murGo);
            }
        }

        static Material Matiere(string role)
        {
            switch (role)
            {
                case "Etabli": return Formes.Mat(Palette.Bois, 0.38f, 0f, "bois_n", 0.25f, 0.8f, "bois_a");
                case "Bord": return Formes.Mat(Palette.BoisSombre, 0.3f, 0f, "bois_n", 0.5f, 0.6f, "bois_a");
                case "Panneau": return Formes.Mat(Palette.Panneau, 0.3f, 0f, "grain_n", 6f, 0.4f);
                case "Mur": return Formes.Mat(Color.Lerp(Palette.Murs, Palette.Panneau, 0.45f), 0.12f, 0f, "mur_n", 0.35f, 0.8f);
                case "Perfo": return Formes.Mat(Color.Lerp(Palette.Papier, Palette.Panneau, 0.4f), 0.2f, 0f, "grain_n", 6f, 0.3f);
                case "Rouge": return Formes.Mat(Palette.Erreur, 0.4f, 0f, "grain_n", 8f, 0.3f);
                case "MurTrait": return Formes.Mat(Palette.Ombre, 0.1f);
                case "Tapis": return Formes.Mat(Palette.Tapis, 0.2f, 0f, "grain_n", 5f, 0.6f);
                case "TapisTrait": return Formes.Mat(Color.Lerp(Palette.Tapis, Palette.Texte, 0.18f), 0.15f);
                case "Sombre": return Formes.Mat(Palette.Graphite, 0.4f, 0.3f, "grain_n", 8f, 0.4f);
                case "Noir": return Formes.Mat(Palette.Ombre, 0.3f, 0f, "grain_n", 8f, 0.4f);
                case "Pale": return Formes.Mat(Palette.Panneau, 0.5f, 0.1f);
                case "Metal": return Formes.Mat(Palette.Aluminium, 0.62f, 0.95f, "metal_brosse_n", 2f, 0.5f);
                case "Or": return Formes.Mat(Palette.Or, 0.6f, 0.8f);
                case "Accent": return Formes.Mat(Palette.Accent, 0.45f, 0f, "grain_n", 8f, 0.3f);
                case "Clair": return Formes.Mat(Palette.BlancMateriau, 0.4f);
                case "Circuit": return Formes.Mat(Palette.CarteMere, 0.3f);
                case "Carton": return Formes.Mat(Palette.Carton, 0.12f, 0f, "grain_n", 3f, 0.5f);
                case "Etiquette": return Formes.Mat(Palette.Papier, 0.25f);
                case "Poster": return Formes.Poster("Visuels/poster_atelier", new Vector3(0.1f, 6.05f, 4.70f), new Vector2(1.96f, 1.96f));
                case "RubanBureau": return Formes.MateriauRgb(ZoneRgb.Bureau, Formes.CouleurEclairage, 2.2f);
                case "LueurAccent": return Formes.MateriauRgb(ZoneRgb.Bureau, Palette.Accent, 1.6f);
                case "LueurVert": return Formes.Lumineux(Palette.Valide, 0.8f);
                case "LueurLampe": return Formes.Lumineux(Palette.LumiereCle, 4f);
            }
            Debug.LogWarning($"[PC Architecte] Role de materiau inconnu dans le decor : « {role} ».");
            return Formes.Mat(Palette.Graphite);
        }
    }
}
