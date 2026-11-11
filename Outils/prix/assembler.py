# Assemble les releves de prix (Outils/prix/releves/*.tsv) en trois fichiers lus par le jeu :
#   Assets/Resources/Donnees/references.txt  pieces du PC (catalogue)
#   Assets/Resources/Donnees/setup.txt       peripheriques, mobilier, accessoires (mode « Mon setup »)
#   Assets/Resources/Donnees/machines.txt    machines et informations pour le volet IA
#
# Lancement, depuis la racine du projet :   python Outils/prix/assembler.py
#
# Chaque releve est un tableau a tabulations de dix colonnes :
#   id  marque  produit  reference  prix  date  marchand  url  fiabilite  specs
# (voir Outils/prix/CONSIGNES.md). Pour mettre les prix a jour : refaire les releves, relancer ce script.
import glob
import io
import os
import sys

RACINE = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RELEVES = os.path.join(RACINE, "Outils", "prix", "releves")
SORTIE = os.path.join(RACINE, "Assets", "Resources", "Donnees")
COLONNES = ["id", "marque", "produit", "reference", "prix", "date", "marchand", "url", "fiabilite", "specs"]

PIECES = ("boitier-", "alim-", "cm-", "cpu-", "refroid-", "ram-", "ssd-", "gpu-", "hdd-", "ventilos-", "wifi-", "reseau-", "ecran-")
SETUP = ("clavier-", "souris-", "casque-", "micro-", "webcam-", "enceintes-", "tapis-", "manette-", "bureau-", "chaise-",
         "bras-", "lumiere-", "accessoire-", "deco-", "systeme-")
# Materiel de station de travail : sert de reference dans le volet IA, pas de piece a monter.
STATION = ("cpu-9970x", "cm-trx50", "ram-trx50-128")


def lire():
    lignes = []
    for chemin in sorted(glob.glob(os.path.join(RELEVES, "*.tsv"))):
        with io.open(chemin, encoding="utf-8") as f:
            for n, brute in enumerate(f.read().replace("\r", "").split("\n")):
                if not brute.strip() or brute.startswith("id\t"):
                    continue
                cases = [c.strip() for c in brute.split("\t")]
                while len(cases) < len(COLONNES):
                    cases.append("")
                if len(cases) > len(COLONNES):
                    sys.exit("%s ligne %d : %d colonnes au lieu de %d" % (chemin, n + 1, len(cases), len(COLONNES)))
                try:
                    float(cases[4])
                except ValueError:
                    sys.exit("%s ligne %d : prix illisible « %s »" % (chemin, n + 1, cases[4]))
                lignes.append(cases)
    vus = set()
    for cases in lignes:
        if cases[0] in vus:
            sys.exit("identifiant en double : " + cases[0])
        vus.add(cases[0])
    return lignes


def ecrire(nom, lignes):
    os.makedirs(SORTIE, exist_ok=True)
    with io.open(os.path.join(SORTIE, nom), "w", encoding="utf-8", newline="\n") as f:
        f.write("\t".join(COLONNES) + "\n")
        for cases in lignes:
            f.write("\t".join(cases) + "\n")
    print("%-16s %d lignes" % (nom, len(lignes)))


def principal():
    lignes = lire()
    pieces = [c for c in lignes if c[0].startswith(PIECES) and c[0] not in STATION]
    setup = [c for c in lignes if c[0].startswith(SETUP)]
    machines = [c for c in lignes if c[0].startswith(("machine-", "info-")) or c[0] in STATION]
    reste = [c[0] for c in lignes if c not in pieces and c not in setup and c not in machines]
    if reste:
        sys.exit("lignes sans famille : " + ", ".join(reste))
    ecrire("references.txt", pieces)
    ecrire("setup.txt", setup)
    ecrire("machines.txt", machines)
    for etat in ("releve", "ancien", "estime"):
        print("  %-7s %d" % (etat, sum(1 for c in lignes if c[8] == etat)))


principal()
