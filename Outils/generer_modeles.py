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
#
# Un modele = un fichier par FORME, pas par piece : le nom du fichier est la cle renvoyee
# par Piece.CleModele() dans Unity (tableau MODELES en bas de ce fichier).
# Les pales des ventilateurs sont des objets enfants nommes "Rotor_<axe>_<n>", que Unity fait tourner.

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
HAUTEURS_BOITIER = (4.3, 4.7, 5.2)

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


class Maillage:
    """Un objet : ses faces et ses materiaux."""

    def __init__(self):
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

    def cone(self, a, b, rayon_a, rayon_b, materiau, segments=28):
        """Tronc de cone de a (rayon_a) vers b (rayon_b)."""
        va, vbb = vb(a), vb(b)
        direction = vbb - va
        rot = Vector((0, 0, 1)).rotation_difference(direction.normalized()).to_matrix().to_4x4()
        bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=segments,
                              radius1=rayon_a, radius2=rayon_b, depth=direction.length,
                              matrix=Matrix.Translation((va + vbb) / 2) @ rot)
        self._marquer(materiau, lambda f: len(f.verts) == 4)

    def tuyau(self, points, rayon, materiau):
        """Tube souple : segments relies par des rotules."""
        for i in range(len(points) - 1):
            self.tube(points[i], points[i + 1], rayon, materiau)
            if i > 0:
                self.sphere(points[i], rayon, materiau)

    def tuyau_souple(self, points, rayon, materiau, cotes=14, par_troncon=12):
        """Tuyau ou cable souple : une courbe lisse qui passe par les points, de section ronde.
        (La version « tuyau » ci-dessus fait des segments droits : elle ne sert plus qu'aux pieces rigides.)"""
        pts = [vb(p) for p in points]
        centres = []
        n = len(pts)
        for i in range(n - 1):
            p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, n - 1)]
            for k in range(par_troncon):
                t = k / par_troncon
                t2, t3 = t * t, t * t * t
                # Courbe de Catmull-Rom : elle passe par chaque point sans faire d'angle.
                centres.append(0.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2
                                      + (3 * p1 - p0 - 3 * p2 + p3) * t3))
        centres.append(pts[-1])
        anneaux = []
        normale = None
        for i, c in enumerate(centres):
            tangente = (centres[min(i + 1, len(centres) - 1)] - centres[max(i - 1, 0)]).normalized()
            if normale is None:
                normale = Vector((0, 0, 1))
                if abs(normale.dot(tangente)) > 0.9:
                    normale = Vector((1, 0, 0))
            # Le repere est transporte le long de la courbe : le tuyau ne se vrille pas.
            normale = (normale - tangente * normale.dot(tangente)).normalized()
            binormale = tangente.cross(normale)
            anneaux.append([self.bm.verts.new(c + (math.cos(a) * normale + math.sin(a) * binormale) * rayon)
                            for a in (2 * math.pi * j / cotes for j in range(cotes))])
        for i in range(len(anneaux) - 1):
            p, q = anneaux[i], anneaux[i + 1]
            for j in range(cotes):
                k = (j + 1) % cotes
                f = self.bm.faces.new((p[j], p[k], q[k], q[j]))
                f.smooth = True
        self.bm.faces.new(list(reversed(anneaux[0])))
        self.bm.faces.new(anneaux[-1])
        self._marquer(materiau)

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

    def objet(self, nom):
        """Transforme le maillage en objet Blender."""
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))
        # Coordonnees de texture : chaque face est projetee a plat selon sa direction dominante,
        # a l'echelle du monde (1 unite = 1 motif). Unity y pose le grain du metal, du bois, du circuit.
        self.bm.normal_update()
        uv = self.bm.loops.layers.uv.new("UV")
        for f in self.bm.faces:
            n = f.normal
            axe = max(range(3), key=lambda i: abs(n[i]))
            u, v = ((1, 2), (0, 2), (0, 1))[axe]
            for boucle in f.loops:
                boucle[uv].uv = (boucle.vert.co[u], boucle.vert.co[v])
        maillage = bpy.data.meshes.new(nom)
        self.bm.to_mesh(maillage)
        self.bm.free()
        for m in self.materiaux:
            maillage.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
        maillage.set_sharp_from_angle(angle=math.radians(40))
        o = bpy.data.objects.new(nom, maillage)
        bpy.context.scene.collection.objects.link(o)
        return o


class Modele(Maillage):
    """Une piece : un corps fixe et, eventuellement, des rotors de ventilateur."""

    def __init__(self, nom):
        super().__init__()
        self.nom = nom
        self.rotors = []   # (maillage, centre, axe)

    def ventilateur(self, centre, rayon, axe, epaisseur, pales=9, cadre="Sombre", moyeu="Sombre", lueur=None):
        """Couronne fixe + rotor (moyeu et pales) modelise autour de son propre centre."""
        self.anneau(centre, rayon, rayon * 0.9, epaisseur, axe, cadre)
        rotor = Maillage()
        zero = (0, 0, 0)
        rotor.cylindre(zero, rayon * 0.3, epaisseur * 0.8, axe, moyeu)
        # Surface extrudée continue : le pas diminue du moteur à la pointe.
        for k in range(pales):
            rotation = AXES[axe] @ Matrix.Rotation(2 * math.pi * k / pales, 4, "Z")
            sections = []
            for j in range(9):
                t = j / 8
                r = rayon * (0.26 + 0.62 * t)
                angle = 0.57 * t * t - 0.15 * t
                largeur = (0.66 + 0.26 * t - 0.22 * t ** 9) * math.pi / pales
                pas = epaisseur * (0.32 - 0.12 * t)
                section = []
                for bord, z in ((-1, -0.005), (1, -0.005), (1, 0.005), (-1, 0.005)):
                    a = angle + largeur * bord
                    v = Vector((r * math.cos(a), r * math.sin(a), z + bord * pas))
                    section.append(rotor.bm.verts.new(rotation @ v))
                sections.append(section)
            for p, q in zip(sections, sections[1:]):
                for i in range(4):
                    u = (i + 1) % 4
                    f = rotor.bm.faces.new((p[i], p[u], q[u], q[i]))
                    f.smooth = i % 2 == 0
            rotor.bm.faces.new(tuple(reversed(sections[0])))
            rotor.bm.faces.new(tuple(sections[-1]))
        rotor._marquer("Pale")
        if lueur:
            for signe in (-1, 1):
                bord = list(centre)
                bord["xyz".index(axe)] += signe * epaisseur * 0.515
                self.anneau(bord, rayon * 0.985, rayon * 0.933, 0.012, axe, lueur, 64)
                self.anneau(bord, rayon * 0.925, rayon * 0.905, 0.009, axe, "Metal", 64)
        decalage = {"x": (-1, 0, 0), "y": (0, -1, 0), "z": (0, 0, -1)}[axe]
        rotor.cylindre(tuple(d * epaisseur * 0.42 for d in decalage), rayon * 0.2, 0.02, axe, lueur or "Etiquette")
        # Bras qui tiennent le moteur, derriere les pales
        i = "xyz".index(axe)
        autres = [n for n in range(3) if n != i]
        dos = list(centre)
        dos[i] += epaisseur * 0.4
        for sa, sb in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
            bout = list(dos)
            bout[autres[0]] += sa * rayon * 0.66
            bout[autres[1]] += sb * rayon * 0.66
            self.tube(tuple(dos), tuple(bout), 0.02, cadre, 6)
        self.cylindre(tuple(dos), rayon * 0.26, 0.03, axe, cadre, 16)
        self.rotors.append((rotor, centre, axe))

    def cadre_ventilateur(self, centre, rayon, axe, epaisseur, materiau="Sombre", segments=56):
        """Cadre d'un ventilateur de boitier : un carre aux coins arrondis, perce d'un conduit rond."""
        m = Matrix.Translation(vb(centre)) @ AXES[axe]
        h = epaisseur / 2
        demi, r_int, p = rayon * 1.04, rayon * 0.94, 7.0
        ext_h, ext_b, int_h, int_b = [], [], [], []
        for i in range(segments):
            a = 2 * math.pi * i / segments
            c, s = math.cos(a), math.sin(a)
            # Superellipse : un carre dont les coins sont arrondis.
            k = demi / ((abs(c) ** p + abs(s) ** p) ** (1 / p))
            ext_h.append(self.bm.verts.new(m @ Vector((k * c, k * s, h))))
            ext_b.append(self.bm.verts.new(m @ Vector((k * c, k * s, -h))))
            int_h.append(self.bm.verts.new(m @ Vector((r_int * c, r_int * s, h))))
            int_b.append(self.bm.verts.new(m @ Vector((r_int * c, r_int * s, -h))))
        for i in range(segments):
            n = (i + 1) % segments
            self.bm.faces.new((ext_h[i], ext_h[n], int_h[n], int_h[i]))
            self.bm.faces.new((ext_b[n], ext_b[i], int_b[i], int_b[n]))
            f = self.bm.faces.new((ext_h[n], ext_h[i], ext_b[i], ext_b[n]))
            f.smooth = True
            f = self.bm.faces.new((int_h[i], int_h[n], int_b[n], int_b[i]))
            f.smooth = True
        self._marquer(materiau)

    def ventilateur_carre(self, centre, rayon, axe, epaisseur, lueur=None):
        """Ventilateur dans son cadre carre aux coins arrondis, avec ses quatre trous de vis."""
        self.ventilateur(centre, rayon, axe, epaisseur, lueur=lueur)
        self.cadre_ventilateur(centre, rayon, axe, epaisseur)
        i = "xyz".index(axe)
        autres = [k for k in range(3) if k != i]
        for sa in (-1, 1):
            for sb in (-1, 1):
                for face in (-1, 1):
                    c = list(centre)
                    c[autres[0]] += sa * rayon * 0.88
                    c[autres[1]] += sb * rayon * 0.88
                    c[i] += face * epaisseur * 0.5
                    self.cylindre(tuple(c), rayon * 0.055, 0.008, axe, "Noir", 10)

    def exporter(self, dossier):
        racine = self.objet(self.nom)
        objets = [racine]
        for n, (rotor, centre, axe) in enumerate(self.rotors):
            o = rotor.objet(f"Rotor_{axe}_{n}")
            o.parent = racine
            o.location = vb(centre)
            objets.append(o)
        faces = sum(len(o.data.polygons) for o in objets)
        for o in bpy.context.scene.objects:
            o.select_set(o in objets)
        bpy.context.view_layer.objects.active = racine
        bpy.ops.export_scene.fbx(filepath=os.path.join(dossier, self.nom + ".fbx"), use_selection=True,
                                 apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                                 bake_space_transform=True, mesh_smooth_type="OFF", add_leaf_bones=False,
                                 bake_anim=False)
        for o in objets:
            maillage = o.data
            bpy.data.objects.remove(o)
            bpy.data.meshes.remove(maillage)
        return faces


# ---------------------------------------------------------------- pieces

def boitier(m, hauteur, plein=False):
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
    if plein:
        # Boitier silencieux : dessus ferme, facade pleine avec deux fentes d'aspiration sur les cotes
        m.boite((LARGEUR / 2 + 0.05, milieu, 0), (0.03, h * 0.94, 1.7), "Coque", 0.02)
        for z in (-0.93, 0.93):
            m.boite((LARGEUR / 2 + 0.02, milieu, z), (0.06, h * 0.9, 0.05), "Noir", 0)
    else:
        for i in range(7):
            m.boite((-1.5 + i * 0.5, SOL + h + 0.045, 0), (0.34, 0.012, 1.4), "Noir", 0)
        for i in range(8):
            m.boite((LARGEUR / 2 + 0.045, milieu, -0.7 + i * 0.2), (0.012, h * 0.86, 0.11), "Noir", 0)
    m.boite((LARGEUR / 2 + 0.02, milieu, -0.98), (0.1, h * 0.9, 0.04), "LueurAccent", 0)
    # Arriere : decoupe des connecteurs et caches des cartes d'extension
    m.boite((-LARGEUR / 2 - 0.045, HAUT_CARTE - 0.75, 0.6), (0.012, 1.3, 0.42), "Noir", 0)
    for i in range(7):
        m.boite((-LARGEUR / 2 - 0.045, 2.5 - i * 0.2, 0.25), (0.012, 0.15, 1.2), "Metal", 0)
    # Languettes de masse et connecteurs du panneau arrière.
    x = -LARGEUR / 2 - 0.058
    for i in range(4):
        for j in range(2):
            y, z = HAUT_CARTE - 0.30 - 0.21 * i, 0.51 + j * 0.18
            m.boite((x, y, z), (0.02, 0.105, 0.145), "Metal", 0.004)
            m.boite((x - 0.012, y, z), (0.012, 0.074, 0.125), "Noir", 0)
            m.boite((x - 0.02, y + 0.009, z), (0.008, 0.025, 0.103), "Circuit", 0)
    for j in range(3):
        m.anneau((x, HAUT_CARTE - 1.19, 0.48 + j * 0.12), 0.052, 0.034, 0.05, "x", "Or", 18)
    for i in range(7):
        for j in range(9):
            m.boite((x, 2.5 - i * 0.2, -0.24 + j * 0.12), (0.022, 0.085, 0.07), "Noir", 0)
    # Grille d'extraction et vis captives du panneau.
    for i in range(-7, 8):
        m.boite((x, HAUT_CARTE - 0.75 + i * 0.075, -0.21),
                (0.018, 0.046, 2 * math.sqrt(0.57**2 - (i * 0.075)**2)), "Noir", 0)
    for y in (SOL + 0.18, SOL + h - 0.18):
        for z in (-0.85, 0.85):
            m.cylindre((x, y, z), 0.043, 0.06, "x", "Metal", 16)
            m.cylindre((x - 0.031, y, z), 0.025, 0.006, "x", "Noir", 6)
    # Passe-cables du plateau
    for y in (1.5, 2.5, 3.5):
        m.boite((0.68, y, 0.955), (0.2, 0.7, 0.02), "Noir", 0.008)
    # Ventilateurs : l'air frais entre par l'avant, l'air chaud sort par l'arriere
    for i in range(3 if h > 4.5 else 2):
        m.ventilateur_carre((LARGEUR / 2 - 0.18, SOL + 0.9 + i * 1.3, 0), 0.58, "x", 0.25, lueur="LueurAccent")
    m.ventilateur_carre((-LARGEUR / 2 + 0.18, HAUT_CARTE - 0.75, -0.15), 0.55, "x", 0.25)
    for x in (-1.9, 1.9):
        for z in (-0.75, 0.75):
            m.cylindre((x, 0.03, z), 0.2, 0.06, "y", "Noir")
    # Dessus, cote facade : bouton de marche et prises
    dessus = SOL + h + 0.045
    m.cylindre((LARGEUR / 2 - 0.3, dessus, -0.82), 0.07, 0.02, "y", "Metal", 20)
    m.anneau((LARGEUR / 2 - 0.3, dessus, -0.82), 0.095, 0.07, 0.012, "y", "LueurAccent", 20)
    for k in range(2):
        m.boite((LARGEUR / 2 - 0.6 - k * 0.22, dessus, -0.82), (0.14, 0.012, 0.06), "Noir", 0)
    m.cylindre((LARGEUR / 2 - 1.05, dessus, -0.82), 0.035, 0.012, "y", "Noir", 12)
    # Vis a main des panneaux, a l'arriere
    for y in (SOL + 0.5, SOL + h - 0.5):
        for z in (-0.9, 0.9):
            m.cylindre((-LARGEUR / 2 - 0.07, y, z), 0.06, 0.06, "x", "Metal", 14)


def boitier_panoramique(m, hauteur):
    """Boitier vitrine panoramique double verre (style O11 / Y70) : facade et cote en verre, ventilateurs lateraux et inferieurs."""
    h, e = hauteur, 0.08
    milieu = SOL + h / 2
    # Paroi arriere du plateau carte mere (decoupee a droite pour les 3 ventilateurs lateraux)
    m.boite((-0.55, milieu, 1.0), (LARGEUR - 1.1, h, e), "Interieur")
    m.boite((1.45, milieu, 1.04), (1.45, h, 0.05), "Coque", 0.015)
    # Plancher, plafond et paroi arriere
    m.boite((0, SOL, 0), (LARGEUR, e, PROFONDEUR), "Coque", 0.03)
    m.boite((0, SOL + h, 0), (LARGEUR, e, PROFONDEUR), "Coque", 0.03)
    m.boite((-LARGEUR / 2, milieu, 0), (e, h, PROFONDEUR), "Coque", 0.03)
    # Cadre ultra-fin autour du verre panoramique (sans pilier vertical a l'angle avant-gauche!)
    m.boite((0, SOL + 0.06, -0.96), (LARGEUR, 0.12, 0.08), "Coque", 0.015)
    m.boite((0, SOL + h - 0.06, -0.96), (LARGEUR, 0.12, 0.08), "Coque", 0.015)
    m.boite((LARGEUR / 2 - 0.04, milieu, 0.94), (0.08, h, 0.12), "Coque", 0.015)
    # Facade en verre trempe panoramique (rejoint la vitre laterale a l'angle avant)
    m.boite((LARGEUR / 2, milieu, -0.02), (0.03, h - 0.16, PROFONDEUR - 0.12), "Verre", 0.006)
    # Lisere aluminium brosse + double ruban LED interieur haut et bas
    m.boite((0, SOL + 0.13, -0.91), (LARGEUR - 0.2, 0.03, 0.03), "LueurAccent", 0)
    m.boite((0, SOL + h - 0.13, -0.91), (LARGEUR - 0.2, 0.03, 0.03), "LueurAccent", 0)
    m.boite((LARGEUR / 2 - 0.05, milieu, 0.87), (0.03, h - 0.26, 0.03), "LueurAccent", 0)
    # Grilles de ventilation superieures
    for i in range(7):
        m.boite((-1.5 + i * 0.5, SOL + h + 0.045, 0), (0.34, 0.012, 1.4), "Noir", 0)
    # Panneau arriere I/O, caches PCIe, grille extraction
    m.boite((-LARGEUR / 2 - 0.045, HAUT_CARTE - 0.75, 0.6), (0.012, 1.3, 0.42), "Noir", 0)
    for i in range(7):
        m.boite((-LARGEUR / 2 - 0.045, 2.5 - i * 0.2, 0.25), (0.012, 0.15, 1.2), "Metal", 0)
    x = -LARGEUR / 2 - 0.058
    for i in range(4):
        for j in range(2):
            y, z = HAUT_CARTE - 0.30 - 0.21 * i, 0.51 + j * 0.18
            m.boite((x, y, z), (0.02, 0.105, 0.145), "Metal", 0.004)
            m.boite((x - 0.012, y, z), (0.012, 0.074, 0.125), "Noir", 0)
    for i in range(-7, 8):
        m.boite((x, HAUT_CARTE - 0.75 + i * 0.075, -0.21),
                (0.018, 0.046, 2 * math.sqrt(0.57**2 - (i * 0.075)**2)), "Noir", 0)
    # Passe-cables caoutchoutes
    for y in (1.5, 2.5, 3.5):
        m.boite((0.68, y, 0.955), (0.18, 0.68, 0.02), "Noir", 0.008)
    # 3 ventilateurs d'admission lateraux (signature boitier panoramique), tournes face camera
    nb_lat = 3 if h > 4.5 else 2
    for i in range(nb_lat):
        m.ventilateur_carre((1.52, SOL + 0.88 + i * 1.26, 0.82), 0.54, "z", 0.22, lueur="LueurAccent")
    # 2 ventilateurs d'admission en bas (a droite de l'alimentation)
    for vx in (0.38, 1.56):
        m.ventilateur_carre((vx, SOL + 0.16, -0.08), 0.52, "y", 0.2, lueur="LueurAccent")
    # 1 ventilateur d'extraction arriere lumineux
    m.ventilateur_carre((-LARGEUR / 2 + 0.18, HAUT_CARTE - 0.75, -0.15), 0.55, "x", 0.25, lueur="LueurAccent")
    # Pieds aluminium usines
    for px in (-1.85, 1.85):
        for pz in (-0.75, 0.75):
            m.cylindre((px, 0.035, pz), 0.22, 0.07, "y", "Metal", 20)
            m.cylindre((px, 0.005, pz), 0.2, 0.015, "y", "Noir", 20)
    # Bouton marche et ports USB-C sur le dessus avant
    dessus = SOL + h + 0.045
    m.cylindre((LARGEUR / 2 - 0.35, dessus, -0.82), 0.07, 0.02, "y", "Metal", 20)
    m.anneau((LARGEUR / 2 - 0.35, dessus, -0.82), 0.098, 0.07, 0.012, "y", "LueurAccent", 20)
    for k in range(2):
        m.boite((LARGEUR / 2 - 0.68 - k * 0.22, dessus, -0.82), (0.14, 0.012, 0.05), "Metal", 0)


def boitier_compact(m, hauteur=4.3):
    """Boitier SFF / compact design bois et aluminium brosse (style Fractal Terra / North Compact)."""
    h, e = hauteur, 0.08
    milieu = SOL + h / 2
    m.boite((0, milieu, 1.0), (LARGEUR, h, e), "Interieur")
    m.boite((0, SOL, 0), (LARGEUR, e, PROFONDEUR), "Coque", 0.04)
    m.boite((0, SOL + h, 0), (LARGEUR, e, PROFONDEUR), "Coque", 0.04)
    m.boite((-LARGEUR / 2, milieu, 0), (e, h, PROFONDEUR), "Coque", 0.04)
    m.boite((LARGEUR / 2, milieu, 0), (e, h, PROFONDEUR), "Coque", 0.04)
    # Cadre biseaute en aluminium brosse
    m.boite((0, SOL + 0.07, -0.96), (LARGEUR, 0.14, 0.08), "Metal", 0.02)
    m.boite((0, SOL + h - 0.07, -0.96), (LARGEUR, 0.14, 0.08), "Metal", 0.02)
    # Facade signature a tasseaux verticaux en noyer + fond grillage noir
    m.boite((LARGEUR / 2 + 0.045, milieu, 0), (0.015, h * 0.9, 1.72), "Noir", 0)
    for i in range(9):
        tz = -0.8 + i * 0.2
        m.boite((LARGEUR / 2 + 0.095, milieu, tz), (0.085, h * 0.88, 0.09), "Bois", 0.012)
    # Lisere dore/accent subtil en facade et ruban LED discret au plafond interieur
    m.boite((LARGEUR / 2 + 0.04, SOL + h - 0.12, 0), (0.09, 0.035, 1.84), "Or", 0.005)
    m.boite((0, SOL + h - 0.12, -0.88), (LARGEUR - 0.4, 0.03, 0.03), "LueurAccent", 0)
    # Grille d'aeration perforee haute
    for i in range(9):
        m.boite((-1.7 + i * 0.42, SOL + h + 0.045, 0), (0.26, 0.014, 1.5), "Metal", 0.003)
    # Arriere I/O et fentes PCIe
    m.boite((-LARGEUR / 2 - 0.045, HAUT_CARTE - 0.75, 0.6), (0.012, 1.3, 0.42), "Noir", 0)
    for i in range(5):
        m.boite((-LARGEUR / 2 - 0.045, 2.5 - i * 0.2, 0.25), (0.012, 0.15, 1.2), "Metal", 0)
    x = -LARGEUR / 2 - 0.058
    for i in range(-6, 7):
        m.boite((x, HAUT_CARTE - 0.75 + i * 0.08, -0.21),
                (0.018, 0.046, 2 * math.sqrt(max(0.01, 0.54**2 - (i * 0.08)**2))), "Noir", 0)
    # Passe-cables
    for y in (1.4, 2.4, 3.3):
        m.boite((0.68, y, 0.955), (0.18, 0.62, 0.02), "Noir", 0.008)
    # 2 grands ventilateurs 140mm en facade + 1 extraction arriere
    for i in range(2):
        m.ventilateur_carre((LARGEUR / 2 - 0.18, SOL + 1.15 + i * 1.55, 0), 0.62, "x", 0.25, lueur="LueurAccent")
    m.ventilateur_carre((-LARGEUR / 2 + 0.18, HAUT_CARTE - 0.75, -0.15), 0.52, "x", 0.24)
    # Pieds hi-fi ronds aluminium avec bague doree
    for px in (-1.85, 1.85):
        for pz in (-0.75, 0.75):
            m.cylindre((px, 0.045, pz), 0.24, 0.08, "y", "Metal", 24)
            m.anneau((px, 0.045, pz), 0.248, 0.23, 0.02, "y", "Or", 24)
    dessus = SOL + h + 0.045
    m.cylindre((LARGEUR / 2 - 0.3, dessus, -0.8), 0.075, 0.025, "y", "Or", 20)
    m.anneau((LARGEUR / 2 - 0.3, dessus, -0.8), 0.1, 0.075, 0.012, "y", "LueurAccent", 20)


def vitre_panoramique(m, hauteur):
    """Vitre laterale sans bordure verticale avant pour boitier panoramique double verre."""
    h, z = hauteur, -1.03
    milieu = SOL + h / 2
    m.boite((0, milieu, z), (LARGEUR - 0.02, h - 0.04, 0.028), "Verre", 0.005)
    # Bordures fines haut/bas et cote arriere uniquement (angle avant 100% transparent)
    for y in (SOL + 0.07, SOL + h - 0.07):
        m.boite((0, y, z + 0.016), (LARGEUR - 0.04, 0.09, 0.004), "Noir", 0)
    m.boite((-LARGEUR / 2 + 0.07, milieu, z + 0.016), (0.09, h - 0.22, 0.004), "Noir", 0)
    for y in (SOL + 0.08, SOL + h - 0.08):
        m.cylindre((-LARGEUR / 2 + 0.08, y, z - 0.03), 0.045, 0.04, "z", "Metal", 16)


def alimentation(m):
    c = (-1.45, SOL + 0.04 + 0.4, 0.2)
    m.boite(c, (1.5, 0.8, 1.4), "Sombre", 0.035)
    avant = c[2] - 0.7
    m.cylindre((c[0], c[1] - 0.04, avant - 0.005), 0.34, 0.012, "z", "Noir")
    m.ventilateur((c[0], c[1] - 0.04, avant - 0.03), 0.33, "z", 0.04, pales=7)
    m.boite((c[0], c[1] + 0.33, avant - 0.008), (1.0, 0.07, 0.012), "LueurOr", 0)
    # Grille en fil devant le ventilateur
    for rayon in (0.33, 0.24, 0.15, 0.06):
        m.anneau((c[0], c[1] - 0.04, avant - 0.06), rayon, rayon - 0.012, 0.012, "z", "Metal", 28)
    for k in range(4):
        a = math.pi * k / 4
        dx, dy = 0.33 * math.cos(a), 0.33 * math.sin(a)
        m.tube((c[0] - dx, c[1] - 0.04 - dy, avant - 0.06), (c[0] + dx, c[1] - 0.04 + dy, avant - 0.06), 0.008, "Metal", 6)
    for sx in (-0.68, 0.68):
        for sy in (-0.33, 0.33):
            m.cylindre((c[0] + sx, c[1] + sy, avant - 0.008), 0.03, 0.016, "z", "Metal", 10)
    # Etiquette des caracteristiques, sur le dessus
    m.boite((c[0], c[1] + 0.402, c[2]), (0.95, 0.004, 0.85), "Etiquette", 0)
    for k in range(5):
        m.boite((c[0] - 0.1, c[1] + 0.405, c[2] - 0.3 + k * 0.13), (0.6 - (k % 2) * 0.15, 0.003, 0.03), "Noir", 0)
    m.boite((c[0] + 0.33, c[1] + 0.405, c[2] + 0.28), (0.18, 0.003, 0.18), "Noir", 0)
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
    # Condensateurs de la partie audio (dores) et autour de l'etage d'alimentation
    for i in range(3):
        m.cylindre(sur_carte(-1.14 + i * 0.09, -2.32, z - 0.045), 0.032, 0.09, "z", "Or", 10)
    for i in range(4):
        m.cylindre(sur_carte(0.28 + i * 0.1, -0.2, z - 0.045), 0.034, 0.09, "z", "Noir", 10)
        m.cylindre(sur_carte(0.28 + i * 0.1, -0.2, z - 0.092), 0.028, 0.004, "z", "Metal", 10)
    # Puces et rangees de petits composants
    for dx, dy, t in ((0.2, -0.62, 0.16), (0.98, -0.3, 0.13), (-0.62, -2.05, 0.18), (0.92, -1.72, 0.14), (0.2, -1.3, 0.11)):
        m.boite(sur_carte(dx, dy, z - 0.012), (t, t, 0.024), "Noir", 0.004)
    for i in range(7):
        m.boite(sur_carte(0.24 + i * 0.055, -0.44, z - 0.007), (0.03, 0.05, 0.014), "Pale", 0)
        m.boite(sur_carte(0.95, -1.35 - i * 0.045, z - 0.007), (0.05, 0.025, 0.014), "Pale", 0)
    # Prises des ventilateurs
    for dx, dy in ((0.3, -0.06), (0.52, -0.06), (1.12, -0.42)):
        m.boite(sur_carte(dx, dy, z - 0.04), (0.09, 0.04, 0.08), "Pale", 0.004)
    # Contacts dores au fond du port de la carte graphique
    m.boite(sur_carte(-0.35, -1.85, z - 0.112), (1.0, 0.02, 0.004), "Or", 0)
    # Serigraphie : cadre blanc autour du socket, reperes pres des fentes
    for dx, dy, tx, ty in ((0, 0.43, 0.9, 0.008), (0, -0.43, 0.9, 0.008), (0.45, 0, 0.008, 0.86), (-0.45, 0, 0.008, 0.86)):
        m.boite(sur_carte(sx + dx, sy + dy, z - 0.002), (tx, ty, 0.003), "Etiquette", 0)
    m.boite(sur_carte(0.73, -1.75, z - 0.002), (0.42, 0.012, 0.003), "Etiquette", 0)
    m.boite(sur_carte(0.6, -2.4, z - 0.002), (0.5, 0.05, 0.003), "Etiquette", 0)
    # Vis de fixation de la carte
    for dx in (-1.14, 0.0, 1.14):
        for dy in (-0.08, -haut / 2, -haut + 0.08):
            m.cylindre(sur_carte(dx, dy, z - 0.012), 0.05, 0.024, "z", "Metal", 12)
    if atx:
        # Ports d'extension libres sous la carte graphique : c'est la que se branche une carte reseau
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


def ventirad(m, sorte):
    x, y = SOCKET
    m.boite((x, y, FACE_CARTE - 0.14), (0.5, 0.5, 0.1), "Or", 0.012)
    zc = FACE_CARTE - 0.85
    if sorte == "double-pro":
        # Ventirad double tour flagship (style NH-D15 G2 / Assassin IV) : 26 ailettes denses, 6 caloducs cuivre, double ventilateur push-pull
        for dx in (-0.48, 0.48):
            m.ailettes((x + dx, y, zc), (0.44, 1.34, 1.4), "z", 26, "Metal")
            m.boite((x + dx, y, zc - 0.715), (0.46, 1.36, 0.035), "Sombre", 0.01)
            m.boite((x + dx, y, zc - 0.736), (0.34, 1.18, 0.012), "Metal", 0.004)
            m.boite((x + dx, y, zc - 0.744), (0.06, 0.96, 0.008), "LueurAccent", 0)
            for dy in (-0.52, -0.31, -0.10, 0.10, 0.31, 0.52):
                m.cylindre((x + dx, y + dy, FACE_CARTE - 0.48), 0.032, 0.82, "z", "Or", 10)
                m.cylindre((x + dx, y + dy, zc - 0.75), 0.036, 0.025, "z", "Metal", 10)
        # Ventilateur central + ventilateur frontal (legerement decale en avant pour ne pas toucher la RAM)
        m.ventilateur_carre((x, y, zc), 0.6, "x", 0.25, lueur="LueurAccent")
        m.ventilateur_carre((x + 0.83, y + 0.06, zc - 0.05), 0.58, "x", 0.24, lueur="LueurAccent")
    elif sorte == "double":
        _tour(m, x - 0.44, y, 0.4)
        _tour(m, x + 0.44, y, 0.4)
        m.ventilateur_carre((x, y, zc), 0.58, "x", 0.26)
    elif sorte == "bas":
        # Bas profil : un bloc d'ailettes plat, le ventilateur souffle vers la carte mere
        m.ailettes((x, y, FACE_CARTE - 0.36), (1.0, 1.0, 0.3), "x", 20, "Metal")
        for dy in (-0.3, 0.3):
            m.cylindre((x, y + dy, FACE_CARTE - 0.25), 0.03, 1.0, "x", "Or", 10)
        m.ventilateur_carre((x, y, FACE_CARTE - 0.6), 0.47, "z", 0.15)
    else:
        _tour(m, x - 0.12, y, 0.5)
        m.ventilateur_carre((x + 0.28, y, zc), 0.58, "x", 0.26)


# Segments allumes de chaque chiffre d'un afficheur (a en haut, puis dans le sens des aiguilles, g au milieu).
SEGMENTS = {"0": "abcdef", "1": "bc", "2": "abged", "3": "abgcd", "4": "fgbc", "5": "afgcd",
            "6": "afgedc", "7": "abc", "8": "abcdefg", "9": "abfgcd"}


def chiffre(m, c, cx, cy, z, largeur, hauteur, trait, materiau):
    """Un chiffre d'afficheur a sept segments, pose a plat face a la camera."""
    for s in SEGMENTS[c]:
        if s in "agd":
            dy = {"a": hauteur / 2, "g": 0, "d": -hauteur / 2}[s]
            m.boite((cx, cy + dy, z), (largeur, trait, 0.004), materiau, 0)
        else:
            dx = largeur / 2 if s in "bc" else -largeur / 2
            dy = hauteur / 4 if s in "bf" else -hauteur / 4
            m.boite((cx + dx, cy + dy, z), (trait, hauteur / 2, 0.004), materiau, 0)


def watercooling(m, radiateur_mm, hauteur_boitier, ecran=False):
    x, y = SOCKET
    zp = FACE_CARTE - 0.34   # centre du bloc de pompe
    # Plaque froide en cuivre, tenue par un etrier en croix a quatre vis
    m.boite((x, y, FACE_CARTE - 0.12), (0.5, 0.5, 0.06), "Or", 0.01)
    m.boite((x, y, FACE_CARTE - 0.165), (0.78, 0.11, 0.03), "Metal", 0.01)
    m.boite((x, y, FACE_CARTE - 0.165), (0.11, 0.78, 0.03), "Metal", 0.01)
    for dx, dy in ((0.34, 0), (-0.34, 0), (0, 0.34), (0, -0.34)):
        m.cylindre((x + dx, y + dy, FACE_CARTE - 0.19), 0.04, 0.05, "z", "Metal", 12)
    # Bloc de pompe : un cylindre epais, coiffe d'un capot
    m.cylindre((x, y, zp), 0.33, 0.3, "z", "Sombre", 44)
    m.cylindre((x, y, zp - 0.16), 0.3, 0.03, "z", "Noir", 44)
    face = zp - 0.178
    if ecran:
        # Ecran OLED/LCD circulaire haute precision : collerette alu brossee, anneau lumineux et telemetrie temperature
        m.anneau((x, y, face + 0.008), 0.34, 0.295, 0.045, "z", "Metal", 48)
        m.cylindre((x, y, face), 0.295, 0.012, "z", "Noir", 48)
        m.anneau((x, y, face - 0.006), 0.282, 0.256, 0.008, "z", "LueurAccent", 48)
        m.anneau((x, y, face - 0.007), 0.238, 0.228, 0.004, "z", "Lueur", 48)
        chiffre(m, "3", x - 0.09, y + 0.02, face - 0.009, 0.088, 0.18, 0.022, "LueurAccent")
        chiffre(m, "4", x + 0.045, y + 0.02, face - 0.009, 0.088, 0.18, 0.022, "LueurAccent")
        m.anneau((x + 0.155, y + 0.085, face - 0.009), 0.026, 0.014, 0.004, "z", "LueurAccent", 14)
        for k in range(6):
            m.boite((x - 0.125 + k * 0.05, y - 0.145, face - 0.009), (0.032, 0.022 + 0.011 * k, 0.004), "LueurAccent", 0)
    else:
        m.anneau((x, y, face - 0.004), 0.26, 0.19, 0.016, "z", "LueurAccent", 44)
        m.cylindre((x, y, face), 0.19, 0.01, "z", "Noir", 32)
    # Radiateur sous le dessus du boitier ; ventilateurs de 120 mm (140 mm pour le 420)
    nombre = 2 if radiateur_mm == 240 else 3
    pas = 1.4 if radiateur_mm == 420 else 1.14
    rayon = 0.67 if radiateur_mm == 420 else 0.55
    longueur = radiateur_mm / 100.0 - 0.3
    largeur = 1.4 if radiateur_mm == 420 else 1.16
    ry = SOL + hauteur_boitier - 0.22
    rx = -2.05 + (radiateur_mm / 100.0 + 0.1) / 2 if radiateur_mm == 420 else 0.2 - (3.6 - radiateur_mm / 100.0) / 2
    # Faisceau : des canaux plats ou passe le liquide, et entre eux de fines ailettes
    m.ailettes((rx, ry, 0), (longueur, 0.2, largeur), "x", int(longueur * 20), "Noir")
    for k in range(6):
        z = -largeur / 2 + largeur * (k + 0.5) / 6
        m.boite((rx, ry, z), (longueur, 0.22, 0.03), "Sombre", 0)
    # Reservoirs aux deux bouts, aux aretes adoucies, et flancs du cadre
    for cote in (-1, 1):
        m.boite((rx + cote * (longueur / 2 + 0.09), ry, 0), (0.18, 0.28, largeur + 0.06), "Sombre", 0.05)
    for bord in (-1, 1):
        m.boite((rx, ry, bord * (largeur / 2 + 0.02)), (longueur + 0.04, 0.26, 0.035), "Sombre", 0.012)
    for i in range(nombre):
        vx = rx + (i - (nombre - 1) / 2) * pas
        m.ventilateur_carre((vx, ry - 0.27, 0), rayon, "y", 0.25, lueur="LueurAccent" if ecran else None)
    # Deux tuyaux souples gaines : le liquide chaud monte au radiateur, le liquide refroidi redescend.
    # Ils sortent du flanc de la pompe par un raccord, font une boucle et rejoignent le reservoir par en dessous.
    bout = rx - longueur / 2 - 0.09
    haut = max(y + 0.35, min(y + 0.75, ry - 0.75))
    for d in (0.0, 0.17):
        zr = 0.26 - d * 1.5
        m.cylindre((x + 0.36, y + 0.12 - d, zp), 0.078, 0.14, "x", "Metal", 18)
        m.cylindre((bout, ry - 0.2, zr), 0.078, 0.14, "y", "Metal", 18)
        m.tuyau_souple([(x + 0.42, y + 0.12 - d, zp),
                        (x + 0.8 + d * 0.6, y + 0.2 - d, zp - 0.16),
                        (x + 0.92 + d * 0.6, haut, zp - 0.3),
                        (x + 0.45 + d * 0.4, ry - 0.55, 0.2 - d),
                        (bout + 0.04, ry - 0.4, zr),
                        (bout, ry - 0.26, zr)], 0.062, "Tresse")


def memoire(m, barrettes):
    for i in ((0, 1, 2, 3) if barrettes >= 4 else (1, 3)):
        x, y, z = sur_carte(FENTES_MEMOIRE[i], -0.95, FACE_CARTE - 0.21)
        m.boite((x, y, z + 0.02), (0.03, 1.34, 0.3), "Circuit", 0)
        m.boite((x, y, z - 0.02), (0.075, 1.36, 0.3), "Sombre", 0.012)
        m.boite((x, y, z - 0.185), (0.06, 1.3, 0.04), "Lueur", 0.008)
        for dy in (-0.45, 0, 0.45):
            m.boite((x, y + dy, z - 0.02), (0.08, 0.25, 0.12), "Metal", 0.006)


def ssd(m):
    x, y, z = sur_carte(-0.25, -1.55, FACE_CARTE - 0.04)
    m.boite((x, y, z), (0.8, 0.22, 0.02), "Circuit", 0)
    m.boite((x - 0.03, y, z - 0.02), (0.7, 0.21, 0.02), "Sombre", 0.004)
    m.ailettes((x - 0.03, y, z - 0.045), (0.7, 0.2, 0.03), "y", 6, "Metal")
    m.boite((x - 0.03, y, z - 0.062), (0.4, 0.05, 0.004), "Etiquette", 0)
    m.boite((x + 0.37, y, z - 0.012), (0.03, 0.2, 0.004), "Or", 0)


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
    m.boite((cx - longueur * 0.2, 2.18, cz + 0.655), (longueur * 0.5, 0.02, 0.02), "Or", 0)
    for k in range(3):
        m.cylindre((cx, 1.98 + k * 0.07, avant + 0.03), 0.02, longueur * 0.84, "x", "Or", 8)
    for y in (2.245, 1.765):
        m.boite((cx, y, avant - 0.004), (longueur * 0.97, 0.012, 0.012), "Metal", 0)
    for z in (-0.5, 0.5):
        m.cylindre((gauche - 0.045, 2.33, cz + z), 0.035, 0.012, "x", "Sombre", 10)
    # Plaque de dissipation, ouïes, entretoises et têtes de vis Torx.
    m.boite((cx, 2.296, cz), (longueur - 0.06, 0.018, 1.24), "Sombre", 0.006)
    for j in range(13):
        x = cx + longueur * (0.155 + 0.023 * j)
        m.boite((x, 2.307, cz), (longueur * 0.014, 0.007, 0.72 + 0.018 * j), "Noir", 0)
    for a in (-0.42, -0.195, 0.09, 0.415):
        for b in (-0.53, 0.53):
            x = cx + longueur * a
            m.cylindre((x, 2.307, cz + b), 0.033, 0.007, "y", "Metal", 12)
            m.cylindre((x, 2.312, cz + b), 0.018, 0.005, "y", "Noir", 6)
    for i in range(6):
        m.boite((cx - longueur * (0.414 - i * 0.018), 2.308, cz - 0.08 + 0.03 * i),
                (0.016, 0.006, 0.5 + 0.06 * i), "Metal", 0)
    for i in range(9):
        m.boite((cx + longueur * 0.49, 1.94, avant + 0.11 + i * 0.12),
                (0.075, 0.19, 0.035), "Metal", 0.005)
    # Ventilateurs sous la carte
    nombre = 3 if longueur > 2.8 else 2
    rayon = min(0.5, longueur / nombre / 2 - 0.05)
    for i in range(nombre):
        vx = gauche + longueur * (i + 0.5) / nombre
        m.ventilateur((vx, 1.76, cz), rayon, "y", 0.06, pales=9, cadre="Noir")


def carte_graphique_flagship(m):
    """Carte graphique flagship 3.5 slots triple-ventilateur (RTX 5090 / Strix / Suprim) avec backplate CNC, chambre a vapeur et barre RGB."""
    longueur = 3.42
    gauche = -2.15
    cx, cz = gauche + longueur / 2, FACE_CARTE - 0.02 - 0.68
    avant = cz - 0.68
    # Corps epais 3.5 slots (haut a 2.28, bas a 1.60)
    m.boite((cx, 1.94, cz), (longueur, 0.66, 1.36), "Sombre", 0.05)
    # Blindage avant usine en aluminium + chambre a vapeur cuivre
    m.boite((cx, 2.28, cz), (longueur + 0.02, 0.045, 1.38), "Metal", 0.014)
    m.boite((cx, 2.18, cz + 0.62), (longueur * 0.96, 0.035, 0.11), "Circuit", 0)
    # Equerre triple-slot solide + 4 sorties video
    m.boite((gauche - 0.02, 1.94, cz), (0.045, 0.92, 1.44), "Metal", 0.008)
    for i in range(4):
        m.boite((gauche - 0.048, 2.08, cz - 0.44 + i * 0.29), (0.012, 0.11, 0.21), "Noir", 0)
    # Grand faisceau d'ailettes haute densite visible sur la tranche + 4 caloducs cuivre
    m.ailettes((cx, 2.02, avant - 0.005), (longueur * 0.86, 0.28, 0.04), "x", 44, "Metal")
    for k in range(4):
        m.cylindre((cx, 1.88 + k * 0.075, avant + 0.035), 0.024, longueur * 0.88, "x", "Or", 10)
    # Barre lumineuse RGB pleine longueur en bordure superieure + bandeau marque lumineux
    m.boite((cx, 2.22, avant - 0.012), (longueur * 0.94, 0.045, 0.02), "LueurAccent", 0.004)
    m.boite((cx - longueur * 0.14, 1.72, avant - 0.012), (longueur * 0.48, 0.075, 0.02), "Lueur", 0.004)
    # Cadre de carénage biseaute en aluminium brosse
    for y in (2.265, 1.625):
        m.boite((cx, y, avant - 0.005), (longueur * 0.98, 0.022, 0.018), "Metal", 0.004)
    # Connecteur 12V-2x6 renforce avec broches dorees
    m.boite((cx + longueur * 0.28, 2.22, avant - 0.02), (0.24, 0.11, 0.06), "Noir", 0.008)
    m.boite((cx + longueur * 0.28, 2.22, avant - 0.052), (0.18, 0.05, 0.008), "Or", 0)
    m.boite((cx - longueur * 0.2, 2.18, cz + 0.685), (longueur * 0.52, 0.024, 0.024), "Or", 0)
    # Backplate CNC renforcee avec grande decoupe flow-through et ailettes visibles
    m.boite((cx - longueur * 0.18, 2.31, cz), (longueur * 0.60, 0.022, 1.30), "Sombre", 0.008)
    m.ailettes((cx + longueur * 0.30, 2.295, cz), (longueur * 0.32, 0.025, 0.96), "x", 18, "Metal")
    # Renforts diagonaux et vis Torx usinees
    for i in range(6):
        m.boite((cx - longueur * (0.42 - i * 0.04), 2.323, cz - 0.06), (0.02, 0.008, 0.85), "Metal", 0)
    for a in (-0.44, -0.18, 0.08, 0.44):
        for b in (-0.56, 0.56):
            m.cylindre((cx + longueur * a, 2.322, cz + b), 0.036, 0.008, "y", "Metal", 12)
            m.cylindre((cx + longueur * a, 2.328, cz + b), 0.019, 0.005, "y", "Or", 6)
    # Bout de carte ouvert avec grille en aluminium
    for i in range(10):
        m.boite((cx + longueur * 0.495, 1.94, avant + 0.12 + i * 0.12), (0.075, 0.36, 0.038), "Metal", 0.005)
    # 3 grands ventilateurs axiaux sous la carte avec anneau lumineux subtil
    for i in range(3):
        vx = gauche + longueur * (i + 0.5) / 3
        m.ventilateur((vx, 1.61, cz), 0.52, "y", 0.07, pales=11, cadre="Noir", lueur="LueurAccent")


def disque_dur(m):
    # Disque de 3,5 pouces dans sa cage, en bas a l'avant du boitier
    c = (1.3, SOL + 0.04 + 0.2, 0.25)
    m.boite((c[0], c[1] - 0.16, c[2]), (1.2, 0.03, 1.6), "Sombre", 0.006)
    for z in (-0.78, 0.78):
        m.boite((c[0], c[1], c[2] + z), (1.2, 0.36, 0.03), "Sombre", 0.006)
    m.boite(c, (1.02, 0.26, 1.47), "Metal", 0.02)
    m.boite((c[0], c[1] + 0.132, c[2]), (0.7, 0.004, 0.9), "Etiquette", 0)
    for k in range(4):
        m.boite((c[0] - 0.05, c[1] + 0.135, c[2] + 0.1 + k * 0.09), (0.5 - (k % 2) * 0.12, 0.003, 0.025), "Noir", 0)
    m.cylindre((c[0], c[1] + 0.134, c[2] - 0.22), 0.16, 0.006, "y", "Sombre", 20)
    for sx in (-0.44, 0.44):
        for sz in (-0.66, 0.66):
            m.cylindre((c[0] + sx, c[1] + 0.131, c[2] + sz), 0.03, 0.006, "y", "Sombre", 8)
    m.boite((c[0] - 0.515, c[1] - 0.04, c[2] + 0.2), (0.01, 0.1, 0.5), "Noir", 0)


def ssd_sata(m):
    c = (1.3, SOL + 0.04 + 0.05, 0.25)
    m.boite(c, (0.7, 0.07, 1.0), "Sombre", 0.012)
    m.boite((c[0], c[1] + 0.037, c[2]), (0.45, 0.004, 0.6), "Etiquette", 0)
    for k in range(3):
        m.boite((c[0] - 0.04, c[1] + 0.04, c[2] - 0.12 + k * 0.1), (0.3 - k * 0.05, 0.003, 0.025), "Noir", 0)
    m.boite((c[0] - 0.355, c[1], c[2] + 0.1), (0.01, 0.04, 0.4), "Noir", 0)


def ventilateurs_haut(m, nombre, hauteur_boitier):
    y = SOL + hauteur_boitier - 0.2
    depart = -1.2 if nombre == 3 else -0.6
    for i in range(nombre):
        m.ventilateur_carre((depart + i * 1.2, y, 0), 0.57, "y", 0.25)


def carte_extension(m, antennes):
    # Petite carte dans le port libre sous la carte graphique
    y = HAUT_CARTE - 2.6
    m.boite((-1.55, y, FACE_CARTE - 0.3), (1.2, 0.03, 0.55), "Circuit", 0)
    m.boite((-1.5, y - 0.04, FACE_CARTE - 0.3), (0.5, 0.05, 0.35), "Metal", 0.008)
    m.boite((-2.17, y, FACE_CARTE - 0.3), (0.04, 0.2, 0.75), "Metal", 0.006)
    if antennes:
        for z in (0.45, 0.75):
            m.cylindre((-2.24, y, z), 0.04, 0.1, "x", "Or", 10)
            m.tube((-2.3, y, z), (-2.42, y + 0.75, z), 0.035, "Noir", 10)
    else:
        m.boite((-2.2, y, 0.6), (0.03, 0.14, 0.18), "Noir", 0)
        m.boite((-2.21, y + 0.05, 0.6), (0.012, 0.02, 0.04), "LueurAccent", 0)


def ecran(m, pouces):
    # Ecran sur l'etabli, a gauche du boitier. L'echelle est reduite pour tenir dans la vue :
    # c'est la proportion entre les tailles qui compte.
    largeur, hauteur = {24: (3.2, 1.8), 27: (3.6, 2.03), 32: (4.2, 2.36), 34: (4.8, 2.0)}[pouces]
    x = -2.9 - largeur / 2
    z = 2.6
    y = 0.75 + hauteur / 2
    m.cylindre((x, 0.03, z + 0.2), 0.55, 0.06, "y", "Sombre", 32)
    m.boite((x, y / 2, z + 0.22), (0.2, y, 0.1), "Sombre", 0.02)
    m.boite((x, y, z + 0.07), (largeur + 0.1, hauteur + 0.1, 0.1), "Sombre", 0.03)
    m.boite((x, y, z), (largeur, hauteur, 0.03), "Dalle", 0)
    m.boite((x, y - hauteur / 2 - 0.02, z - 0.01), (0.3, 0.02, 0.02), "LueurAccent", 0)


def vitre(m, hauteur):
    """Panneau lateral en verre trempe, pose devant l'ouverture du boitier."""
    h, z = hauteur, -1.03
    milieu = SOL + h / 2
    m.boite((0, milieu, z), (LARGEUR - 0.06, h - 0.06, 0.03), "Verre", 0.008)
    # Bordure noire serigraphiee derriere le verre
    for y in (SOL + 0.1, SOL + h - 0.1):
        m.boite((0, y, z + 0.018), (LARGEUR - 0.06, 0.14, 0.004), "Noir", 0)
    for x in (-LARGEUR / 2 + 0.1, LARGEUR / 2 - 0.1):
        m.boite((x, milieu, z + 0.018), (0.14, h - 0.34, 0.004), "Noir", 0)
    # Quatre vis a main
    for x in (-LARGEUR / 2 + 0.1, LARGEUR / 2 - 0.1):
        for y in (SOL + 0.1, SOL + h - 0.1):
            m.cylindre((x, y, z - 0.035), 0.055, 0.05, "z", "Metal", 16)
            m.cylindre((x, y, z - 0.062), 0.03, 0.006, "z", "Sombre", 12)


def decor(m):
    """L'atelier autour du PC : etabli, mur, panneau a outils, etagere, lampe, objets poses."""
    # Etabli en planches
    m.boite((0, -0.2, 0.6), (18, 0.4, 8.4), "Etabli", 0.04)
    m.boite((0, -0.2, -3.62), (18.1, 0.46, 0.14), "Bord", 0.03)
    for i in range(9):
        m.boite((-8 + i * 2, 0.003, 0.6), (0.025, 0.004, 8.4), "Bord", 0)

    # Tablier et tiroirs sous le plateau
    m.boite((0, -1.05, -3.5), (18.1, 1.3, 0.12), "Bord", 0.02)
    for x in (-5.9, 0.0, 5.9):
        m.boite((x, -1.0, -3.575), (5.2, 0.95, 0.03), "Etabli", 0.02)
        m.boite((x, -0.82, -3.63), (1.4, 0.06, 0.07), "Metal", 0.02)

    # Tapis antistatique quadrille
    m.boite((0, 0.014, -0.2), (7.4, 0.03, 4.2), "Tapis", 0.012)
    for i in range(1, 15):
        m.boite((-3.7 + i * 0.5, 0.031, -0.2), (0.012, 0.004, 4.1), "TapisTrait", 0)
    for i in range(1, 9):
        m.boite((0, 0.031, -2.3 + i * 0.5), (7.3, 0.004, 0.012), "TapisTrait", 0)
    m.boite((0, 0.034, -2.25), (7.4, 0.02, 0.05), "LueurAccent", 0)

    # Rubans LED d'accentuation de l'etabli (bord avant encastre + liseré mur arriere), pilotes par StudioEsthetique
    m.boite((0, -0.435, -3.575), (17.5, 0.04, 0.05), "RubanBureau", 0)
    m.boite((0, 0.05, 4.58), (16.8, 0.045, 0.05), "RubanBureau", 0)

    # Mur peint, plinthe, lisse de bois a mi-hauteur
    m.boite((0, 5, 4.9), (30, 14, 0.3), "Mur", 0)
    m.boite((0, 0.3, 4.7), (18, 0.6, 0.12), "Bord", 0.02)
    m.boite((0, 2.85, 4.73), (30, 0.16, 0.05), "Bord", 0.015)

    # Multiprise murale, entre le boitier et la lampe, et le fil de la lampe
    m.boite((3.9, 1.7, 4.69), (2.0, 0.32, 0.14), "Clair", 0.03)
    for i in range(4):
        cx = 3.25 + i * 0.36
        m.cylindre((cx, 1.7, 4.616), 0.1, 0.012, "z", "Panneau", 16)
        for d in (-0.035, 0.035):
            m.cylindre((cx + d, 1.7, 4.61), 0.014, 0.01, "z", "Noir", 6)
    m.boite((4.72, 1.7, 4.612), (0.12, 0.16, 0.02), "LueurAccent", 0.004)
    m.cylindre((3.25, 1.7, 4.58), 0.08, 0.08, "z", "Noir", 14)
    m.tuyau([(6.2, 0.1, 2.85), (5.9, 0.05, 3.9), (5.2, 0.5, 4.5), (3.7, 1.15, 4.56), (3.25, 1.6, 4.54)], 0.025, "Noir")

    # Affiche encadree format galerie 1:1 (accueille Visuels/poster_atelier sans deformation)
    m.boite((0.1, 6.05, 4.74), (2.34, 2.34, 0.06), "Bord", 0.025)
    m.boite((0.1, 6.05, 4.708), (2.12, 2.12, 0.018), "Noir", 0)
    m.boite((0.1, 6.05, 4.694), (1.96, 1.96, 0.012), "Poster", 0)

    # Panneau perfore clair dans son cadre de bois
    m.boite((-4.6, 4.6, 4.75), (4.9, 3.3, 0.06), "Bord", 0.02)
    m.boite((-4.6, 4.6, 4.7), (4.6, 3.0, 0.04), "Perfo", 0.005)
    for ix in range(17):
        for iy in range(11):
            m.cylindre((-6.68 + ix * 0.26, 3.3 + iy * 0.26, 4.679), 0.028, 0.008, "z", "Noir", 8)
    z = 4.6

    def crochet(x, y):
        """Crochet en fil d'acier plante dans le panneau."""
        m.cylindre((x, y, 4.63), 0.02, 0.12, "z", "Metal", 8)
        m.cylindre((x, y + 0.04, 4.575), 0.02, 0.08, "y", "Metal", 8)

    # Tournevis plat et cruciforme : capuchon, manche a gorges, virole, lame
    for x, manche, haut in ((-6.1, "Or", 5.25), (-5.55, "Accent", 5.3)):
        m.cylindre((x, haut + 0.38, z), 0.1, 0.07, "y", "Sombre", 16)
        for k in range(5):
            m.cylindre((x, haut + 0.27 - k * 0.14, z), 0.125 if k % 2 == 0 else 0.105, 0.14, "y", manche, 16)
        m.cylindre((x, haut - 0.45, z), 0.07, 0.1, "y", "Metal", 12)
        m.cylindre((x, haut - 0.95, z), 0.032, 0.9, "y", "Metal", 10)
        m.boite((x, haut - 1.43, z), (0.075, 0.07, 0.018), "Metal", 0)
        for d in (-0.17, 0.17):
            crochet(x + d, haut - 0.38)
    # Tournevis de precision, dans leur support
    m.boite((-4.87, 5.38, 4.62), (0.62, 0.07, 0.14), "Sombre", 0.01)
    for i in range(3):
        m.cylindre((-5.05 + i * 0.18, 5.6, z), 0.045, 0.36, "y", ("Accent", "Or", "Rouge")[i], 10)
        m.cylindre((-5.05 + i * 0.18, 5.8, z), 0.05, 0.04, "y", "Metal", 10)
        m.cylindre((-5.05 + i * 0.18, 5.22, z), 0.016, 0.36, "y", "Metal", 8)
    # Pince a becs longs : deux becs, un axe, deux poignees gainees
    m.tube((-4.245, 4.98, z), (-4.212, 5.74, z), 0.04, "Metal", 10)
    m.tube((-4.155, 4.98, z), (-4.188, 5.74, z), 0.04, "Metal", 10)
    for cote in (-1, 1):
        m.tuyau([(-4.2 + cote * 0.04, 4.93, z), (-4.2 + cote * 0.17, 4.62, z), (-4.2 + cote * 0.2, 4.12, z)], 0.055, "Rouge")
    m.cylindre((-4.2, 4.96, z), 0.085, 0.11, "z", "Metal", 14)
    m.cylindre((-4.2, 4.96, z - 0.06), 0.03, 0.01, "z", "Sombre", 8)
    crochet(-4.2, 5.12)
    # Cle mixte : un oeil en haut, une fourche en bas
    m.boite((-3.55, 4.9, z), (0.13, 1.2, 0.045), "Metal", 0.012)
    m.anneau((-3.55, 5.62, z), 0.17, 0.09, 0.05, "z", "Metal", 20)
    for cote in (-1, 1):
        m.boite((-3.55 + cote * 0.1, 4.22, z), (0.07, 0.22, 0.045), "Metal", 0.01)
    crochet(-3.55, 5.6)
    # Bracelet antistatique et son fil en spirale
    m.anneau((-2.95, 5.5, z), 0.3, 0.24, 0.07, "z", "Tapis", 28)
    m.boite((-2.95, 5.2, z), (0.16, 0.1, 0.08), "Sombre", 0.01)
    m.tuyau([(-2.95, 5.15, z), (-2.87, 5.0, z), (-3.03, 4.88, z), (-2.87, 4.76, z), (-3.03, 4.64, z), (-2.95, 4.52, z)], 0.018, "Or")
    crochet(-2.95, 5.76)
    # Multimetre : coque jaune, ecran, selecteur, deux cordons
    m.boite((-2.95, 3.85, 4.6), (0.62, 0.98, 0.14), "Or", 0.04)
    m.boite((-2.95, 3.85, 4.585), (0.5, 0.86, 0.13), "Sombre", 0.02)
    m.boite((-2.95, 4.12, 4.515), (0.38, 0.2, 0.01), "Clair", 0)
    m.cylindre((-2.95, 3.78, 4.51), 0.14, 0.03, "z", "Noir", 20)
    m.boite((-2.95, 3.84, 4.49), (0.03, 0.14, 0.012), "Clair", 0)
    for dx, role in ((-0.1, "Rouge"), (0.1, "Noir")):
        m.cylindre((-2.95 + dx, 3.5, 4.51), 0.03, 0.03, "z", role, 10)
        m.tuyau([(-2.95 + dx, 3.44, 4.5), (-2.95 + dx * 2.2, 3.3, 4.52), (-2.95 + dx * 3.5, 3.38, 4.55)], 0.016, role)
    crochet(-2.95, 4.36)
    # Bacs a visserie accroches en bas du panneau
    for i, role in enumerate(("Accent", "Or", "Rouge")):
        bx = -6.25 + i * 0.62
        m.boite((bx, 3.42, 4.5), (0.54, 0.3, 0.34), role, 0.02)
        m.boite((bx, 3.565, 4.5), (0.46, 0.02, 0.26), "Noir", 0)
        m.boite((bx, 3.4, 4.328), (0.3, 0.12, 0.004), "Etiquette", 0)

    # Etagere, equerres et cartons de pieces
    m.boite((4.8, 5.3, 4.45), (5.0, 0.12, 0.8), "Bord", 0.02)
    for x in (3.0, 6.6):
        m.boite((x, 5.05, 4.6), (0.08, 0.4, 0.5), "Metal", 0.01)
    m.boite((3.6, 5.76, 4.45), (1.7, 0.8, 0.6), "Sombre", 0.02)
    m.boite((3.6, 5.76, 4.145), (1.7, 0.14, 0.02), "LueurVert", 0)
    m.boite((5.05, 5.61, 4.45), (0.6, 0.5, 0.5), "Circuit", 0.02)
    m.boite((5.05, 5.61, 4.195), (0.3, 0.3, 0.012), "Or", 0)
    m.boite((6.1, 5.66, 4.45), (0.95, 0.6, 0.3), "Or", 0.02)
    m.boite((6.9, 5.56, 4.45), (0.5, 0.4, 0.55), "Panneau", 0.02)
    m.boite((6.9, 5.9, 4.45), (0.42, 0.28, 0.45), "Sombre", 0.02)

    # Bac a vis compartimente
    m.boite((-5.6, 0.05, -1.6), (1.4, 0.06, 0.9), "Sombre", 0.01)
    for bord in (-0.44, 0.44):
        m.boite((-5.6, 0.12, -1.6 + bord), (1.4, 0.2, 0.04), "Sombre", 0.008)
    for x in (-6.28, -5.83, -5.37, -4.92):
        m.boite((x, 0.12, -1.6), (0.04, 0.2, 0.9), "Sombre", 0.008)
    for i in range(12):
        m.cylindre((-6.1 + (i % 3) * 0.45 + (i % 2) * 0.06, 0.1, -1.85 + (i // 3) * 0.17), 0.035, 0.05, "y", "Or", 8)

    # Tournevis, tube de pate thermique, ventilateur de rechange, tasse
    m.tube((4.9, 0.11, -2.0), (5.75, 0.11, -2.4), 0.1, "Or", 14)
    m.tube((5.75, 0.11, -2.4), (6.7, 0.09, -2.85), 0.03, "Metal", 8)
    m.tube((3.9, 0.07, -2.9), (4.45, 0.07, -3.1), 0.07, "Clair", 12)
    m.tube((4.45, 0.07, -3.1), (4.6, 0.07, -3.155), 0.045, "Accent", 10)
    m.anneau((6.6, 0.13, -0.6), 0.6, 0.54, 0.25, "y", "Sombre")
    m.cylindre((6.6, 0.13, -0.6), 0.18, 0.2, "y", "Sombre", 20)
    for k in range(9):
        a = 2 * math.pi * k / 9
        m.tube((6.6 + 0.16 * math.cos(a), 0.13, -0.6 + 0.16 * math.sin(a)),
               (6.6 + 0.52 * math.cos(a + 0.5), 0.13, -0.6 + 0.52 * math.sin(a + 0.5)), 0.05, "Pale", 6)
    m.cylindre((-7.3, 0.3, 1.4), 0.28, 0.6, "y", "Clair", 24)
    m.cylindre((-7.3, 0.602, 1.4), 0.24, 0.01, "y", "Noir", 24)
    m.anneau((-6.98, 0.3, 1.4), 0.2, 0.14, 0.07, "z", "Clair", 20)

    # Carton de piece pose au fond, sachet antistatique devant
    m.boite((7.7, 0.45, 2.7), (1.7, 0.9, 1.3), "Carton", 0.02)
    m.boite((7.7, 0.902, 2.7), (1.7, 0.004, 0.16), "Clair", 0)
    m.boite((7.7, 0.5, 2.048), (0.5, 0.3, 0.004), "Etiquette", 0)
    m.boite((2.7, 0.006, -2.95), (0.9, 0.012, 0.6), "Metal", 0.004)
    m.boite((2.7, 0.013, -2.95), (0.3, 0.003, 0.2), "Etiquette", 0)

    # Clavier et souris devant l'ecran
    m.boite((-4.9, 0.06, 0.75), (2.9, 0.1, 0.95), "Sombre", 0.03)
    for rang in range(5):
        for col in range(14):
            m.boite((-6.2 + col * 0.2, 0.125, 1.1 - rang * 0.17), (0.16, 0.03, 0.13), "Panneau", 0.008)
    m.boite((-4.9, 0.115, 0.36), (1.2, 0.012, 0.03), "LueurAccent", 0)
    _coque_souris(m, (-2.95, 0.0, 0.8), 0.38, 0.2, 0.66, "Sombre")
    _details_souris(m, (-2.95, 0.0, 0.8), 0.38, 0.2, 0.66, "Panneau", "LueurAccent")

    # Lampe d'etabli articulee
    pied, coude, tete = (6.2, 0.06, 2.2), (6.4, 3.4, 2.4), (4.6, 5.6, 1.2)
    vers = Vector((0 - tete[0], 2.2 - tete[1], 0 - tete[2])).normalized()
    m.cylindre(pied, 0.65, 0.12, "y", "Sombre", 32)
    m.tube(pied, coude, 0.07, "Metal")
    m.tube(coude, tete, 0.07, "Metal")
    m.sphere(coude, 0.16, "Sombre")
    m.sphere(tete, 0.18, "Sombre")
    sommet = tuple(tete[i] - vers[i] * 0.1 for i in range(3))
    bouche = tuple(tete[i] + vers[i] * 0.55 for i in range(3))
    m.cone(sommet, bouche, 0.2, 0.6, "Sombre")
    m.sphere(tuple(tete[i] + vers[i] * 0.4 for i in range(3)), 0.26, "LueurLampe")


# ---------------------------------------------------------------- mode « Mon setup »
# Mobilier et peripheriques, a l'echelle reelle (1 unite = 10 cm), poses sur leur base a l'origine :
# X vers la droite, Y vers le haut, Z vers le fond de la piece (le joueur est du cote des Z negatifs).
# Roles de materiaux propres au setup : Plateau, Pied, Tissu, Principal (couleur de l'article), Touche, Retro
# (retroeclairage du clavier), Feuille, LueurA/B/C (panneaux lumineux), Affiche.

def _ellipsoide(m, centre, rayons, materiau, segments=18):
    """Sphere etiree : rayons (x, y, z) dans le repere Unity."""
    bmesh.ops.create_uvsphere(m.bm, u_segments=segments, v_segments=max(8, segments // 2), radius=1.0,
                              matrix=Matrix.Translation(vb(centre)) @ Matrix.Diagonal((rayons[0], rayons[2], rayons[1], 1)))
    m._marquer(materiau, lambda f: True)


def bureau(m, largeur, profondeur, hauteur=7.4, debout=False):
    e = 0.25
    m.boite((0, hauteur - e / 2, 0), (largeur, e, profondeur), "Plateau", 0.05)
    if debout:
        # Deux colonnes telescopiques reliees par une traverse ; le bas des colonnes est ajoute par le jeu, selon la hauteur.
        for cote in (-1, 1):
            x = cote * (largeur / 2 - 1.6)
            m.boite((x, hauteur - e - 1.5, 0.4), (0.7, 3.0, 0.5), "Pied", 0.03)
            m.boite((x, hauteur - e - 0.06, 0.2), (0.9, 0.12, profondeur * 0.72), "Pied", 0.02)
        m.boite((0, hauteur - e - 0.3, 0.4), (largeur - 3.2, 0.35, 0.3), "Pied", 0.02)
        m.boite((largeur / 2 - 1.2, hauteur - e - 0.09, -profondeur / 2 + 0.25), (1.5, 0.18, 0.35), "Noir", 0.02)
    else:
        for sx in (-1, 1):
            for sz in (-1, 1):
                m.boite((sx * (largeur / 2 - 0.4), (hauteur - e) / 2, sz * (profondeur / 2 - 0.4)), (0.4, hauteur - e, 0.4), "Pied", 0.03)
        m.boite((0, hauteur - e - 0.6, profondeur / 2 - 0.4), (largeur - 1.2, 0.9, 0.12), "Pied", 0.02)


def bureau_angle(m):
    hauteur, e = 7.5, 0.25
    m.boite((0, hauteur - e / 2, 0), (14.2, e, 5.0), "Plateau", 0.05)
    # Retour vers le joueur, a droite
    m.boite((4.6, hauteur - e / 2, -5.0), (5.0, e, 5.0), "Plateau", 0.05)
    for x, z in ((-6.7, 2.1), (-6.7, -2.1), (6.7, 2.1), (2.5, -7.1), (6.7, -7.1)):
        m.boite((x, (hauteur - e) / 2, z), (0.4, hauteur - e, 0.4), "Pied", 0.03)
    # Caisson de rangement sous le plateau, a gauche
    m.boite((-5.0, 4.4, 0), (3.6, 5.6, 4.6), "Plateau", 0.04)
    for k in range(3):
        m.boite((-5.0, 2.6 + k * 1.8, -2.32), (3.2, 1.5, 0.05), "Pied", 0.02)
        m.boite((-5.0, 2.6 + k * 1.8, -2.37), (1.0, 0.12, 0.06), "Metal", 0.01)


def chaise_base(m, tabouret=False):
    """Pietement a cinq branches et verin : commun a toutes les chaises."""
    if tabouret:
        m.cylindre((0, 0.12, 0), 2.1, 0.24, "y", "Sombre", 40)
        m.cylindre((0, 2.9, 0), 0.28, 5.4, "y", "Metal", 16)
        return
    for k in range(5):
        a = 2 * math.pi * k / 5
        bout = (2.9 * math.cos(a), 0.55, 2.9 * math.sin(a))
        m.tube((0, 0.9, 0), bout, 0.2, "Sombre", 10)
        m.sphere((bout[0], 0.3, bout[2]), 0.3, "Noir")
    m.cylindre((0, 1.0, 0), 0.5, 0.6, "y", "Sombre", 18)
    m.cylindre((0, 3.0, 0), 0.22, 4.4, "y", "Metal", 14)


def chaise_assise(m, sorte, tete=False):
    """Assise, dossier et accoudoirs ; le dessus de l'assise est a la hauteur zero (le jeu la place)."""
    if sorte == "tabouret":
        m.cylindre((0, -0.3, 0), 1.9, 0.6, "y", "Tissu", 36)
        return
    largeur = 5.0 if sorte != "gaming" else 5.4
    m.boite((0, -0.45, 0), (largeur, 0.9, 4.8), "Tissu", 0.25)
    m.boite((0, -1.0, 0), (largeur - 1.2, 0.3, 3.4), "Sombre", 0.05)
    if sorte == "simple":
        m.boite((0, 2.9, -2.3), (4.4, 4.2, 0.5), "Tissu", 0.2)
        m.boite((0, 0.6, -2.4), (0.9, 1.6, 0.25), "Sombre", 0.05)
        return
    haut = 6.4 if sorte == "ergo" else 8.4
    if sorte == "ergo":
        # Dossier en resille tendu sur un cadre, soutien lombaire
        m.boite((0, 0.6 + haut / 2, -2.35), (4.6, haut, 0.25), "Tissu", 0.12)
        for cote in (-1, 1):
            m.boite((cote * 2.35, 0.6 + haut / 2, -2.4), (0.25, haut, 0.4), "Sombre", 0.08)
        m.boite((0, 0.6 + haut, -2.4), (4.9, 0.3, 0.4), "Sombre", 0.08)
        m.boite((0, 2.0, -2.2), (3.6, 1.0, 0.3), "Sombre", 0.1)
        m.boite((0, 0.3, -2.5), (1.0, 1.4, 0.3), "Sombre", 0.05)
    else:
        # Baquet : dossier haut a ailes, coussins d'appui-tete et de lombaires
        m.boite((0, 0.5 + haut / 2, -2.4), (4.4, haut, 0.7), "Tissu", 0.3)
        for cote in (-1, 1):
            m.boite((cote * 2.45, 3.2, -2.15), (0.7, 3.4, 1.1), "Tissu", 0.25)
            m.boite((cote * 2.3, 7.0, -2.2), (0.8, 2.4, 0.9), "Tissu", 0.25)
            m.boite((cote * 2.55, -0.2, 0.3), (0.5, 0.9, 3.8), "Tissu", 0.2)
        m.boite((0, 7.6, -1.95), (2.6, 1.3, 0.5), "Principal", 0.2)
        m.boite((0, 2.3, -1.95), (3.2, 1.5, 0.5), "Principal", 0.2)
    if tete and sorte == "ergo":
        m.boite((0, 0.6 + haut + 1.0, -2.3), (2.8, 1.3, 0.5), "Tissu", 0.2)
        m.boite((0, 0.6 + haut + 0.3, -2.45), (0.5, 0.8, 0.2), "Sombre", 0.05)
    # Accoudoirs
    for cote in (-1, 1):
        x = cote * (largeur / 2 + 0.2)
        m.boite((x, 0.9, -0.3), (0.35, 2.0, 0.5), "Sombre", 0.08)
        m.boite((x, 2.0, 0.1), (0.8, 0.3, 2.6), "Noir", 0.1)


def clavier(m, largeur, profondeur=1.4, rangees=6):
    m.boite((0, 0.11, 0), (largeur, 0.22, profondeur), "Principal", 0.05)
    m.boite((0, 0.225, 0), (largeur - 0.12, 0.02, profondeur - 0.12), "Retro", 0)
    pas = 0.19
    colonnes = int((largeur - 0.2) / pas)
    depart_x = -(colonnes - 1) * pas / 2
    depart_z = (rangees - 1) * pas / 2
    for r in range(rangees):
        for c in range(colonnes):
            # La barre d'espace : une seule longue touche au milieu de la premiere rangee
            if r == rangees - 1 and colonnes * 0.3 < c < colonnes * 0.62:
                continue
            m.boite((depart_x + c * pas, 0.29, depart_z - r * pas), (0.16, 0.1, 0.16), "Touche", 0.02)
    m.boite((depart_x + colonnes * 0.46 * pas, 0.29, depart_z - (rangees - 1) * pas), (colonnes * 0.3 * pas, 0.1, 0.16), "Touche", 0.02)


def _hauteur_souris(t):
    # Le dos est bombe un peu en arriere du milieu, et la coque descend vers les boutons (t = 1 : l'avant).
    return 0.42 + 0.58 * math.sin(math.pi * (0.18 + 0.72 * t))


def _largeur_souris(t):
    return 0.84 + 0.16 * math.sin(math.pi * (0.25 + 0.6 * t))


def _dessus_souris(z, hauteur, longueur):
    """Hauteur de la coque sur son axe, a la distance z du milieu (z positif vers l'avant)."""
    uz = max(-0.999, min(0.999, z / (longueur / 2)))
    return hauteur * (1 - uz * uz) ** 0.35 * _hauteur_souris((uz + 1) / 2) + 0.04 * hauteur


def _coque_souris(m, centre, largeur, hauteur, longueur, materiau, penche=0.0, segments=30):
    """Coque de souris posee sur sa base : un galet a fond plat, au dos bombe, plus bas et plus etroit vers l'avant.
    « penche » couche la coque sur le cote (souris verticale)."""
    r = bmesh.ops.create_uvsphere(m.bm, u_segments=segments, v_segments=segments // 2, radius=1.0)
    for v in r["verts"]:
        ux, uy, uz = -v.co.x, v.co.z, -v.co.y          # la sphere unite, lue dans le repere Unity
        rayon = math.sqrt(max(0.0, 1.0 - uz * uz))
        cx, cy = (ux / rayon, uy / rayon) if rayon > 1e-6 else (0.0, 0.0)
        t = (uz + 1) / 2
        s = rayon ** 0.7                               # bouts plus ronds que ceux d'une sphere
        x = cx * s * largeur / 2 * _largeur_souris(t)
        y = (cy ** 0.85) * s * hauteur * _hauteur_souris(t) if cy >= 0 else cy * s * 0.04 * hauteur
        y += 0.04 * hauteur
        v.co = vb((centre[0] + x + penche * y, centre[1] + y, centre[2] + uz * longueur / 2))
    m._marquer(materiau, lambda f: True)


def _details_souris(m, centre, largeur, hauteur, longueur, sombre, lueur):
    """Ce qui fait reconnaitre une souris : la fente entre les deux boutons, la molette, les boutons du pouce."""
    cx, cy, cz = centre
    # Fente entre les deux boutons : une rainure fine qui suit la courbe du dos, du nez jusqu'au milieu.
    rainure = []
    for k in range(9):
        z = longueur * (0.47 - k * 0.05)
        rainure.append((cx, cy + _dessus_souris(z, hauteur, longueur) - hauteur * 0.004, cz + z))
    m.tuyau_souple(rainure, largeur * 0.014, sombre, 6, 4)
    # Molette, a moitie rentree dans la coque
    zm = longueur * 0.27
    m.cylindre((cx, cy + _dessus_souris(zm, hauteur, longueur) - hauteur * 0.08, cz + zm), hauteur * 0.2, largeur * 0.12, "x", sombre, 14)
    if lueur:
        m.anneau((cx, cy + _dessus_souris(zm, hauteur, longueur) - hauteur * 0.08, cz + zm), hauteur * 0.215, hauteur * 0.16, largeur * 0.035, "x", lueur, 14)
    # Deux boutons sous le pouce, sur le flanc gauche
    for z in (longueur * 0.1, -longueur * 0.07):
        m.boite((cx - largeur * 0.455, cy + hauteur * 0.5, cz + z), (largeur * 0.06, hauteur * 0.17, longueur * 0.14), sombre, hauteur * 0.02)


def souris(m, verticale=False):
    if verticale:
        # Souris verticale : la main s'y pose comme pour une poignee de main.
        m.boite((0.03, 0.03, 0), (0.78, 0.06, 1.14), "Noir", 0.02)
        _coque_souris(m, (-0.08, 0.05, 0), 0.5, 0.8, 1.16, "Principal", penche=0.3)
        m.cylindre((0.3, 0.62, 0.36), 0.075, 0.07, "x", "Sombre", 14)
        m.boite((0.31, 0.6, 0.2), (0.014, 0.3, 0.46), "Sombre", 0)
        for z in (0.14, -0.04):
            m.boite((-0.3, 0.3, z), (0.04, 0.07, 0.15), "Sombre", 0.01)
    else:
        m.boite((0, 0.012, 0), (0.44, 0.024, 0.98), "Noir", 0.01)
        _coque_souris(m, (0, 0.01, 0), 0.64, 0.38, 1.24, "Principal")
        _details_souris(m, (0, 0.01, 0), 0.64, 0.38, 1.24, "Sombre", "Retro")


def casque(m, micro=False):
    arc = [(0.85 * math.cos(a), 0.75 + 1.2 * math.sin(a), 0) for a in (math.pi * k / 8 for k in range(9))]
    m.tuyau_souple(arc, 0.11, "Principal", 10, 6)
    m.tuyau_souple([(p[0] * 0.96, p[1] - 0.04, 0) for p in arc[2:7]], 0.14, "Tissu", 10, 6)
    for cote in (-1, 1):
        m.cylindre((cote * 0.9, 0.5, 0), 0.5, 0.36, "x", "Principal", 26)
        m.cylindre((cote * 0.7, 0.5, 0), 0.42, 0.16, "x", "Tissu", 26)
        m.cylindre((cote * 1.09, 0.5, 0), 0.3, 0.02, "x", "Retro", 20)
    if micro:
        m.tuyau_souple([(-0.95, 0.4, 0), (-0.9, 0.15, -0.45), (-0.55, 0.12, -0.8)], 0.035, "Noir", 8, 6)
        _ellipsoide(m, (-0.5, 0.12, -0.84), (0.08, 0.08, 0.12), "Sombre", 10)


def micro(m, xlr=False):
    m.cylindre((0, 0.06, 0), 0.62, 0.12, "y", "Sombre", 30)
    m.tube((0, 0.1, 0), (0, 1.5, 0), 0.07, "Metal", 10)
    if xlr:
        # Micro de scene, incline sur sa pince
        m.tube((0, 1.5, 0), (0, 2.0, -0.6), 0.16, "Principal", 14)
        _ellipsoide(m, (0, 2.12, -0.74), (0.26, 0.26, 0.3), "Metal", 14)
    else:
        m.cylindre((0, 2.1, 0), 0.3, 1.2, "y", "Principal", 22)
        m.cylindre((0, 2.25, 0), 0.31, 0.7, "y", "Metal", 22)
        m.anneau((0, 1.62, 0), 0.34, 0.3, 0.06, "y", "Retro", 22)


def webcam(m):
    m.boite((0, 0.22, 0), (1.0, 0.36, 0.3), "Principal", 0.08)
    m.cylindre((0, 0.22, -0.16), 0.13, 0.06, "z", "Noir", 16)
    m.cylindre((0, 0.22, -0.19), 0.07, 0.02, "z", "Verre", 12)
    m.boite((0, 0.02, 0.05), (0.5, 0.06, 0.4), "Sombre", 0.02)


def enceinte(m, studio=False):
    l, h, p = (1.4, 2.3, 1.7) if studio else (0.9, 1.7, 1.0)
    m.boite((0, h / 2, 0), (l, h, p), "Principal", 0.06)
    m.cylindre((0, h * 0.36, -p / 2 - 0.005), l * 0.34, 0.03, "z", "Sombre", 24)
    m.cylindre((0, h * 0.36, -p / 2 - 0.02), l * 0.14, 0.03, "z", "Noir", 16)
    m.cylindre((0, h * 0.76, -p / 2 - 0.005), l * 0.16, 0.03, "z", "Sombre", 18)


def caisson_basses(m):
    m.boite((0, 1.15, 0), (2.2, 2.3, 2.4), "Principal", 0.08)
    m.cylindre((0, 1.15, -1.21), 0.8, 0.04, "z", "Sombre", 30)
    m.cylindre((0, 1.15, -1.23), 0.3, 0.04, "z", "Noir", 18)


def manette(m):
    m.boite((0, 0.28, 0), (1.0, 0.36, 0.7), "Principal", 0.14)
    for cote in (-1, 1):
        _ellipsoide(m, (cote * 0.62, 0.22, -0.18), (0.28, 0.22, 0.5), "Principal", 14)
        m.cylindre((cote * 0.3, 0.5, 0.05 * cote), 0.11, 0.1, "y", "Noir", 14)
    for k in range(4):
        a = math.pi * k / 2
        m.cylindre((0.42 + 0.13 * math.cos(a), 0.47, 0.14 + 0.13 * math.sin(a)), 0.045, 0.03, "y", "Retro", 10)


def bras_ecran(m, double=False):
    """Bras articule : pince au bord du plateau, colonne, deux segments. La platine arrive a l'origine en X, a 4,3 de haut."""
    m.boite((0, 0.1, 0.5), (1.2, 0.2, 1.0), "Metal", 0.03)
    m.boite((0, -0.25, 0.75), (1.0, 0.5, 0.3), "Metal", 0.03)
    m.cylindre((0, 2.0, 0.5), 0.2, 3.6, "y", "Metal", 16)
    for cote in ((-1, 1) if double else (0,)):
        cx = cote * 3.4
        m.tube((0, 3.6, 0.5), (cx * 0.5 + (0.9 if cote == 0 else 0), 3.9, -0.5), 0.17, "Metal", 12)
        m.sphere((cx * 0.5 + (0.9 if cote == 0 else 0), 3.9, -0.5), 0.22, "Sombre")
        m.tube((cx * 0.5 + (0.9 if cote == 0 else 0), 3.9, -0.5), (cx, 4.3, -0.2), 0.15, "Metal", 12)
        m.boite((cx, 4.3, -0.3), (1.0, 1.0, 0.12), "Sombre", 0.03)


def lampe(m):
    m.cylindre((0, 0.08, 0), 0.8, 0.16, "y", "Principal", 30)
    m.tube((0, 0.15, 0), (0.2, 3.2, 0.5), 0.07, "Principal", 10)
    m.sphere((0.2, 3.2, 0.5), 0.12, "Sombre")
    m.tube((0.2, 3.2, 0.5), (-0.9, 4.3, -0.7), 0.07, "Principal", 10)
    m.boite((-1.3, 4.25, -1.1), (1.6, 0.14, 0.5), "Principal", 0.04)
    m.boite((-1.3, 4.17, -1.1), (1.4, 0.03, 0.36), "LueurLampe", 0)


def barre_ecran(m):
    m.cylindre((0, 0.16, -0.1), 0.11, 4.5, "x", "Principal", 16)
    m.boite((0, 0.08, 0.12), (0.7, 0.3, 0.5), "Sombre", 0.04)
    m.boite((0, 0.08, -0.16), (4.2, 0.03, 0.1), "LueurLampe", 0)


def panneaux(m):
    """Neuf hexagones lumineux poses en nid d'abeille sur le mur du fond."""
    r = 1.15
    places = [(-2, 0), (-1, 1), (0, 0), (1, 1), (2, 0), (-1, -1), (1, -1), (3, 1), (-3, 1)]
    for k, (cx, cy) in enumerate(places):
        centre = (cx * r * 0.87, cy * r * 1.5 * 0.58 + (0 if cx % 2 == 0 else 0), -0.06)
        mat = Matrix.Translation(vb(centre)) @ AXES["z"] @ Matrix.Rotation(math.pi / 6, 4, "Z")
        bmesh.ops.create_cone(m.bm, cap_ends=True, cap_tris=False, segments=6, radius1=r * 0.48, radius2=r * 0.48, depth=0.1, matrix=mat)
        m._marquer(("LueurA", "LueurB", "LueurC")[k % 3], lambda f: False)


def projecteur(m):
    m.boite((0, 0.1, 0.4), (1.0, 0.2, 0.9), "Metal", 0.03)
    m.cylindre((0, 3.0, 0.4), 0.12, 5.8, "y", "Metal", 12)
    m.boite((0, 6.2, 0.3), (3.4, 2.2, 0.25), "Principal", 0.06)
    m.boite((0, 6.2, 0.16), (3.1, 1.9, 0.03), "LueurLampe", 0)


def multiprise(m):
    m.boite((0, 0.2, 0), (3.9, 0.4, 0.6), "Clair", 0.06)
    for k in range(6):
        m.cylindre((-1.45 + k * 0.58, 0.41, 0), 0.2, 0.02, "y", "Sombre", 16)
    m.boite((1.8, 0.42, 0), (0.2, 0.04, 0.3), "Rouge", 0.01)


def onduleur(m):
    m.boite((0, 1.1, 0), (1.0, 2.2, 2.6), "Sombre", 0.06)
    m.boite((0, 1.6, -1.31), (0.7, 0.5, 0.02), "Noir", 0)
    m.cylindre((0, 0.7, -1.31), 0.12, 0.03, "z", "LueurVert", 12)


def support_casque(m):
    m.boite((0, 0.07, 0), (1.3, 0.14, 1.3), "Bois", 0.04)
    m.boite((0, 1.45, 0.3), (0.35, 2.7, 0.2), "Bois", 0.04)
    m.boite((0, 2.72, -0.05), (0.9, 0.2, 0.9), "Bois", 0.06)


def repose_pieds(m):
    mat = Matrix.Translation(vb((0, 0.5, 0))) @ Matrix.Rotation(math.radians(-12), 4, "X") @ Matrix.Diagonal((4.5, 3.3, 0.3, 1))
    m.boite(None, None, "Sombre", matrice=mat)
    m.boite((0, 0.2, 1.3), (4.3, 0.4, 0.3), "Noir", 0.04)
    m.boite((0, 0.1, -1.3), (4.3, 0.2, 0.3), "Noir", 0.04)


def repose_poignets(m):
    m.boite((0, 0.12, 0), (4.4, 0.24, 0.9), "Sombre", 0.1)


def goulotte(m):
    m.boite((0, -0.4, 0), (8.0, 0.06, 1.25), "Noir", 0.01)
    for z in (-0.6, 0.6):
        m.boite((0, -0.1, z), (8.0, 0.6, 0.05), "Noir", 0.01)
    for x in (-3.5, 3.5):
        m.boite((x, -0.05, 0), (0.3, 0.7, 0.2), "Metal", 0.02)


def rehausse(m):
    m.boite((0, 0.95, 0), (4.7, 0.1, 2.6), "Sombre", 0.02)
    for cote in (-1, 1):
        m.boite((cote * 2.25, 0.45, 0), (0.1, 0.9, 2.6), "Sombre", 0.02)
    m.boite((0, 0.3, 0.1), (4.2, 0.5, 2.2), "Noir", 0.03)
    m.boite((0, 0.3, -1.02), (1.2, 0.08, 0.05), "Metal", 0.01)


def hub(m):
    m.boite((0, 0.07, 0), (1.25, 0.14, 0.5), "Metal", 0.03)
    for k in range(4):
        m.boite((-0.4 + k * 0.27, 0.07, -0.26), (0.14, 0.06, 0.02), "Noir", 0)


def tableau_perfore(m):
    m.boite((0, 0, -0.06), (7.6, 5.6, 0.12), "Clair", 0.04)
    for x in range(-17, 18, 2):
        for y in range(-12, 13, 2):
            m.cylindre((x * 0.2, y * 0.2, -0.125), 0.035, 0.01, "z", "Sombre", 6)
    # Une tablette, un pot a crayons et deux crochets
    m.boite((-2.0, -1.2, -0.6), (2.6, 0.08, 1.0), "Clair", 0.02)
    m.cylindre((-2.6, -0.75, -0.6), 0.3, 0.8, "y", "Principal", 16)
    for x in (1.2, 2.4):
        m.tube((x, 1.0, -0.12), (x, 0.9, -0.6), 0.04, "Metal", 6)


def plante(m, grande=True):
    if grande:
        m.cylindre((0, 1.0, 0), 1.05, 2.0, "y", "Clair", 28)
        m.cylindre((0, 2.02, 0), 0.95, 0.04, "y", "Bois", 24)
        for k in range(7):
            a = 2 * math.pi * k / 7 + 0.3
            pied = (0.35 * math.cos(a), 2.0, 0.35 * math.sin(a))
            haut = (0.9 * math.cos(a + 0.4), 10.5 + 1.2 * math.sin(k * 2.1) + (5.5 if k % 2 == 0 else 2.5), 0.9 * math.sin(a + 0.4))
            m.tube(pied, haut, 0.06, "Feuille", 6)
            for j in range(6):
                t = 0.35 + 0.11 * j
                c = tuple(pied[i] + (haut[i] - pied[i]) * t for i in range(3))
                b = 2 * math.pi * (j * 0.37 + k * 0.21)
                _ellipsoide(m, (c[0] + 0.55 * math.cos(b), c[1] + 0.25, c[2] + 0.55 * math.sin(b)), (0.7, 0.12, 0.2), "Feuille", 8)
    else:
        # Trois petits pots de plantes en briques
        for k, x in enumerate((-0.8, 0, 0.8)):
            m.boite((x, 0.25, 0), (0.6, 0.5, 0.6), ("Principal", "Clair", "Bois")[k], 0.04)
            for j in range(4):
                a = 2 * math.pi * j / 4 + k
                m.boite((x + 0.16 * math.cos(a), 0.75 + 0.12 * j, 0.16 * math.sin(a)), (0.2, 0.5, 0.2), ("Feuille", "Rouge", "Feuille")[k], 0.03)


def etagere(m):
    m.boite((0, 0, -1.3), (11.0, 0.5, 2.6), "Bois", 0.04)
    x = -4.6
    for k in range(9):
        l = 0.3 + 0.12 * (k % 3)
        h = 1.9 + 0.3 * ((k * 7) % 4)
        m.boite((x + l / 2, 0.25 + h / 2, -1.2), (l, h, 1.5), ("Principal", "Clair", "Rouge", "Sombre")[k % 4], 0.02)
        x += l + 0.03
    m.boite((2.6, 0.75, -1.3), (1.4, 1.0, 1.0), "Sombre", 0.05)


def caisson_tiroirs(m):
    m.boite((0, 3.5, 0), (3.6, 7.0, 5.8), "Clair", 0.05)
    for k in range(5):
        m.boite((0, 0.9 + k * 1.32, -2.92), (3.3, 1.2, 0.05), "Clair", 0.03)
        m.boite((0, 1.35 + k * 1.32, -2.96), (1.0, 0.08, 0.04), "Sombre", 0.01)


def cadre(m):
    m.boite((0, 0, -0.1), (5.2, 7.2, 0.2), "Noir", 0.04)
    m.boite((0, 0, -0.21), (4.4, 6.4, 0.02), "Clair", 0)
    m.boite((0, 0.3, -0.225), (3.4, 4.0, 0.02), "Affiche", 0)
    m.boite((0, -2.4, -0.225), (2.4, 0.25, 0.02), "Sombre", 0)


def ecran_pixels(m):
    m.boite((0, 1.4, 0), (2.6, 2.6, 0.35), "Noir", 0.06)
    for i in range(8):
        for j in range(8):
            if (i * 3 + j * 5 + i * j) % 3 == 0:
                m.boite((-0.98 + i * 0.28, 0.42 + j * 0.28, -0.185), (0.22, 0.22, 0.02), ("LueurA", "LueurB", "LueurC")[(i + j) % 3], 0)
    m.boite((0, 0.06, 0.3), (1.2, 0.12, 0.8), "Noir", 0.03)


def ecran_ultrawide(m):
    """Moniteur incurve 34-49 pouces OLED pour Mon Setup (pose sur son pied V, courbure 1800R, halo arriere)."""
    segments = 9
    largeur_tot = 8.6
    hauteur = 3.55
    rayon = 17.0
    bas = 1.45
    yc = bas + hauteur / 2
    pas_angle = (largeur_tot / rayon) / segments
    l_seg = largeur_tot / segments + 0.03
    for i in range(segments):
        a = (i - (segments - 1) / 2) * pas_angle
        sx = math.sin(a) * rayon
        sz = (math.cos(a) - 1.0) * rayon
        rot = Matrix.Rotation(-a, 4, "Z")
        # Coque arriere ultra-fine
        mat_coque = Matrix.Translation(vb((sx, yc, sz))) @ rot @ Matrix.Diagonal((l_seg + 0.04, 0.18, hauteur + 0.14, 1))
        m.boite(None, None, "Noir", biseau=0, matrice=mat_coque)
        # Dalle OLED incurvee
        dz = -0.11
        dx_d, dz_d = sx + math.sin(a) * dz, sz + math.cos(a) * dz
        mat_dalle = Matrix.Translation(vb((dx_d, yc, dz_d))) @ rot @ Matrix.Diagonal((l_seg, 0.03, hauteur, 1))
        m.boite(None, None, "DalleSetup", biseau=0, matrice=mat_dalle)
        # Bandeau lumineux d'ambiance arriere
        if 2 <= i <= 6:
            dx_l, dz_l = sx + math.sin(a) * 0.11, sz + math.cos(a) * 0.11
            mat_led = Matrix.Translation(vb((dx_l, yc, dz_l))) @ rot @ Matrix.Diagonal((l_seg * 0.9, 0.03, 0.12, 1))
            m.boite(None, None, "Retro", biseau=0, matrice=mat_led)
    # Colonne et pied en V aluminium brosse
    m.boite((0, yc * 0.52, 0.45), (0.48, yc, 0.24), "Metal", 0.03)
    m.boite((0, 0.08, 0.4), (0.9, 0.16, 0.85), "Metal", 0.03)
    for cote in (-1, 1):
        m.tube((0, 0.08, 0.4), (cote * 2.2, 0.08, -0.75), 0.11, "Metal", 12)


def streamdeck(m):
    """Controleur de stream incline a 15 touches LCD lumineuses + 4 encodeurs rotatifs."""
    # Socle leste
    m.boite((0, 0.08, 0.08), (1.42, 0.16, 1.05), "Sombre", 0.04)
    # Corps principal incline a 40 degres vers l'utilisateur
    inclinaison = Matrix.Rotation(math.radians(40), 4, "X")
    base_mat = Matrix.Translation(vb((0, 0.56, 0.0))) @ inclinaison
    m.boite(None, None, "Principal", biseau=0, matrice=base_mat @ Matrix.Diagonal((1.46, 0.26, 1.02, 1)))
    m.boite(None, None, "Noir", biseau=0, matrice=base_mat @ Matrix.Translation((0, 0.135, 0)) @ Matrix.Diagonal((1.36, 0.02, 0.90, 1)))
    # Grille 5x3 de touches LCD lumineuses
    couleurs = ("LueurA", "LueurB", "LueurC", "Retro")
    for r in range(3):
        for c in range(5):
            kx = -0.48 + c * 0.24
            kz = 0.24 - r * 0.24
            km = base_mat @ Matrix.Translation((kx, 0.165, kz)) @ Matrix.Diagonal((0.18, 0.045, 0.18, 1))
            m.boite(None, None, couleurs[(r * 5 + c) % len(couleurs)], biseau=0, matrice=km)
    # 4 molettes aluminium en bas (facon Stream Deck+)
    for k in range(4):
        kx = -0.42 + k * 0.28
        km = base_mat @ Matrix.Translation((kx, 0.18, -0.37)) @ AXES["z"]
        m.cylindre(None, 0.075, 0.11, None, "Metal", 16, matrice=km)


def bras_micro(m):
    """Bras de micro articule de broadcast (pince bureau, double pantographe, suspension araignee, micro dynamique XLR)."""
    # Pince sur le bord du plateau
    m.boite((0, 0.12, 0), (0.68, 0.24, 0.68), "Sombre", 0.03)
    m.cylindre((0, 0.45, 0), 0.14, 0.48, "y", "Metal", 16)
    # Segment inferieur double tube + articulation coude
    p0, p1, p2, p3 = (0, 0.65, 0), (-0.25, 2.85, 0.55), (0.35, 4.15, -1.05), (0.45, 3.65, -1.75)
    for dz in (-0.06, 0.06):
        m.tube((p0[0], p0[1], p0[2] + dz), (p1[0], p1[1], p1[2] + dz), 0.042, "Principal", 10)
    m.sphere(p1, 0.14, "Metal")
    for dy in (-0.05, 0.05):
        m.tube((p1[0], p1[1] + dy, p1[2]), (p2[0], p2[1] + dy, p2[2]), 0.038, "Principal", 10)
    m.sphere(p2, 0.12, "Metal")
    m.tube(p2, p3, 0.05, "Metal", 10)
    # Etrier en U + corps micro broadcast dynamique (style SM7B / Wave)
    m.anneau((p3[0], p3[1] - 0.18, p3[2] - 0.25), 0.34, 0.29, 0.06, "z", "Sombre", 24)
    m.tube((p3[0], p3[1] - 0.18, p3[2] + 0.35), (p3[0], p3[1] - 0.22, p3[2] - 0.85), 0.22, "Noir", 20)
    _ellipsoide(m, (p3[0], p3[1] - 0.23, p3[2] - 0.95), (0.25, 0.25, 0.32), "Sombre", 16)
    m.anneau((p3[0], p3[1] - 0.20, p3[2] - 0.42), 0.235, 0.215, 0.04, "z", "Retro", 24)


def hexagones_led(m):
    """Composition murale studio de 11 hexagones LED biseautes 3D avec bordure sombre et diffuseur lumineux."""
    r = 1.28
    places = [(-3, 0), (-2, 1), (-2, -1), (-1, 0), (0, 1), (0, -1), (1, 0), (2, 1), (2, -1), (3, 0), (0, 0)]
    for k, (cx, cy) in enumerate(places):
        x = cx * r * 0.86
        y = cy * r * 0.98 + (0.0 if cx % 2 == 0 else r * 0.12)
        centre_cadre = (x, y, -0.07)
        mat_cadre = Matrix.Translation(vb(centre_cadre)) @ AXES["z"] @ Matrix.Rotation(math.pi / 6, 4, "Z")
        bmesh.ops.create_cone(m.bm, cap_ends=True, cap_tris=False, segments=6, radius1=r * 0.50, radius2=r * 0.47, depth=0.14, matrix=mat_cadre)
        m._marquer("Noir", lambda f: False)
        centre_led = (x, y, -0.145)
        mat_led = Matrix.Translation(vb(centre_led)) @ AXES["z"] @ Matrix.Rotation(math.pi / 6, 4, "Z")
        bmesh.ops.create_cone(m.bm, cap_ends=True, cap_tris=False, segments=6, radius1=r * 0.43, radius2=r * 0.41, depth=0.04, matrix=mat_led)
        m._marquer(("LueurA", "LueurB", "LueurC")[k % 3], lambda f: False)


def interface_audio(m):
    """Interface audio USB/XLR et DAC studio de bureau (aluminium brosse, potentiometre volume LED, 2 entrees XLR, VU-metre)."""
    # Boitier aluminium brosse
    m.boite((0, 0.30, 0), (2.15, 0.58, 1.32), "Principal", 0.05)
    m.boite((0, 0.30, -0.665), (2.06, 0.50, 0.025), "Noir", 0.01)
    # 2 prises combo XLR/TRS a gauche
    for ix in (-0.72, -0.26):
        m.cylindre((ix, 0.30, -0.68), 0.15, 0.04, "z", "Metal", 20)
        m.cylindre((ix, 0.30, -0.702), 0.10, 0.02, "z", "Sombre", 16)
        m.cylindre((ix, 0.48, -0.69), 0.075, 0.09, "z", "Sombre", 16)
        m.anneau((ix, 0.48, -0.685), 0.098, 0.078, 0.015, "z", "LueurVert", 20)
    # Gros potentiometre de monitoring central + anneau lumineux
    m.cylindre((0.42, 0.32, -0.72), 0.17, 0.14, "z", "Metal", 28)
    m.anneau((0.42, 0.32, -0.682), 0.21, 0.18, 0.018, "z", "LueurA", 28)
    # VU-metre LED 5 segments + sortie casque a droite
    for k in range(5):
        m.boite((0.06, 0.14 + k * 0.08, -0.682), (0.09, 0.045, 0.015), "LueurVert" if k < 4 else "LueurA", 0)
    m.cylindre((0.82, 0.24, -0.685), 0.06, 0.04, "z", "Metal", 14)
    # Pieds anti-derapants
    for px in (-0.85, 0.85):
        for pz in (-0.45, 0.45):
            m.cylindre((px, 0.015, pz), 0.09, 0.03, "y", "Noir", 12)


def panneaux_acoustiques(m):
    """Ensemble mural de 6 panneaux acoustiques en feutre gris anthracite et lamelles bois."""
    for ix in range(3):
        for iy in range(2):
            cx = (ix - 1) * 3.1
            cy = (iy - 0.5) * 3.1
            m.boite((cx, cy, -0.10), (2.75, 2.75, 0.18), "Sombre", 0.05)
            # Relief acoustique en lamelles bois ou vagues
            for k in range(5):
                if (ix + iy) % 2 == 0:
                    m.boite((cx - 1.0 + k * 0.5, cy, -0.22), (0.24, 2.45, 0.10), "Bois", 0.02)
                else:
                    m.boite((cx, cy - 1.0 + k * 0.5, -0.22), (2.45, 0.24, 0.10), "Principal", 0.02)


MODELES_SETUP = {
    "setup-bureau-105": (bureau, (10.5, 5.0)), "setup-bureau-140": (bureau, (14.0, 6.0)), "setup-bureau-160": (bureau, (16.0, 8.0)),
    "setup-bureau-debout": (bureau, (16.0, 8.0, 7.4, True)), "setup-bureau-angle": (bureau_angle, ()),
    "setup-chaise-base": (chaise_base, ()), "setup-chaise-base-tabouret": (chaise_base, (True,)),
    "setup-chaise-simple": (chaise_assise, ("simple",)), "setup-chaise-ergo": (chaise_assise, ("ergo",)),
    "setup-chaise-ergo-tete": (chaise_assise, ("ergo", True)), "setup-chaise-gaming": (chaise_assise, ("gaming",)),
    "setup-chaise-tabouret": (chaise_assise, ("tabouret",)),
    "setup-clavier-100": (clavier, (4.4,)), "setup-clavier-tkl": (clavier, (3.6,)), "setup-clavier-75": (clavier, (3.2,)),
    "setup-clavier-65": (clavier, (3.1, 1.1, 5)),
    "setup-souris": (souris, ()), "setup-souris-verticale": (souris, (True,)),
    "setup-casque": (casque, ()), "setup-casque-micro": (casque, (True,)),
    "setup-micro": (micro, ()), "setup-micro-xlr": (micro, (True,)), "setup-webcam": (webcam, ()),
    "setup-enceinte": (enceinte, ()), "setup-enceinte-studio": (enceinte, (True,)), "setup-caisson-basses": (caisson_basses, ()),
    "setup-manette": (manette, ()), "setup-bras": (bras_ecran, ()), "setup-bras-double": (bras_ecran, (True,)),
    "setup-lampe": (lampe, ()), "setup-barre-ecran": (barre_ecran, ()), "setup-panneaux": (panneaux, ()), "setup-projecteur": (projecteur, ()),
    "setup-multiprise": (multiprise, ()), "setup-onduleur": (onduleur, ()), "setup-support-casque": (support_casque, ()),
    "setup-repose-pieds": (repose_pieds, ()), "setup-repose-poignets": (repose_poignets, ()), "setup-goulotte": (goulotte, ()),
    "setup-rehausse": (rehausse, ()), "setup-hub": (hub, ()), "setup-tableau-perfore": (tableau_perfore, ()),
    "setup-plante": (plante, ()), "setup-plantes-briques": (plante, (False,)), "setup-etagere": (etagere, ()),
    "setup-caisson-tiroirs": (caisson_tiroirs, ()), "setup-cadre": (cadre, ()), "setup-ecran-pixels": (ecran_pixels, ()),
    # Nouveaux props 3D V5
    "setup-ecran-ultrawide": (ecran_ultrawide, ()), "setup-streamdeck": (streamdeck, ()),
    "setup-bras-micro": (bras_micro, ()), "setup-hexagones-led": (hexagones_led, ()),
    "setup-interface-audio": (interface_audio, ()), "setup-panneaux-acoustiques": (panneaux_acoustiques, ()),
}


# Cle du modele -> (fonction, arguments). Les cles sont celles de Piece.CleModele() dans Unity.
MODELES = {"alim": (alimentation, ()), "cm-atx": (carte_mere, (True,)), "cm-matx": (carte_mere, (False,)),
           "cpu-amd": (processeur, (False,)), "cpu-intel": (processeur, (True,)),
           "refroid-tour": (ventirad, ("tour",)), "refroid-double": (ventirad, ("double",)),
           "refroid-double-pro": (ventirad, ("double-pro",)), "refroid-bas": (ventirad, ("bas",)),
           "ram-2": (memoire, (2,)), "ram-4": (memoire, (4,)), "ssd": (ssd, ()),
           "hdd": (disque_dur, ()), "ssd-sata": (ssd_sata, ()),
           "wifi": (carte_extension, (True,)), "reseau": (carte_extension, (False,)),
           # Nouveaux modeles PC V5
           "boitier-panoramique": (boitier_panoramique, (4.7,)),
           "boitier-panoramique-52": (boitier_panoramique, (5.2,)),
           "vitre-panoramique": (vitre_panoramique, (4.7,)),
           "vitre-panoramique-52": (vitre_panoramique, (5.2,)),
           "boitier-compact": (boitier_compact, (4.3,)),
           "vitre-compact": (vitre, (4.3,)),
           "gpu-flagship": (carte_graphique_flagship, ())}
for h in HAUTEURS_BOITIER:
    cle = str(round(h * 10))
    MODELES["boitier-" + cle] = (boitier, (h, False))
    MODELES["boitier-" + cle + "-plein"] = (boitier, (h, True))
    for radiateur in (240, 360, 420):
        MODELES[f"refroid-aio{radiateur}-{cle}"] = (watercooling, (radiateur, h))
        MODELES[f"refroid-aio{radiateur}e-{cle}"] = (watercooling, (radiateur, h, True))
    for nombre in (2, 3):
        MODELES[f"ventilos-{nombre}-{cle}"] = (ventilateurs_haut, (nombre, h))
    MODELES["vitre-" + cle] = (vitre, (h,))
for longueur in (220, 240, 250, 270, 300, 305, 320, 330, 340):
    MODELES[f"gpu-{longueur}"] = (carte_graphique, (longueur,))
for pouces in (24, 27, 32, 34):
    MODELES[f"ecran-{pouces}"] = (ecran, (pouces,))
MODELES["decor"] = (decor, ())
MODELES.update(MODELES_SETUP)


def principal():
    dossier = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
    os.makedirs(dossier, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # On repart d'un dossier propre : un modele dont la piece a disparu ne doit pas rester.
    for fichier in os.listdir(dossier) if len(sys.argv) == sys.argv.index("--") + 2 else ():
        if fichier.endswith(".fbx") and fichier[:-4] not in MODELES:
            os.remove(os.path.join(dossier, fichier))
            meta = os.path.join(dossier, fichier + ".meta")
            if os.path.exists(meta):
                os.remove(meta)
    # Sans autre argument, tout est refait ; sinon seulement les modeles nommes apres le dossier.
    seuls = sys.argv[sys.argv.index("--") + 2:]
    inconnus = [n for n in seuls if n not in MODELES]
    if inconnus:
        raise SystemExit("modeles inconnus : " + ", ".join(inconnus))
    total = 0
    for nom in sorted(MODELES):
        if seuls and nom not in seuls:
            continue
        fabrique, arguments = MODELES[nom]
        modele = Modele(nom)
        fabrique(modele, *arguments)
        total += modele.exporter(dossier)
    print(f"[modeles] {len(seuls) if seuls else len(MODELES)} modeles, {total} faces au total")


principal()
