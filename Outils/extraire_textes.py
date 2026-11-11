# Liste les textes francais du jeu qui passent par la traduction, pour tenir a jour TextesAnglais.cs.
#
# Usage :
#   python Outils/extraire_textes.py                 -> affiche les textes sans traduction anglaise
#   python Outils/extraire_textes.py --tous sortie   -> ecrit tous les textes, un par ligne, dans « sortie »
#
# Un texte est retenu s'il apparait comme chaine entre guillemets dans un script et qu'il ressemble
# a une phrase ou a un libelle (les identifiants, chemins et messages de journal sont ecartes).

import io
import os
import re
import sys

RACINE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Scripts")
IGNORES = ("TextesAnglais.cs",)

# Libelles d'un seul mot sans accent, qui sont pourtant des textes a traduire.
MOTS_SIMPLES = {"Menu", "Reprendre", "Retour", "Fermer", "Installer", "Retirer", "Comparer", "Budget", "Libre", "Aucun", "Prix", "Performance",
                "Diagnostic", "Marque", "Format", "Liaison", "Lecture", "Consommation", "Certification", "Puissance", "Bruit", "Barrettes", "Norme",
                "Longueur", "Ventilateurs", "Radiateur", "Hauteur", "Quitter", "Ouvrir", "Supprimer", "Enregistrer", "Suivant", "Comparaison", "Non",
                "Oui", "Petit", "Normal", "Grand", "Langue", "Affichage", "Son", "Bleu", "Vert", "Ambre", "Corail", "Blanc", "Abandonner", "Rejouer",
                "Socket", "Cache", "Watt", "Hertz", "Texture", "Jeton", "Veille", "Processeur", "Alimentation", "Stockage", "Chut", "Malin"}


def chaines(code):
    """Chaines ordinaires d'un fichier C# (ni commentaires, ni caracteres, ni chaines $"..." ou @"...")."""
    resultat, i, n = [], 0, len(code)
    while i < n:
        c = code[i]
        suivant = code[i + 1] if i + 1 < n else ""
        if c == "/" and suivant == "/":
            i = code.find("\n", i)
            i = n if i < 0 else i
        elif c == "/" and suivant == "*":
            i = code.find("*/", i) + 2
        elif c == "'":
            # Caractere : 'x' ou '\x'
            i += 4 if suivant == "\\" else 3
        elif c in "$@" and (suivant == '"' or (suivant in "$@" and code[i + 2:i + 3] == '"')):
            # Chaine interpolee ou verbatim : on la saute en tenant compte des accolades imbriquees.
            verbatim = "@" in code[i:i + 2]
            i = code.index('"', i) + 1
            profondeur = 0
            while i < n:
                if code[i] == "{":
                    profondeur += 1
                elif code[i] == "}":
                    profondeur = max(0, profondeur - 1)
                elif code[i] == "\\" and not verbatim:
                    i += 1
                elif code[i] == '"' and profondeur == 0:
                    break
                i += 1
            i += 1
        elif c == '"':
            j = i + 1
            morceaux = []
            while j < n and code[j] != '"':
                if code[j] == "\\":
                    morceaux.append({"n": "\n", "t": "\t"}.get(code[j + 1], code[j + 1]))
                    j += 2
                else:
                    morceaux.append(code[j])
                    j += 1
            resultat.append("".join(morceaux))
            i = j + 1
        else:
            i += 1
    return resultat


def est_texte(s):
    if len(s) < 2 or "[PC Architecte]" in s or s.startswith(("Assets/", "Modeles/", "_", "#", "unity-")):
        return False
    if not re.search(r"[A-Za-zÀ-ÿ]", s):
        return False
    # Identifiants : minuscules, chiffres et tirets seulement (« boitier-moyen », « fr »).
    if re.fullmatch(r"[a-z0-9\-]+", s):
        return False
    # Noms techniques sans espace ni accent (« Rotor_ », « Dalle », « LueurAccent »).
    if re.fullmatch(r"[A-Za-z0-9_.:/\\,]+", s) and s not in MOTS_SIMPLES:
        return False
    return True


def textes():
    trouves = {}
    for nom in sorted(os.listdir(RACINE)):
        if not nom.endswith(".cs") or nom in IGNORES:
            continue
        for s in chaines(io.open(os.path.join(RACINE, nom), encoding="utf-8").read()):
            if est_texte(s):
                trouves.setdefault(s, nom)
    return trouves


def traduits():
    contenu = io.open(os.path.join(RACINE, "TextesAnglais.cs"), encoding="utf-8").read()
    return set(chaines(contenu))


if __name__ == "__main__":
    tous = textes()
    if len(sys.argv) >= 3 and sys.argv[1] == "--tous":
        io.open(sys.argv[2], "w", encoding="utf-8", newline="\n").write("\n".join(sorted(tous, key=str.lower)) + "\n")
        print(f"{len(tous)} textes")
    else:
        deja = traduits()
        manquants = [t for t in tous if t not in deja]
        for t in manquants:
            print(f"{tous[t]}: {t}")
        print(f"{len(tous)} textes, {len(manquants)} sans traduction")
