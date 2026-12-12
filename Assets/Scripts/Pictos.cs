using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCArchitecte
{
    // Pictogrammes du jeu, dessines au trait (aucune police d'icones : rien ne peut manquer a l'affichage).
    // Chaque pictogramme est une liste de traces dans une grille de 24 x 24, ecrits comme un chemin SVG reduit :
    //   M x y, L x y, H x, V y, Q cx cy x y, C c1x c1y c2x c2y x y, Z
    //   O cx cy r            cercle
    //   R x y l h r          rectangle aux coins arrondis
    //   A cx cy r debut fin  arc dans le sens des aiguilles (degres, 0 = droite, 90 = bas) ; a = sens inverse
    // Un trace qui commence par « ! » est rempli au lieu d'etre trace.
    public static class Pictos
    {
        static readonly Dictionary<string, string[]> Dessins = new Dictionary<string, string[]>
        {
            // ---- les douze familles de pieces
            { "boitier", new[] { "R6 2 12 20 2.5", "O12 7 1.6", "M9.5 13H14.5", "M9.5 16.5H14.5" } },
            { "alimentation", new[] { "R2.5 5.5 19 13 2.5", "M13 8L9.5 12.5H14.5L11 16.5" } },
            { "carte-mere", new[] { "R3 3 18 18 2.5", "R6.5 6.5 6 6 1", "M16 6.5V12.5", "M18.3 6.5V12.5", "M6.5 16H17.5", "M6.5 18.3H12.5" } },
            { "processeur", new[] { "R6 6 12 12 2", "R9.5 9.5 5 5 0.8", "M9 3V6", "M12 3V6", "M15 3V6", "M9 18V21", "M12 18V21", "M15 18V21", "M3 9H6", "M3 12H6", "M3 15H6", "M18 9H21", "M18 12H21", "M18 15H21" } },
            { "refroidissement", new[] { "O12 12 9", "O12 12 1.8", "M12 10.2Q11 6 14 4", "M13.8 12Q18 11 20 14", "M12 13.8Q13 18 10 20", "M10.2 12Q6 13 4 10" } },
            { "memoire", new[] { "R2 7.5 20 8.5 1.2", "R5 10 3 3.2 0.4", "R10.5 10 3 3.2 0.4", "R16 10 3 3.2 0.4", "M6 16V18.5", "M10 16V18.5", "M14 16V18.5", "M18 16V18.5" } },
            { "stockage", new[] { "R2 8.5 20 7 1.5", "R5 10.5 5.5 3 0.5", "M13.5 10.5V13.5", "M16 10.5V13.5", "!O19.3 12 1" } },
            { "carte-graphique", new[] { "M2.5 4V20", "R4.5 7 17.5 10 1.8", "O10 12 2.7", "O16.8 12 2.7", "M7 17V19.5H13V17" } },
            { "disque", new[] { "R4 3 16 18 2.5", "O12 10 4.5", "!O12 10 1", "M16 17.5L13 13.5", "!O7 18 0.9" } },
            { "ventilateurs", new[] { "R3 3 18 18 3.5", "O12 12 6.6", "O12 12 1.4", "M12 10.6Q11.3 8 13.3 6.3", "M13.4 12Q16 11.3 17.7 13.3", "M12 13.4Q12.7 16 10.7 17.7", "M10.6 12Q8 12.7 6.3 10.7" } },
            { "reseau", new[] { "M3.5 9.5A12 18 12 225 315", "M6.3 12.3A12 18 8 225 315", "M9.2 15.2A12 18 4 225 315", "!O12 18.5 1.3" } },
            { "ecran", new[] { "R2 4 20 13 2", "M12 17V20", "M8 20.5H16" } },

            // ---- outils et actions
            { "annuler", new[] { "M9 14L4 9L9 4", "M4 9H14A14 14.5 5.5 -90 90H11" } },
            { "retablir", new[] { "M15 14L20 9L15 4", "M20 9H10a10 14.5 5.5 -90 -270H13" } },
            { "eclatee", new[] { "R9 9 6 6 1.2", "M12 6V2.5", "M10 4.3L12 2.3L14 4.3", "M12 18V21.5", "M10 19.7L12 21.7L14 19.7", "M6 12H2.5", "M4.3 10L2.3 12L4.3 14", "M18 12H21.5", "M19.7 10L21.7 12L19.7 14" } },
            { "photo", new[] { "R2 7 20 13 2.5", "O12 13.5 3.6", "M8 7L9.5 4H14.5L16 7" } },
            { "bios", new[] { "R3 4 18 16 2.5", "M7 9L10 12L7 15", "M12 15H17" } },
            { "comparer", new[] { "M12 3V20.5", "M6 20.5H18", "M4.5 7H19.5", "M6 7L3.2 13.5H8.8Z", "M18 7L15.2 13.5H20.8Z" } },
            { "conseiller", new[] { "M9 18L8.2 13.6A12 9 6 130 410L15 18Z", "M9.5 21H14.5" } },
            { "loupe", new[] { "O10.5 10.5 6.5", "M15.5 15.5L21 21" } },
            { "oeil", new[] { "M2 12Q12 3 22 12Q12 21 2 12Z", "O12 12 3" } },
            { "calendrier", new[] { "R3 5 18 16 2.5", "M3 10H21", "M8 3V7", "M16 3V7", "!O8 14.5 1", "!O12 14.5 1", "!O16 14.5 1" } },
            { "liste", new[] { "R5 4 14 17.5 2.5", "R9 2.3 6 3.4 1", "M9 11H15", "M9 14.5H15", "M9 18H13" } },
            { "menu", new[] { "M4 7H20", "M4 12H20", "M4 17H20" } },
            { "allumer", new[] { "M12 3V12", "M16 6.1A12 13 8 -60 240" } },
            { "jouer", new[] { "M7.5 4.5L19.5 12L7.5 19.5Z" } },
            { "livre", new[] { "M12 6.5V20", "M12 6.5C10 5 6 4.5 3 5V18.5C6 18 10 18.5 12 20", "M12 6.5C14 5 18 4.5 21 5V18.5C18 18 14 18.5 12 20" } },
            { "trophee", new[] { "M7 4H17V9A12 9 5 0 180Z", "M7 6H4V8Q4 11 7.6 11", "M17 6H20V8Q20 11 16.4 11", "M12 14V20", "M8 20.5H16" } },
            { "reglages", new[] { "M4 7H13", "M19 7H20", "O16 7 2.2", "M4 12H5", "M11 12H20", "O8 12 2.2", "M4 17H11", "M17 17H20", "O14 17 2.2" } },
            { "fermer", new[] { "M6 6L18 18", "M18 6L6 18" } },
            { "valide", new[] { "M4.5 12.5L9.5 17.5L19.5 6.5" } },
            { "plus", new[] { "M12 5V19", "M5 12H19" } },
            { "moins", new[] { "M5 12H19" } },
            { "fleche-droite", new[] { "M5 12H19", "M13 6L19 12L13 18" } },
            { "fleche-gauche", new[] { "M19 12H5", "M11 6L5 12L11 18" } },
            { "chevron-bas", new[] { "M6 9L12 15L18 9" } },
            { "chevron-haut", new[] { "M6 15L12 9L18 15" } },
            { "chevron-droite", new[] { "M9 6L15 12L9 18" } },
            { "poignee", new[] { "!O9 6 1.7", "!O15 6 1.7", "!O9 12 1.7", "!O15 12 1.7", "!O9 18 1.7", "!O15 18 1.7" } },
            { "deplacer", new[] { "M12 3V21", "M3 12H21", "M9.4 5.6L12 3L14.6 5.6", "M9.4 18.4L12 21L14.6 18.4", "M5.6 9.4L3 12L5.6 14.6", "M18.4 9.4L21 12L18.4 14.6" } },
            { "panier", new[] { "M2 4H5L7.5 15H18.5L20.5 7H6", "O9 19 1.5", "O17 19 1.5" } },
            { "copier", new[] { "R8 8 12 13 2.2", "M16 5V5Q16 3 14 3H6Q4 3 4 5V14Q4 16 6 16" } },
            { "enregistrer", new[] { "M5 3H16L21 8V19Q21 21 19 21H5Q3 21 3 19V5Q3 3 5 3Z", "M7.5 3V8H15V3", "M7 21V13.5H17V21" } },
            { "lien", new[] { "M14 4H20V10", "M20 4L11 13", "M18 14V19Q18 20 17 20H5Q4 20 4 19V7Q4 6 5 6H10" } },
            { "accueil", new[] { "M3 11L12 3L21 11", "M5.5 9.5V20H18.5V9.5", "M10 20V14H14V20" } },
            { "ia", new[] { "M11 3Q11.8 9.2 18 11Q11.8 12.8 11 19Q10.2 12.8 4 11Q10.2 9.2 11 3Z", "M18.5 15.5Q18.9 18.1 21.5 18.5Q18.9 18.9 18.5 21.5Q18.1 18.9 15.5 18.5Q18.1 18.1 18.5 15.5Z" } },
            { "setup", new[] { "M2 14H22", "M4 14V21", "M20 14V21", "R7 3.5 10 7 1.2", "M12 10.5V14" } },
            { "manette", new[] { "M7 8H17Q21 8 21.5 13L22 17Q22 19 20 19Q18.5 19 17.5 17.5L16.5 16H7.5L6.5 17.5Q5.5 19 4 19Q2 19 2 17L2.5 13Q3 8 7 8Z", "M7.5 10.5V13.5", "M6 12H9", "!O15.5 11 1", "!O18 13 1" } },
            { "cadenas", new[] { "R5 11 14 10 2.2", "M8 11V8A12 8 4 180 360V11" } },
            { "info", new[] { "O12 12 9", "M12 11V17", "!O12 7.6 1.1" } },
            { "attention", new[] { "M12 3L22 20H2Z", "M12 9.5V14", "!O12 17 1.1" } },
            { "prix", new[] { "M3 12V4.5Q3 3 4.5 3H12L21 12L12 21Z", "!O7.5 7.5 1.3" } },
            { "tri", new[] { "M4 7H20", "M7 12H17", "M10 17H14" } },
            { "corbeille", new[] { "M4 7H20", "M9 7V4H15V7", "M6 7L7 21H17L18 7", "M10 11V17", "M14 11V17" } },
            { "profil", new[] { "O12 8 4", "M4 21Q4 14 12 14Q20 14 20 21" } },
            { "langue", new[] { "O12 12 9", "M3 12H21", "M12 3Q7 12 12 21", "M12 3Q17 12 12 21" } },
            { "son", new[] { "M4 9.5H7.5L12 5.5V18.5L7.5 14.5H4Z", "M14.8 9.2A12 12 4 -45 45", "M17.1 6.5A12 12 7.5 -47 47" } },
            { "image", new[] { "R3 4 18 16 2.5", "O8.5 9.5 1.6", "M3 17L9 12L13 15.5L16.5 12.5L21 16" } },
            { "horloge", new[] { "O12 12 9", "M12 7V12L15.5 14" } },
            { "thermometre", new[] { "M10 14.2V5A12 5 2 180 360V14.2A12 17.5 3.8 -59 239Z" } },
            { "eclair", new[] { "M13 2L4.5 13.5H11L10 22L19.5 9.5H13Z" } },
            { "systeme", new[] { "R3 4 18 16 2.5", "M3 9H21", "!O6.2 6.5 0.7", "!O8.8 6.5 0.7" } },
            { "telecharger", new[] { "M12 3V15", "M7 10.5L12 15.5L17 10.5", "M4 20H20" } },
            { "pause", new[] { "M8 5V19", "M16 5V19" } },
            { "cible", new[] { "O12 12 9", "O12 12 5", "!O12 12 1.4" } },
            { "graphique", new[] { "M4 20H20", "M7 20V13", "M12 20V5", "M17 20V10" } },
            { "couches", new[] { "M12 3L21 8L12 13L3 8Z", "M3 12.5L12 17.5L21 12.5", "M3 16.5L12 21.5L21 16.5" } },
            { "outil", new[] { "M14.5 6.5A16.5 7.5 4 150 30", "M13.3 9.7L4 19Q3 20.5 4.3 21.2Q5.3 21.8 6.2 20.8L15.5 11.5" } },

            // ---- peripheriques et mobilier
            { "clavier", new[] { "R2 6 20 12 2.5", "M6 10H6.4", "M10 10H10.4", "M14 10H14.4", "M18 10H18.4", "M8 14H16" } },
            { "souris", new[] { "R7 3 10 18 5", "M12 7V10.5" } },
            { "casque", new[] { "M4 13A12 13 8 180 360", "R2.5 13 4.2 7 1.6", "R17.3 13 4.2 7 1.6" } },
            { "micro", new[] { "R9 3 6 11 3", "M18.5 11A12 11 6.5 0 180", "M12 17.5V21", "M8.5 21H15.5" } },
            { "webcam", new[] { "O12 10 7", "O12 10 2.6", "M12 17V19.5", "M7 21Q12 18.5 17 21" } },
            { "enceintes", new[] { "R6 2.5 12 19 2.5", "O12 15 3.5", "O12 7.5 1.5" } },
            { "tapis", new[] { "R2 7 20 11 3", "R15 10 3.5 5 1.7" } },
            { "chaise", new[] { "R7.5 3 9 10 3", "M5.5 15.5H18.5", "M12 15.5V19", "M7 21.5L12 19L17 21.5" } },
            { "bureau", new[] { "M2 8H22", "M4 8V20", "M20 8V20", "M13 8V14H20" } },
            { "lumiere", new[] { "O12 12 4", "M12 2V4.5", "M12 19.5V22", "M2 12H4.5", "M19.5 12H22", "M5 5L6.8 6.8", "M17.2 17.2L19 19", "M5 19L6.8 17.2", "M17.2 6.8L19 5" } },
            { "plante", new[] { "M8 15H16L15 21H9Z", "M12 15V9", "M12 11Q7 11 6.5 5.5Q11.5 6 12 11", "M12 9Q16.5 9 17.5 4Q13 4.5 12 9" } },
            { "prise", new[] { "M9 3V8", "M15 3V8", "M6 8H18V12Q18 17 12 17Q6 17 6 12Z", "M12 17V21" } },
            { "piece", new[] { "M3 9.5L12 3L21 9.5", "M5 9V21H19V9", "M5 15H19" } },

            // ---- emblemes de profil
            { "fusee", new[] { "M12 2.5Q17 6.5 16 14H8Q7 6.5 12 2.5Z", "O12 8.5 1.7", "M8 11L5 15V17.5L8.5 15.5", "M16 11L19 15V17.5L15.5 15.5", "M10.5 17.5L12 21.5L13.5 17.5" } },
            { "robot", new[] { "R5 8 14 11 3", "!O9.5 13 1.3", "!O14.5 13 1.3", "M12 8V4.8", "!O12 3.7 1.3", "M9.5 16.5H14.5", "M3 12V15", "M21 12V15" } },
            { "flamme", new[] { "M12 2.5Q17.5 8 17.5 14.5A12 14.5 5.5 0 180Q6.5 10.5 9.5 8.5Q10 11.5 11.5 12Q10.5 7 12 2.5Z" } },
            { "couronne", new[] { "M3 8L7.5 12.5L12 5L16.5 12.5L21 8L19 19H5Z" } },
            { "chat", new[] { "M5 19Q3 12 4.5 4L9 8H15L19.5 4Q21 12 19 19Q12 22.5 5 19Z", "!O9 13 1.1", "!O15 13 1.1", "M11 16.5L12 17.5L13 16.5" } },
            { "coeur", new[] { "M12 20.5Q3 14 3 8.5Q3 4 7.5 4Q10.5 4 12 7Q13.5 4 16.5 4Q21 4 21 8.5Q21 14 12 20.5Z" } },
            { "diamant", new[] { "M6 3.5H18L22 9L12 21L2 9Z", "M2 9H22", "M9 3.5L8 9L12 21L16 9L15 3.5" } },
            { "etoile", new[] { "M12 2.5L14.8 8.9L21.7 9.6L16.5 14.2L18 21L12 17.5L6 21L7.5 14.2L2.3 9.6L9.2 8.9Z" } },

            // ---- pictogrammes V5 Edition Ultime
            { "thermique", new[] { "M6.8 14.3V5.5A8.5 5.5 1.7 180 360V14.3A8.5 17.2 3.3 -59 239Z", "!O8.5 17.2 1.3", "M15.2 6.5Q17.2 9 15.2 11.5Q13.2 14 15.2 16.5", "M19.2 6.5Q21.2 9 19.2 11.5Q17.2 14 19.2 16.5" } },
            { "overclock", new[] { "M6 19.5A12 13.5 8.5 135 405", "!O12 13.5 1.7", "M12 13.5L17.2 8.8", "M12 5V7.2", "M5.8 10.5L7.6 11.4", "M18.2 10.5L16.4 11.4", "M8.5 19.5H15.5" } },
            { "carriere", new[] { "R3 7.5 18 13 2.5", "M8.5 7.5V5.5Q8.5 4 10 4H14Q15.5 4 15.5 5.5V7.5", "M3 13H21", "R10.5 11.5 3 3 0.7" } },
            { "client", new[] { "O9 7.5 3.3", "M2.8 20Q2.8 14 9 14Q12.8 14 14 18.5", "M15.5 7H21.2", "M15.5 10.5H20", "M16 16.5L17.8 18.3L21.5 14.5" } },
            { "rgb", new[] { "O12 8.2 4.6", "O8.5 14.8 4.6", "O15.5 14.8 4.6", "!O12 12.6 1.1" } },
            { "academie", new[] { "M12 4.5L22 9.5L12 14.5L2 9.5Z", "M6 11.5V16.5Q12 20 18 16.5V11.5", "M20.5 10.5V16.5", "!O20.5 17.5 1.1" } },
            { "galerie", new[] { "R3 3 8.5 10 1.8", "R13.5 3 7.5 6.5 1.8", "R13.5 11.5 7.5 9.5 1.8", "R3 15 8.5 6 1.8" } },
            { "goulot", new[] { "M5.5 3.5H18.5", "M5.5 20.5H18.5", "M7 3.5Q7 10 10.5 12Q7 14 7 20.5", "M17 3.5Q17 10 13.5 12Q17 14 17 20.5", "!O12 12 1.2", "M10 7.5H14" } },
            { "reseau_vitesse", new[] { "M8 19V5", "M4.5 8.5L8 5L11.5 8.5", "M16 5V19", "M12.5 15.5L16 19L19.5 15.5", "!O4 19 1", "!O20 5 1" } },
            { "studio_crea", new[] { "R3 4.5 18 14 2.2", "M3 14.5H21", "M8 14.5V18.5", "M14 14.5V18.5", "M10 7.5L15 9.8L10 12.1Z", "M8.5 20.5H15.5" } },
            { "carbone", new[] { "M5.5 18.5C5.5 10 11 5 19.5 4.5C19 13 14 18.5 5.5 18.5Z", "M4.5 19.5L13.5 10.5", "M10 14H14" } },
            { "etoile_vide", new[] { "M12 2.5L14.8 8.9L21.7 9.6L16.5 14.2L18 21L12 17.5L6 21L7.5 14.2L2.3 9.6L9.2 8.9Z" } },
            { "etoile_pleine", new[] { "!M12 2.5L14.8 8.9L21.7 9.6L16.5 14.2L18 21L12 17.5L6 21L7.5 14.2L2.3 9.6L9.2 8.9Z" } },
            { "camera_angle", new[] { "M3.5 8V4.5Q3.5 3.5 4.5 3.5H8", "M16 3.5H19.5Q20.5 3.5 20.5 4.5V8", "M3.5 16V19.5Q3.5 20.5 4.5 20.5H8", "M16 20.5H19.5Q20.5 20.5 20.5 19.5V16", "O12 12 4.2", "!O12 12 1.3" } },
            { "eclair_oc", new[] { "M12 2.2L20.5 7V17L12 21.8L3.5 17V7Z", "M13 6.5L8.8 12.5H12.3L11 17.5L15.5 11.5H12Z" } },
            { "theme", new[] { "O12 12 8.5", "!M12 3.5A12 12 8.5 -90 90Z" } },
            { "wallpaper", new[] { "R2.5 3.5 19 13.5 2", "M3 14L8.5 9.5L12.5 13L16 10L21 14", "!O7.5 7.5 1.3", "M12 17V20", "M8 20.5H16" } },
            { "cpu_badge", new[] { "R5.5 5.5 13 13 2.2", "M12 8L16 12L12 16L8 12Z", "M9.5 2.5V5.5", "M14.5 2.5V5.5", "M9.5 18.5V21.5", "M14.5 18.5V21.5", "M2.5 9.5H5.5", "M2.5 14.5H5.5", "M18.5 9.5H21.5", "M18.5 14.5H21.5" } },
            { "gpu_badge", new[] { "R2.5 6 19 11 2", "O8.2 11.5 3", "!O8.2 11.5 1", "O15.8 11.5 3", "!O15.8 11.5 1", "M6 17V19.5H14V17", "M16.5 6V4H19.5V6" } },
            { "vitre", new[] { "R4 3 16 18 2", "M8 9L13 4", "M8 15L16 7", "M12 17L16 13" } },
            { "ventilo_courbe", new[] { "M3.5 19.5H20.5", "M3.5 4.5V19.5", "M5.5 17L12.5 13L19.5 6.5", "!O5.5 17 1.4", "!O12.5 13 1.4", "!O19.5 6.5 1.4" } },
            { "diplome", new[] { "O12 9 6", "!O12 9 2", "M8.5 14L7 21.5L12 18.8L17 21.5L15.5 14" } },
            { "stress", new[] { "M2.5 12H6.5L9 5.5L13 18.5L15.8 10L17.8 12H21.5" } },
            { "roi", new[] { "M3.5 19.5H20.5", "M4.5 16L9.5 11.5L13.5 14L19.5 6.5", "M15.5 6.5H19.5V10.5" } },
            { "filtres", new[] { "M3.5 5H20.5L14 12.5V19L10 17V12.5Z" } },
            { "inspecter", new[] { "O10.5 10.5 6.5", "M15.5 15.5L21 21", "M8 10.5H13", "M10.5 8V13" } },
            { "optimiser", new[] { "M4 20L14.5 9.5", "M16.5 4Q17 7 20 7.5Q17 8 16.5 11Q16 8 13 7.5Q16 7 16.5 4Z", "M7 4.5V7.5", "M5.5 6H8.5" } },
            { "silicium", new[] { "M12 2.5L21 8.5L12 14.5L3 8.5Z", "M3 12.5L12 18.5L21 12.5", "M3 16L12 21.5L21 16" } },
        };

        // Pictogramme de chaque famille de pieces.
        public static string De(Emplacement e)
        {
            switch (e)
            {
                case Emplacement.Boitier: return "boitier";
                case Emplacement.Alimentation: return "alimentation";
                case Emplacement.CarteMere: return "carte-mere";
                case Emplacement.Processeur: return "processeur";
                case Emplacement.Refroidissement: return "refroidissement";
                case Emplacement.Memoire: return "memoire";
                case Emplacement.Stockage: return "stockage";
                case Emplacement.CarteGraphique:
                case Emplacement.CarteGraphique2: return "carte-graphique";
                case Emplacement.StockageSecondaire: return "disque";
                case Emplacement.Ventilation: return "ventilateurs";
                case Emplacement.Reseau: return "reseau";
                case Emplacement.Ecran: return "ecran";
            }
            return "piece";
        }

        public static bool Existe(string nom) => nom != null && Dessins.ContainsKey(nom);

        public static IEnumerable<string> Noms => Dessins.Keys;

        // Emblemes proposes pour les profils de joueur.
        public static readonly string[] Emblemes = { "manette", "processeur", "eclair", "fusee", "robot", "casque", "flamme", "couronne", "chat", "coeur", "diamant", "etoile", "silicium", "academie", "rgb", "overclock" };

        // Un pictogramme de la taille voulue (en pixels), a la couleur donnee.
        public static VisualElement Creer(string nom, int taille, Color couleur)
        {
            var e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.width = e.style.height = taille;
            e.style.flexShrink = 0;
            e.userData = couleur;
            if (!Dessins.TryGetValue(nom ?? "", out var traces))
            {
                Debug.LogWarning("[PC Architecte] Pictogramme inconnu : « " + nom + " ».");
                return e;
            }
            e.generateVisualContent += ctx => Dessiner(ctx.painter2D, traces, taille, e.userData is Color c ? c : couleur);
            return e;
        }

        // Change la couleur d'un pictogramme deja cree (survol, etat actif).
        public static void Teinter(VisualElement picto, Color couleur)
        {
            if (picto == null) return;
            picto.userData = couleur;
            picto.MarkDirtyRepaint();
        }

        static void Dessiner(Painter2D trait, string[] traces, float taille, Color couleur)
        {
            float k = taille / 24f;
            trait.lineWidth = Mathf.Max(1.35f, 1.85f * k);
            trait.lineCap = LineCap.Round;
            trait.lineJoin = LineJoin.Round;
            trait.strokeColor = couleur;
            trait.fillColor = couleur;
            foreach (var trace in traces)
            {
                bool plein = trace.Length > 0 && trace[0] == '!';
                trait.BeginPath();
                Tracer(trait, plein ? trace.Substring(1) : trace, k);
                if (plein) trait.Fill(); else trait.Stroke();
            }
        }

        // Lit un trace et l'envoie au crayon.
        static void Tracer(Painter2D trait, string trace, float k)
        {
            int i = 0;
            Vector2 courant = Vector2.zero, depart = Vector2.zero;
            float Lire()
            {
                while (i < trace.Length && (trace[i] == ' ' || trace[i] == ',')) i++;
                int debut = i;
                if (i < trace.Length && (trace[i] == '-' || trace[i] == '+')) i++;
                while (i < trace.Length && (char.IsDigit(trace[i]) || trace[i] == '.')) i++;
                return float.Parse(trace.Substring(debut, i - debut), CultureInfo.InvariantCulture);
            }
            Vector2 Point() { float x = Lire(), y = Lire(); return new Vector2(x, y) * k; }

            while (i < trace.Length)
            {
                char c = trace[i++];
                switch (c)
                {
                    case ' ': break;
                    case 'M': courant = depart = Point(); trait.MoveTo(courant); break;
                    case 'L': courant = Point(); trait.LineTo(courant); break;
                    case 'H': courant = new Vector2(Lire() * k, courant.y); trait.LineTo(courant); break;
                    case 'V': courant = new Vector2(courant.x, Lire() * k); trait.LineTo(courant); break;
                    case 'Q': { var p = Point(); courant = Point(); trait.QuadraticCurveTo(p, courant); break; }
                    case 'C': { var p1 = Point(); var p2 = Point(); courant = Point(); trait.BezierCurveTo(p1, p2, courant); break; }
                    // Retour explicite au depart : ClosePath se trompe de point quand le trace commence par une courbe.
                    case 'Z': courant = depart; trait.LineTo(depart); break;
                    case 'O':
                    {
                        var centre = Point(); float r = Lire() * k;
                        trait.MoveTo(centre + new Vector2(r, 0));
                        trait.Arc(centre, r, 0f, 360f);
                        trait.ClosePath();
                        courant = centre + new Vector2(r, 0);
                        break;
                    }
                    case 'R':
                    {
                        float x = Lire() * k, y = Lire() * k, l = Lire() * k, h = Lire() * k, r = Mathf.Min(Lire() * k, Mathf.Min(l, h) * 0.5f);
                        if (r <= 0.01f)
                        {
                            trait.MoveTo(new Vector2(x, y)); trait.LineTo(new Vector2(x + l, y)); trait.LineTo(new Vector2(x + l, y + h)); trait.LineTo(new Vector2(x, y + h));
                        }
                        else
                        {
                            trait.MoveTo(new Vector2(x + r, y));
                            trait.LineTo(new Vector2(x + l - r, y));
                            trait.Arc(new Vector2(x + l - r, y + r), r, -90f, 0f);
                            trait.LineTo(new Vector2(x + l, y + h - r));
                            trait.Arc(new Vector2(x + l - r, y + h - r), r, 0f, 90f);
                            trait.LineTo(new Vector2(x + r, y + h));
                            trait.Arc(new Vector2(x + r, y + h - r), r, 90f, 180f);
                            trait.LineTo(new Vector2(x, y + r));
                            trait.Arc(new Vector2(x + r, y + r), r, 180f, 270f);
                        }
                        trait.ClosePath();
                        courant = new Vector2(x, y);
                        break;
                    }
                    case 'A':
                    case 'a':
                    {
                        var centre = Point(); float r = Lire() * k, debut = Lire(), fin = Lire();
                        trait.Arc(centre, r, debut, fin, c == 'A' ? ArcDirection.Clockwise : ArcDirection.CounterClockwise);
                        courant = centre + new Vector2(Mathf.Cos(fin * Mathf.Deg2Rad), Mathf.Sin(fin * Mathf.Deg2Rad)) * r;
                        break;
                    }
                }
            }
        }
    }
}
