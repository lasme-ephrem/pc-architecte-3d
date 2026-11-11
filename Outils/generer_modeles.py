# Fabrique les modeles 3D des pieces du catalogue et les exporte en FBX pour Unity.
#
# Lancement (sans fenetre) :
#   blender --factory-startup --disable-autoexec -b --python Outils/generer_modeles.py -- Assets/Resources/Modeles
#
# Toutes les coordonnees sont ecrites dans le repere de la scene Unity
# (1 unite = 10 cm, X vers l'avant du PC, Y vers le haut, Z vers la carte mere),
# chaque piece etant modelisee directement a sa place dans le boitier.
# La conversion vers Blender est faite par vb() ; elle a ete mesuree sur un cube d'essai :
# un point Blender (x, y, z) arrive dans Unity en (-x, z, -y).
#
# Les materiaux ne portent qu'un nom de role ("Coque", "Metal", "Lueur"...) :
# c'est Unity (ModelesPieces.cs) qui leur donne les couleurs de la palette.
# Le tableau CATALOGUE en bas doit suivre les pieces de Catalogue.cs.

import bpy
import bmesh
import math
import os
import sys
from mathutils import Matrix, Vector

LARGEUR, PROFONDEUR, SOL = 4.6, 2.0, 0.1
HAUT_CARTE, CENTRE_CARTE_X, FACE_CARTE = 4.1, -0.85, 0.90
SOCKET = (CENTRE_CARTE_X - 0.25, HAUT_CARTE - 0.95)
FENTES_MEMOIRE = (0.55, 0.67, 0.79, 0.91)

AXES = {
    "x": Matrix.Rotation(math.pi / 2, 4, "Y"),
    "y": Matrix.Identity(4),
    "z": Matrix.Rotation(math.pi / 2, 4, "X"),
}


def vb(p):
    """Point du repere Unity vers le repere Blender."""
    return Vector((-p[0], -p[2], p[1]))


def sur_carte(dx, dy, z):
    return (CENTRE_CARTE_X + dx, HAUT_CARTE + dy, z)


class Modele:
    def __init__(self, nom):
        self.nom = nom
        self.bm = bmesh.new()
        self.materiaux = []
        # Repere des faces deja habillees. On ne peut pas se fier a leur ordre :
        # apres un biseau, Blender range les nouvelles faces dans les places liberees.
        self.fait = self.bm.faces.layers.int.new("fait")

    def _mat(self, nom):
        if nom not in self.materiaux:
            self.materiaux.append(nom)
        return self.materiaux.index(nom)

    def _marquer(self, materiau, lisse=None):
        """Donne leur materiau aux faces creees apres le dernier appel."""
        indice = self._mat(materiau)
        for f in self.bm.faces:
            if f[self.fait]:
                continue
            f[self.fait] = 1
            f.material_index = indice
            if lisse is not None:
                f.smooth = lisse(f)

    def boite(self, centre, taille, materiau, biseau=0.015, matrice=None):
        m = matrice if matrice is not None else (
            Matrix.Translation(vb(centre)) @ Matrix.Diagonal((taille[0], taille[2], taille[1], 1)))
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)
        if biseau > 0 and matrice is None:
            b = min(biseau, 0.3 * min(taille))
            aretes = list({a for s in r["verts"] for a in s.link_edges})
            bmesh.ops.bevel(self.bm, geom=aretes, offset=b, segments=1, affect="EDGES", clamp_overlap=True)
        self._marquer(materiau, lambda f: False)

    def cylindre(self, centre, rayon, longueur, axe, materiau, segments=28, matrice=None):
        m = matrice if matrice is not None else Matrix.Translation(vb(centre)) @ AXES[axe]
        bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=segments,
                              radius1=rayon, radius2=rayon, depth=longueur, matrix=m)
        self._marquer(materiau, lambda f: len(f.verts) == 4)

    def sphere(self, centre, rayon, materiau):
        bmesh.ops.create_uvsphere(self.bm, u_segments=16, v_segments=10, radius=rayon,
                                  matrix=Matrix.Translation(vb(centre)))
        self._marquer(materiau, lambda f: True)

    def tube(self, a, b, rayon, materiau, segments=14):
        va, vbb = vb(a), vb(b)
        direction = vbb - va
        if direction.length < 1e-5:
            return
        rot = Vector((0, 0, 1)).rotation_difference(direction.normalized()).to_matrix().to_4x4()
        self.cylindre(None, rayon, direction.length, None, materiau, segments,
                      matrice=Matrix.Translation((va + vbb) / 2) @ rot)

    def tuyau(self, points, rayon, materiau):
        """Tube souple : segments relies par des rotules."""
        for i in range(len(points) - 1):
            self.tube(points[i], points[i + 1], rayon, materiau)
            if i > 0:
                self.sphere(points[i], rayon, materiau)

    def anneau(self, centre, r_ext, r_int, epaisseur, axe, materiau, segments=36):
        m = Matrix.Translation(vb(centre)) @ AXES[axe]
        h = epaisseur / 2
        couronnes = []
        for i in range(segments):
            a = 2 * math.pi * i / segments
            c, s = math.cos(a), math.sin(a)
            couronnes.append([self.bm.verts.new(m @ Vector((r * c, r * s, z)))
                              for r, z in ((r_ext, h), (r_ext, -h), (r_int, -h), (r_int, h))])
        for i in range(segments):
            p, q = couronnes[i], couronnes[(i + 1) % segments]
            for k in range(4):
                n = (k + 1) % 4
                f = self.bm.faces.new((p[k], p[n], q[n], q[k]))
                f.smooth = k in (0, 2)
        self._marquer(materiau)

    def ventilateur(self, centre, rayon, axe, epaisseur, pales=9, cadre="Sombre", moyeu="Sombre", lueur=None):
        self.anneau(centre, rayon, rayon * 0.9, epaisseur, axe, cadre)
        self.cylindre(centre, rayon * 0.3, epaisseur * 0.8, axe, moyeu)
        base = Matrix.Translation(vb(centre)) @ AXES[axe]
        for k in range(pales):
            m = (base @ Matrix.Rotation(2 * math.pi * k / pales, 4, "Z")
                 @ Matrix.Translation((rayon * 0.58, 0, 0))
                 @ Matrix.Rotation(math.radians(30), 4, "X")
                 @ Matrix.Diagonal((rayon * 0.62, rayon * 0.36, 0.012, 1)))
            self.boite(None, None, "Pale", matrice=m)
        if lueur:
            decalage = {"x": (-1, 0, 0), "y": (0, -1, 0), "z": (0, 0, -1)}[axe]
            c = tuple(centre[i] + decalage[i] * epaisseur * 0.42 for i in range(3))
            self.cylindre(c, rayon * 0.2, 0.02, axe, lueur)

    def ailettes(self, centre, taille, axe, nombre, materiau):
        """Empile 'nombre' plaques fines le long de l'axe, avec autant de vide que de matiere."""
        i = "xyz".index(axe)
        pas = taille[i] / (2 * nombre - 1)
        for k in range(nombre):
            c = list(centre)
            c[i] = centre[i] - taille[i] / 2 + pas * (2 * k + 0.5)
            t = list(taille)
            t[i] = pas
            self.boite(tuple(c), tuple(t), materiau, biseau=0)

    def exporter(self, dossier):
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))
        maillage = bpy.data.meshes.new(self.nom)
        self.bm.to_mesh(maillage)
        self.bm.free()
        for nom in self.materiaux:
            maillage.materials.append(bpy.data.materials.get(nom) or bpy.data.materials.new(nom))
        maillage.set_sharp_from_angle(angle=math.radians(40))
        objet = bpy.data.objects.new(self.nom, maillage)
        bpy.context.scene.collection.objects.link(objet)
        for o in bpy.context.scene.objects:
            o.select_set(o is objet)
        bpy.context.view_layer.objects.active = objet
        bpy.ops.export_scene.fbx(filepath=os.path.join(dossier, self.nom + ".fbx"), use_selection=True,
                                 apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                                 bake_space_transform=True, mesh_smooth_type="OFF", add_leaf_bones=False,
                                 bake_anim=False)
        faces = len(maillage.polygons)
        bpy.data.objects.remove(objet)
        bpy.data.meshes.remove(maillage)
        return faces


# ---------------------------------------------------------------- pieces

def boitier(m, hauteur):
    h, e = hauteur, 0.08
    milieu = SOL + h / 2
    m.boite((0, milieu, 1.0), (LARGEUR, h, e), "Interieur")
    m.boite((0, SOL, 0), (LARGEUR, e, PROFONDEUR), "Coque", 0.03)
    m.boite((0, SOL + h, 0), (LARGEUR, e, PROFONDEUR), "Coque", 0.03)
    m.boite((-LARGEUR / 2, milieu, 0), (e, h, PROFONDEUR), "Coque", 0.03)
    m.boite((LARGEUR / 2, milieu, 0), (e, h, PROFONDEUR), "Coque", 0.03)
    # Cadre de l'ouverture (la ou se fixe la vitre laterale)
    m.boite((0, SOL + 0.07, -0.96), (LARGEUR, 0.14, 0.08), "Coque")
    m.boite((0, SOL + h - 0.07, -0.96), (LARGEUR, 0.14, 0.08), "Coque")
    # Grille d'aeration du dessus
    for i in range(7):
        m.boite((-1.5 + i * 0.5, SOL + h + 0.045, 0), (0.34, 0.012, 1.4), "Noir", 0)
    # Facade grillagee et son lisere lumineux
    for i in range(8):
        m.boite((LARGEUR / 2 + 0.045, milieu, -0.7 + i * 0.2), (0.012, h * 0.86, 0.11), "Noir", 0)
    m.boite((LARGEUR / 2 + 0.02, milieu, -0.98), (0.1, h * 0.9, 0.04), "LueurAccent", 0)
    # Arriere : decoupe des connecteurs et caches des cartes d'extension
    m.boite((-LARGEUR / 2 - 0.045, HAUT_CARTE - 0.75, 0.6), (0.012, 1.3, 0.42), "Noir", 0)
    for i in range(7):
        m.boite((-LARGEUR / 2 - 0.045, 2.5 - i * 0.2, 0.25), (0.012, 0.15, 1.2), "Metal", 0)
    # Passe-cables du plateau
    for y in (1.5, 2.5, 3.5):
        m.boite((0.68, y, 0.955), (0.2, 0.7, 0.02), "Noir", 0.008)
    # Ventilateurs : l'air frais entre par l'avant, l'air chaud sort par l'arriere
    for i in range(3 if h > 4.5 else 2):
        m.ventilateur((LARGEUR / 2 - 0.18, SOL + 0.9 + i * 1.3, 0), 0.58, "x", 0.25, lueur="LueurAccent")
    m.ventilateur((-LARGEUR / 2 + 0.18, HAUT_CARTE - 0.75, -0.15), 0.55, "x", 0.25)
    for x in (-1.9, 1.9):
        for z in (-0.75, 0.75):
            m.cylindre((x, 0.03, z), 0.2, 0.06, "y", "Noir")


def alimentation(m, puissance):
    c = (-1.45, SOL + 0.04 + 0.4, 0.2)
    m.boite(c, (1.5, 0.8, 1.4), "Sombre", 0.035)
    avant = c[2] - 0.7
    m.cylindre((c[0], c[1] - 0.04, avant - 0.005), 0.34, 0.012, "z", "Noir")
    m.ventilateur((c[0], c[1] - 0.04, avant - 0.03), 0.33, "z", 0.04, pales=7)
    # Etiquette : sa longueur rappelle la puissance
    longueur = 0.5 + 0.8 * min(1.0, max(0.0, (puissance - 600) / 600))
    m.boite((c[0], c[1] + 0.33, avant - 0.008), (longueur, 0.07, 0.012), "LueurOr", 0)
    # Prises des cables modulaires
    for ligne in range(2):
        for colonne in range(4):
            m.boite((c[0] + 0.755, c[1] - 0.15 + ligne * 0.3, c[2] - 0.45 + colonne * 0.3), (0.012, 0.16, 0.2), "Noir", 0)
    # Prise secteur et interrupteur, a l'arriere du PC
    m.boite((c[0] - 0.755, c[1] - 0.1, c[2] + 0.3), (0.012, 0.3, 0.4), "Noir", 0)
    m.boite((c[0] - 0.755, c[1] + 0.2, c[2] + 0.3), (0.012, 0.12, 0.2), "LueurOr", 0)


def carte_mere(m, atx):
    haut = 3.05 if atx else 2.44
    z = FACE_CARTE
    m.boite(sur_carte(0, -haut / 2, 0.93), (2.44, haut, 0.06), "Circuit", 0.01)

    # Socket : embase, contacts dores, cadre de retenue
    sx, sy = -0.25, -0.95
    m.boite(sur_carte(sx, sy, z - 0.025), (0.56, 0.56, 0.05), "Sombre", 0.008)
    m.boite(sur_carte(sx, sy, z - 0.052), (0.4, 0.4, 0.006), "Or", 0)
    for dx, dy, tx, ty in ((0, 0.33, 0.72, 0.07), (0, -0.33, 0.72, 0.07), (0.33, 0, 0.07, 0.6), (-0.33, 0, 0.07, 0.6)):
        m.boite(sur_carte(sx + dx, sy + dy, z - 0.035), (tx, ty, 0.07), "Metal", 0.01)

    # Fentes memoire et leurs clips
    for dx in FENTES_MEMOIRE:
        m.boite(sur_carte(dx, -0.95, z - 0.04), (0.07, 1.42, 0.08), "Sombre", 0.008)
        m.boite(sur_carte(dx, -0.95 + 0.74, z - 0.06), (0.08, 0.07, 0.12), "Pale", 0.008)
        m.boite(sur_carte(dx, -0.95 - 0.74, z - 0.06), (0.08, 0.07, 0.12), "Pale", 0.008)

    # Etage d'alimentation du processeur : dissipateurs a ailettes, bobines, condensateurs
    m.boite(sur_carte(-0.78, -0.9, z - 0.03), (0.3, 1.1, 0.06), "Metal", 0.008)
    m.ailettes(sur_carte(-0.78, -0.9, z - 0.16), (0.3, 1.1, 0.2), "y", 10, "Metal")
    m.boite(sur_carte(-0.25, -0.26, z - 0.03), (0.9, 0.26, 0.06), "Metal", 0.008)
    m.ailettes(sur_carte(-0.25, -0.26, z - 0.16), (0.9, 0.26, 0.2), "x", 9, "Metal")
    for i in range(7):
        m.boite(sur_carte(-0.55 + i * 0.1, -0.5, z - 0.04), (0.08, 0.08, 0.08), "Sombre", 0.012)
    for i in range(5):
        m.cylindre(sur_carte(-0.5 + i * 0.12, -1.4, z - 0.04), 0.03, 0.08, "z", "Metal", 12)

    # Connecteurs arriere et leur capot
    m.boite(sur_carte(-1.08, -0.75, z - 0.2), (0.24, 1.3, 0.4), "Sombre", 0.02)
    m.boite(sur_carte(-1.08, -0.75, z - 0.41), (0.2, 1.1, 0.02), "LueurAccent", 0)
    # Prises d'alimentation : 8 broches (processeur) et 24 broches (carte)
    m.boite(sur_carte(-0.75, -0.07, z - 0.07), (0.3, 0.1, 0.14), "Noir", 0.008)
    m.boite(sur_carte(1.14, -1.0, z - 0.07), (0.1, 0.55, 0.14), "Noir", 0.008)

    # Emplacement M.2 et ports d'extension
    m.boite(sur_carte(-0.25, -1.55, z - 0.015), (0.9, 0.26, 0.03), "Sombre", 0.006)
    m.boite(sur_carte(-0.66, -1.55, z - 0.035), (0.06, 0.24, 0.07), "Noir", 0.006)
    m.boite(sur_carte(-0.35, -1.85, z - 0.055), (1.1, 0.09, 0.11), "Metal", 0.01)
    m.boite(sur_carte(0.23, -1.85, z - 0.07), (0.06, 0.1, 0.14), "Pale", 0.008)

    # Chipset, pile, ports SATA
    m.boite(sur_carte(0.5, -2.12, z - 0.05), (0.55, 0.4, 0.1), "Metal", 0.02)
    m.boite(sur_carte(0.5, -2.02, z - 0.102), (0.4, 0.03, 0.006), "LueurAccent", 0)
    m.cylindre(sur_carte(0.02, -2.2, z - 0.015), 0.1, 0.03, "z", "Metal", 20)
    m.boite(sur_carte(1.13, -2.1, z - 0.06), (0.12, 0.45, 0.12), "Noir", 0.008)
    if atx:
        m.boite(sur_carte(-0.75, -2.3, z - 0.04), (0.3, 0.07, 0.08), "Sombre", 0.008)
        m.boite(sur_carte(-0.35, -2.6, z - 0.04), (1.1, 0.08, 0.08), "Sombre", 0.008)
        m.boite(sur_carte(-0.2, -2.9, z - 0.03), (1.6, 0.06, 0.06), "Noir", 0.006)


def processeur(m, intel):
    x, y = SOCKET
    m.boite((x, y, 0.838), (0.46, 0.46, 0.022), "Circuit", 0.004)
    if intel:
        m.boite((x, y, 0.805), (0.34, 0.42, 0.05), "Teinte", 0.012)
        m.boite((x, y, 0.815), (0.42, 0.2, 0.03), "Teinte", 0.008)
    else:
        # Capot AMD : une croix aux bras larges, encoches aux quatre coins
        m.boite((x, y, 0.805), (0.42, 0.3, 0.05), "Teinte", 0.012)
        m.boite((x, y, 0.805), (0.3, 0.42, 0.05), "Teinte", 0.012)
    m.boite((x - 0.2, y - 0.2, 0.826), (0.045, 0.045, 0.004), "Or", 0)


def _tour(m, x, y, largeur):
    zc = FACE_CARTE - 0.85
    m.ailettes((x, y, zc), (largeur, 1.25, 1.35), "z", 22, "Metal")
    m.boite((x, y, zc - 0.69), (largeur + 0.02, 1.27, 0.03), "Sombre", 0.008)
    m.boite((x, y, zc - 0.708), (largeur * 0.5, 0.5, 0.006), "LueurAccent", 0)
    for dy in (-0.42, -0.14, 0.14, 0.42):
        m.cylindre((x, y + dy, FACE_CARTE - 0.47), 0.03, 0.75, "z", "Or", 10)


def _ventilateur_carre(m, centre, rayon, axe, epaisseur):
    """Ventilateur dans son cadre a quatre montants."""
    m.ventilateur(centre, rayon, axe, epaisseur)
    autres = [i for i in range(3) if i != "xyz".index(axe)]
    for sa in (-1, 1):
        for sb in (-1, 1):
            c = list(centre)
            c[autres[0]] += sa * rayon * 0.93
            c[autres[1]] += sb * rayon * 0.93
            t = [rayon * 0.2] * 3
            t[("xyz").index(axe)] = epaisseur
            m.boite(tuple(c), tuple(t), "Sombre", 0.01)


def refroidissement(m, sorte, hauteur_boitier=4.7):
    x, y = SOCKET
    if sorte == "aio":
        pompe = (x, y, FACE_CARTE - 0.32)
        m.boite((x, y, FACE_CARTE - 0.12), (0.5, 0.5, 0.06), "Or", 0.01)
        m.cylindre(pompe, 0.31, 0.36, "z", "Sombre")
        m.anneau((x, y, pompe[2] - 0.185), 0.26, 0.19, 0.02, "z", "LueurAccent")
        m.cylindre((x, y, pompe[2] - 0.185), 0.19, 0.012, "z", "Noir")
        ry = SOL + hauteur_boitier - 0.22
        rx = 0.2
        m.ailettes((rx, ry, 0), (3.3, 0.24, 1.16), "x", 46, "Noir")
        for cote in (-1, 1):
            m.boite((rx + cote * 1.74, ry, 0), (0.16, 0.26, 1.2), "Sombre", 0.02)
        for bord in (-0.59, 0.59):
            m.boite((rx, ry, bord), (3.32, 0.26, 0.03), "Sombre", 0.008)
        for i in (-1, 0, 1):
            _ventilateur_carre(m, (rx + i * 1.14, ry - 0.27, 0), 0.55, "y", 0.25)
        # Deux tuyaux : le liquide chaud monte au radiateur, le liquide refroidi redescend
        for d in (0.0, 0.14):
            m.cylindre((x + 0.24, y + 0.1 - d, pompe[2]), 0.06, 0.14, "x", "Metal", 12)
            m.tuyau([(x + 0.3, y + 0.1 - d, pompe[2]),
                     (x + 0.75 + d, y + 0.3, pompe[2] - 0.25),
                     (x + 0.6 + d, ry - 0.75, 0.25),
                     (rx - 1.74, ry - 0.35, 0.3 - d * 2),
                     (rx - 1.74, ry - 0.13, 0.3 - d * 2)], 0.055, "Noir")
        return

    m.boite((x, y, FACE_CARTE - 0.14), (0.5, 0.5, 0.1), "Or", 0.012)
    zc = FACE_CARTE - 0.85
    if sorte == "double":
        _tour(m, x - 0.44, y, 0.4)
        _tour(m, x + 0.44, y, 0.4)
        _ventilateur_carre(m, (x, y, zc), 0.58, "x", 0.26)
    else:
        _tour(m, x - 0.12, y, 0.5)
        _ventilateur_carre(m, (x + 0.28, y, zc), 0.58, "x", 0.26)


def memoire(m, barrettes):
    for i in ((0, 1, 2, 3) if barrettes >= 4 else (1, 3)):
        x, y, z = sur_carte(FENTES_MEMOIRE[i], -0.95, FACE_CARTE - 0.21)
        m.boite((x, y, z + 0.02), (0.03, 1.34, 0.3), "Circuit", 0)
        m.boite((x, y, z - 0.02), (0.075, 1.36, 0.3), "Sombre", 0.012)
        m.boite((x, y, z - 0.185), (0.06, 1.3, 0.04), "Lueur", 0.008)
        for dy in (-0.45, 0, 0.45):
            m.boite((x, y + dy, z - 0.02), (0.08, 0.25, 0.12), "Metal", 0.006)


def stockage(m, capacite):
    x, y, z = sur_carte(-0.25, -1.55, FACE_CARTE - 0.04)
    m.boite((x, y, z), (0.8, 0.22, 0.02), "Circuit", 0)
    m.boite((x - 0.03, y, z - 0.02), (0.7, 0.21, 0.02), "Sombre", 0.004)
    m.ailettes((x - 0.03, y, z - 0.045), (0.7, 0.2, 0.03), "y", 6, "Metal")
    longueur = 0.2 + 0.4 * min(1.0, max(0.0, (capacite - 1000) / 3000))
    m.boite((x - 0.03, y, z - 0.062), (longueur, 0.04, 0.004), "LueurOr", 0)
    m.cylindre((x + 0.37, y, z - 0.02), 0.035, 0.03, "z", "Metal", 12)


def carte_graphique(m, longueur_mm):
    longueur = longueur_mm / 100.0
    gauche = -2.15
    cx, cz = gauche + longueur / 2, FACE_CARTE - 0.02 - 0.65
    avant = cz - 0.65   # tranche tournee vers la camera
    m.boite((cx, 2.0, cz), (longueur, 0.5, 1.3), "Sombre", 0.04)
    m.boite((cx, 2.27, cz), (longueur, 0.04, 1.3), "Metal", 0.012)
    m.boite((cx, 2.18, cz + 0.6), (longueur * 0.96, 0.03, 0.1), "Circuit", 0)
    # Equerre de fixation et sorties video
    m.boite((gauche - 0.02, 2.0, cz), (0.04, 0.75, 1.4), "Metal", 0.008)
    for i in range(4):
        m.boite((gauche - 0.045, 2.08, cz - 0.42 + i * 0.28), (0.012, 0.1, 0.2), "Noir", 0)
    # Ailettes du radiateur visibles sur la tranche, bandeau a la couleur de la marque
    m.ailettes((cx, 2.08, avant - 0.005), (longueur * 0.82, 0.16, 0.03), "x", int(longueur * 11), "Metal")
    m.boite((cx - longueur * 0.1, 1.86, avant - 0.008), (longueur * 0.55, 0.07, 0.016), "Lueur", 0)
    m.boite((cx + longueur * 0.3, 2.2, avant - 0.015), (0.22, 0.1, 0.05), "Noir", 0.008)
    # Ventilateurs sous la carte
    nombre = 3 if longueur > 2.8 else 2
    rayon = min(0.5, longueur / nombre / 2 - 0.05)
    for i in range(nombre):
        vx = gauche + longueur * (i + 0.5) / nombre
        m.ventilateur((vx, 1.76, cz), rayon, "y", 0.06, pales=9, cadre="Noir")


CATALOGUE = [
    ("boitier-mini", boitier, (4.3,)),
    ("boitier-moyen", boitier, (4.7,)),
    ("boitier-grand", boitier, (5.2,)),
    ("alim-650", alimentation, (650,)),
    ("alim-850", alimentation, (850,)),
    ("alim-1200", alimentation, (1200,)),
    ("cm-b850", carte_mere, (False,)),
    ("cm-x870e", carte_mere, (True,)),
    ("cm-z890", carte_mere, (True,)),
    ("cpu-9600x", processeur, (False,)),
    ("cpu-9800x3d", processeur, (False,)),
    ("cpu-9950x3d", processeur, (False,)),
    ("cpu-285k", processeur, (True,)),
    ("refroid-tour", refroidissement, ("tour",)),
    ("refroid-double", refroidissement, ("double",)),
    ("refroid-aio-43", refroidissement, ("aio", 4.3)),
    ("refroid-aio-47", refroidissement, ("aio", 4.7)),
    ("refroid-aio-52", refroidissement, ("aio", 5.2)),
    ("ram-ddr4-32", memoire, (2,)),
    ("ram-32", memoire, (2,)),
    ("ram-64", memoire, (2,)),
    ("ram-128", memoire, (4,)),
    ("ssd-1", stockage, (1000,)),
    ("ssd-2", stockage, (2000,)),
    ("ssd-4", stockage, (4000,)),
    ("gpu-5060ti", carte_graphique, (250,)),
    ("gpu-9070xt", carte_graphique, (320,)),
    ("gpu-5070ti", carte_graphique, (300,)),
    ("gpu-5080", carte_graphique, (305,)),
    ("gpu-5090", carte_graphique, (340,)),
]


def principal():
    dossier = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
    os.makedirs(dossier, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    total = 0
    for nom, fabrique, arguments in CATALOGUE:
        modele = Modele(nom)
        fabrique(modele, *arguments)
        faces = modele.exporter(dossier)
        total += faces
        print(f"[modeles] {nom} : {faces} faces")
    print(f"[modeles] {len(CATALOGUE)} modeles, {total} faces au total")


principal()
