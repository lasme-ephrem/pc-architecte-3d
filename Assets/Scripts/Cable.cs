using UnityEngine;

namespace PCArchitecte
{
    // Cable souple (maillage fabrique par Formes.Cable). Il peut se derouler de son depart a son arrivee.
    public class Cable : MonoBehaviour
    {
        Mesh maillage;
        int[] triangles;
        int parTroncon;
        float duree, temps = -1f;

        public void Preparer(Mesh m, int[] tous, int trianglesParTroncon)
        {
            maillage = m;
            triangles = tous;
            parTroncon = trianglesParTroncon;
        }

        public void Derouler(float secondes)
        {
            duree = secondes;
            temps = 0f;
            Montrer(0f);
        }

        void Update()
        {
            if (temps < 0f) return;
            temps += Time.deltaTime;
            float t = Mathf.Clamp01(temps / duree);
            Montrer(t);
            if (t >= 1f) temps = -1f;
        }

        void Montrer(float part)
        {
            int troncons = triangles.Length / parTroncon;
            int visibles = Mathf.Clamp(Mathf.CeilToInt(troncons * part), 0, troncons) * parTroncon;
            var partie = new int[visibles];
            System.Array.Copy(triangles, partie, visibles);
            maillage.SetTriangles(partie, 0, false);
        }

        void OnDestroy()
        {
            if (maillage != null) Destroy(maillage);
        }
    }
}
