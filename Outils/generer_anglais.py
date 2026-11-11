# Fabrique Assets/Scripts/TextesAnglais.cs a partir de Outils/traductions/anglais.tsv.
#
# Usage : python Outils/generer_anglais.py
#
# anglais.tsv contient une traduction par ligne : « texte francais <tabulation> texte anglais ».
# Pour savoir ce qui manque apres avoir ajoute des textes au jeu : python Outils/extraire_textes.py
# Les textes sans traduction restent en francais dans le jeu (noms de produits, valeurs techniques).

import io
import os

ICI = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(ICI, "traductions", "anglais.tsv")
CIBLE = os.path.join(ICI, "..", "Assets", "Scripts", "TextesAnglais.cs")

MOTS = [  # remplaces un a un dans les noms de pieces composes (capacites, unites)
    (" Go", " GB"), (" To", " TB"), ("SSD NVMe", "NVMe SSD"), ("Alimentation", "Power supply"),
    ("Watercooling tout-en-un", "All-in-one liquid cooler"),
]


def echapper(s):
    return s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n")


def principal():
    paires = {}
    for numero, ligne in enumerate(io.open(SOURCE, encoding="utf-8").read().split("\n"), 1):
        if "\t" not in ligne:
            continue
        cle, anglais = ligne.split("\t", 1)
        # Une traduction doit garder les memes emplacements {0}, {1}... que l'original.
        for i in range(6):
            marque = "{%d}" % i
            if (marque in cle) != (marque in anglais):
                raise SystemExit(f"anglais.tsv ligne {numero} : emplacement {marque} different\n  {cle}\n  {anglais}")
        if cle in paires and paires[cle] != anglais:
            raise SystemExit(f"anglais.tsv ligne {numero} : « {cle} » a deux traductions differentes")
        paires[cle] = anglais

    sortie = ["using System.Collections.Generic;", "", "namespace PCArchitecte", "{",
              "    // Traductions anglaises : cle = texte francais du code.",
              "    // Fichier fabrique par Outils/generer_anglais.py a partir de Outils/traductions/anglais.tsv : ne pas le modifier a la main.",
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
    io.open(CIBLE, "w", encoding="utf-8", newline="\n").write("\n".join(sortie))
    print(f"{len(paires)} traductions ecrites")


principal()
