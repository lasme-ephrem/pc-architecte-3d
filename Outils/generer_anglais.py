# Fabrique Assets/Scripts/TextesAnglais.cs a partir d'une liste de textes francais et de leurs traductions.
#
# Usage : python Outils/generer_anglais.py textes.txt en1.txt en2.txt ...
#   textes.txt : un texte francais par ligne (sortie de extraire_textes.py --tous)
#   enN.txt    : « numero de ligne <tabulation> traduction », pour les lignes a traduire
#
# Les lignes sans traduction restent en francais dans le jeu (noms de produits, valeurs techniques).

import io
import os
import sys

MOTS = [  # remplaces un a un dans les noms de pieces composes (capacites, unites)
    (" Go", " GB"), (" To", " TB"), ("SSD NVMe", "NVMe SSD"), ("Alimentation", "Power supply"),
    ("Watercooling tout-en-un", "All-in-one liquid cooler"),
]


# Libelles d'un seul mot, que l'extraction prend pour des identifiants : on les donne ici.
EXTRAS = {
    "Refroidissement": "Cooling", "Micrologiciel": "Firmware", "Watercooling": "Liquid cooling", "Ventirad": "Air cooler",
    "Caloduc": "Heat pipe", "Diagonale": "Diagonal", "Comprendre": "Understand", "Belle": "High",
}


def echapper(s):
    return s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n")


def principal():
    francais = io.open(sys.argv[1], encoding="utf-8").read().split("\n")
    paires = dict(EXTRAS)
    for chemin in sys.argv[2:]:
        for ligne in io.open(chemin, encoding="utf-8").read().split("\n"):
            if "\t" not in ligne:
                continue
            numero, anglais = ligne.split("\t", 1)
            cle = francais[int(numero) - 1]
            # Une traduction doit garder les memes emplacements {0}, {1}... que l'original.
            for i in range(6):
                marque = "{%d}" % i
                if (marque in cle) != (marque in anglais):
                    raise SystemExit(f"ligne {numero} : emplacement {marque} different\n  {cle}\n  {anglais}")
            if cle != anglais:
                paires[cle] = anglais

    sortie = ["using System.Collections.Generic;", "", "namespace PCArchitecte", "{",
              "    // Traductions anglaises : cle = texte francais du code.",
              "    // Fichier fabrique par Outils/generer_anglais.py ; pour le completer, voir Outils/extraire_textes.py.",
              "    public static class TextesAnglais", "    {",
              "        public static readonly Dictionary<string, string> Table = new Dictionary<string, string>", "        {"]
    for cle in sorted(paires, key=str.lower):
        sortie.append(f'            {{ "{echapper(cle)}", "{echapper(paires[cle])}" }},')
    sortie += ["        };", "",
               "        // Mots remplaces un a un dans les noms de pieces qui n'ont pas de traduction exacte.",
               "        public static readonly List<KeyValuePair<string, string>> Mots = new List<KeyValuePair<string, string>>", "        {"]
    for fr, en in MOTS:
        sortie.append(f'            new KeyValuePair<string, string>("{echapper(fr)}", "{echapper(en)}"),')
    sortie += ["        };", "    }", "}", ""]
    cible = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Scripts", "TextesAnglais.cs")
    io.open(cible, "w", encoding="utf-8", newline="\n").write("\n".join(sortie))
    print(f"{len(paires)} traductions ecrites")


principal()
