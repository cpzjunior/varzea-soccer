"""Draws the sprites of the game: smooth cartoon shapes, posed by code, written as PNG and JSON.

Usage: pip install numpy pillow
       python scripts/build-sprites.py [output folder]
Default output: src/VarzeaSoccer/Content/Sprites, and the icon of the game in src/VarzeaSoccer

Every figure is a list of simple shapes (ellipses, capsules, polygons) drawn from back to front.
Each shape gets an outline, a shadow at the bottom right and a light at the top left, always
measured on the screen: a player who spins in the air is still lit from the same side.

The game has to paint the same drawing with any kit, skin and hair, so a sprite is not stored
as colors. The PNG has three bands, one above the other, and every pixel of the game is

    band 1 + kit * band2.red + skin * band2.green + hair * band2.blue      (color)
    band3.red                                                              (opacity)
    band3.green                                                            (where the shirt number goes)
    band3.blue                                                             (the boot that may get lost: one more paint)

which works for smooth edges too, because each pixel is a weighted sum of what it covers.
Change the drawings here, never in the output files: the next run overwrites them.
"""

import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
FONT = ROOT / "src/VarzeaSoccer/Content/Fonts/ArchivoBlack-Regular.ttf"
OUTPUT = ROOT / "src/VarzeaSoccer/Content/Sprites"

# Shapes are drawn this many times larger and then averaged: that is where the smooth edges come from.
ZOOM = 8
COLUMNS = 12


def rgb(text):
    return np.array([int(text[i:i + 2], 16) for i in (1, 3, 5)], float)


def fixed(color):
    """A tone that never changes: three color channels and no paint."""
    return np.concatenate([rgb(color) if isinstance(color, str) else np.array(color, float), [0, 0, 0, 0]])


def mix(a, b, t):
    return a + (b - a) * t


INK, SHADE, GLOW = fixed([22, 10, 48]), fixed([40, 10, 80]), fixed([255, 248, 220])


def ramp(base):
    """Outline, shadow, base and light of a material. Works for fixed colors and for paint."""
    base = fixed(base) if isinstance(base, str) else base
    return {"o": mix(base, INK, 0.76), "d": mix(base, SHADE, 0.32), "b": base, "l": mix(base, GLOW, 0.32)}


def paint(channel):
    tone = np.zeros(7)
    tone[3 + channel] = 1
    return tone


KIT, SKIN, HAIR, LOOSE_BOOT = ramp(paint(0)), ramp(paint(1)), ramp(paint(2)), ramp(paint(3))
WHITE, EYE = fixed("#fffaf2"), fixed("#221628")
SOCK, BOOT, GLOVE = ramp("#eeeaf2"), ramp("#d83a34"), ramp("#f2f0f4")


def far(material):
    """The limb on the other side of the body is one tone darker."""
    return {"o": material["o"], "d": mix(material["d"], material["o"], 0.25), "b": material["d"], "l": mix(material["d"], material["b"], 0.5)}


class Canvas:
    """Coordinates are in game pixels; turn rotates the drawing around a point."""

    def __init__(self, size, turn=0.0, about=(0, 0), move=(0, 0), line=0.95):
        self.size, self.line, self.turn = size, line, turn
        width, height = size
        y, x = np.mgrid[0:height * ZOOM, 0:width * ZOOM]
        x = (x + 0.5) / ZOOM - about[0] - move[0]
        y = (y + 0.5) / ZOOM - about[1] - move[1]
        cos, sin = math.cos(turn), math.sin(turn)
        self.x, self.y = x * cos + y * sin + about[0], -x * sin + y * cos + about[1]
        self.about, self.move = about, move
        self.color = np.zeros((height * ZOOM, width * ZOOM, 7))
        self.alpha = np.zeros((height * ZOOM, width * ZOOM), bool)
        self.shirt = np.zeros_like(self.alpha)
        self.number = None

    # Shapes: each one returns the set of points it covers.
    def ellipse(self, cx, cy, rx, ry, power=2.0):
        return np.abs((self.x - cx) / rx) ** power + np.abs((self.y - cy) / ry) ** power <= 1

    def capsule(self, x1, y1, x2, y2, r1, r2=None):
        r2 = r1 if r2 is None else r2
        dx, dy = x2 - x1, y2 - y1
        t = np.clip(((self.x - x1) * dx + (self.y - y1) * dy) / (dx * dx + dy * dy + 1e-6), 0, 1)
        return np.hypot(self.x - x1 - dx * t, self.y - y1 - dy * t) <= r1 + (r2 - r1) * t

    def polygon(self, *points):
        inside = np.zeros_like(self.alpha)
        for i, (a, b) in enumerate(points):
            c, d = points[i - 1]
            if b != d:
                inside ^= ((b > self.y) != (d > self.y)) & (self.x < (c - a) * (self.y - b) / (d - b) + a)
        return inside

    def shifted(self, area, dx, dy):
        dx, dy = round(dx * ZOOM), round(dy * ZOOM)
        height, width = area.shape
        result = np.zeros_like(area)
        result[max(0, -dy):height - max(0, dy), max(0, -dx):width - max(0, dx)] = \
            area[max(0, dy):height - max(0, -dy), max(0, dx):width - max(0, -dx)]
        return result

    def part(self, area, material, shade=(2.0, 2.4), light=(1.4, 1.6), line=True, clip=None):
        """Draws a shape with outline, light and shadow."""
        if clip is not None:
            area = area & clip
        inner = area
        if line:
            for i in range(12):
                angle = i * math.tau / 12
                inner = inner & self.shifted(area, math.cos(angle) * self.line, math.sin(angle) * self.line)
        self.color[area] = material["o"] if line else material["b"]
        self.color[inner] = material["b"]
        if light:
            self.color[inner & ~self.shifted(inner, -light[0], -light[1]) & self.shifted(inner, 3, 3)] = material["l"]
        if shade:
            self.color[inner & ~self.shifted(area, *shade)] = material["d"]
        self.alpha |= area
        self.shirt &= ~area
        return area

    def fill(self, area, tone, clip=None, keep_shirt=False):
        """Draws a flat shape: eyes, mouths, folds."""
        if clip is not None:
            area = area & clip
        self.color[area] = tone
        self.alpha |= area
        if not keep_shirt:
            self.shirt &= ~area
        return area

    def bands(self):
        """Averages the large drawing down to the size of the game."""
        width, height = self.size

        def small(values):
            return values.reshape(height, ZOOM, width, ZOOM, -1).mean(axis=(1, 3))

        color = small(self.color * self.alpha[..., None])
        color[..., 3:] *= 255
        coverage = small(self.alpha[..., None].astype(float))[..., 0] * 255
        shirt = small(self.shirt[..., None].astype(float))[..., 0] * 255
        extra = np.dstack([coverage, shirt, color[..., 6]])
        return [np.clip(np.rint(band), 0, 255).astype(np.uint8) for band in (color[..., :3], color[..., 3:6], extra)]


SHEETS = {}


def write(name, pivot, animations):
    """Saves the frames side by side, in rows of COLUMNS."""
    frames = [canvas for _, canvases in animations.values() for canvas in canvases]
    width, height = frames[0].size
    rows = (len(frames) + COLUMNS - 1) // COLUMNS
    columns = min(COLUMNS, len(frames))
    sheet = np.zeros((rows * height * 3, columns * width, 3), np.uint8)
    numbers = []
    for i, canvas in enumerate(frames):
        left, top = i % COLUMNS * width, i // COLUMNS * height
        for band, pixels in enumerate(canvas.bands()):
            y = band * rows * height + top
            sheet[y:y + height, left:left + width] = pixels
        numbers.append([round(value, 2) for value in canvas.number] if canvas.number else None)

    first, table = 0, {}
    for animation, (fps, canvases) in animations.items():
        table[animation] = {"fps": fps, "first": first, "count": len(canvases)}
        first += len(canvases)

    document = {"name": name, "size": [width, height], "pivot": list(pivot), "columns": columns, "rows": rows, "animations": table}
    if any(numbers):
        document["numbers"] = numbers
    OUTPUT.mkdir(parents=True, exist_ok=True)
    Image.fromarray(sheet, "RGB").save(OUTPUT / f"{name}.png")
    (OUTPUT / f"{name}.json").write_text(json.dumps(document, indent=1) + "\n", encoding="utf-8")
    SHEETS[name] = document


# ---------------------------------------------------------------------------------------------
# People.

MAN = (92, 84)
CENTER = (46, 46)
FEET = (46, 74)

BODIES = {
    "player": {"belly": 8.8, "chest": 7.2, "tall": 0.0, "limb": 3.0, "hair": "crop", "moustache": True},
    "player_thin": {"belly": 6.2, "chest": 6.0, "tall": 2.4, "limb": 2.5, "hair": "curls"},
    "player_short": {"belly": 7.4, "chest": 6.6, "tall": -2.6, "limb": 2.9, "hair": "mullet"},
    "keeper": {"belly": 7.8, "chest": 7.4, "tall": 1.0, "limb": 3.0, "hair": "cap", "moustache": True},
    "invader": {"belly": 9.8, "chest": 7.4, "tall": -1.0, "limb": 3.1, "hair": "crop", "moustache": True},
}


def boot(c, x, y, angle, material=BOOT):
    cos, sin = math.cos(angle), math.sin(angle)

    def at(u, v):
        return x + u * cos - v * sin, y + u * sin + v * cos

    c.part(c.polygon(*[at(*p) for p in ((-3.4, -2.8), (1.6, -3.0), (3.6, -1.4), (7, -0.8), (8.4, 0.9), (8.0, 2.8), (-3.6, 2.8))]), material, (0, 1.4), (1, 1.1))
    for u in (1.5, 3.3):
        c.fill(c.capsule(*at(u, -2.0), *at(u + 1.2, -0.6), 0.45), mix(material["b"], WHITE, 0.8))


def face(c, x, y, mood, mouth_drop=0.0):
    """Two eyes, two brows and a mouth. Only the mood changes them."""
    if mood == "dizzy":
        for eye in (x + 1.2, x + 7.6):
            for side in (-1, 1):
                c.fill(c.capsule(eye - 1.6, y + 1.8 - 1.8 * side, eye + 1.6, y + 1.8 + 1.8 * side, 0.55), EYE)
    else:
        wide = 1.18 if mood in ("shout", "scared") else 1
        for eye, size in ((x + 1.2, 1.0), (x + 7.8, 0.88)):
            c.fill(c.ellipse(eye, y + 2.0, 1.85 * size, 2.75 * wide), EYE)
            c.fill(c.ellipse(eye - 0.5, y + 0.8, 0.75, 0.95), WHITE)
            side = 1 if size == 1 else -1
            tilt = {"effort": 1.0, "shout": -0.5, "scared": -0.9, "happy": -0.2}.get(mood, 0) * side
            lift = 0.8 if mood in ("shout", "scared", "happy") else 0
            c.fill(c.capsule(eye - 2.0, y - 2.6 - tilt - lift, eye + 2.0, y - 2.6 + tilt - lift, 0.6), HAIR["o"])

    mouth_x, mouth_y = x + 4.4, y + 6.8 + mouth_drop
    if mood in ("shout", "happy"):
        mouth = c.fill(c.ellipse(mouth_x, mouth_y - 0.4, 3.2, 3.0) & (c.y > mouth_y - 1.0), fixed("#7a1c2c"))
        c.fill(c.ellipse(mouth_x, mouth_y + 2.4, 2.2, 1.5), fixed("#ee6a6a"), mouth)
        c.fill(c.ellipse(mouth_x, mouth_y - 1.2, 2.5, 0.75), WHITE, mouth)
    elif mood in ("scared", "dizzy"):
        c.fill(c.ellipse(mouth_x, mouth_y + 0.6, 1.5, 1.7), fixed("#7a1c2c"))
    elif mood == "effort":
        c.fill(c.capsule(mouth_x - 2.4, mouth_y + 0.5, mouth_x + 2.2, mouth_y, 1.15), EYE)
        c.fill(c.capsule(mouth_x - 2.2, mouth_y + 0.5, mouth_x + 2.0, mouth_y, 0.55), WHITE)
    else:
        c.fill(c.ellipse(mouth_x, mouth_y - 0.8, 2.7, 2.0) & (c.y > mouth_y - 0.3) & ~c.ellipse(mouth_x, mouth_y - 1.5, 2.5, 1.8), SKIN["o"])


def head(c, x, y, mood, hair="crop", moustache=False, cap=KIT):
    """Skull, hair, ear and face. The hair stops at the ear, or it looks like a helmet."""
    if hair == "mullet":
        c.part(c.polygon((x - 13, y - 2), (x - 3, y - 2), (x - 5, y + 13), (x - 9, y + 11.6), (x - 11.4, y + 14.6), (x - 13.6, y + 11), (x - 16, y + 12)), HAIR, (1.4, 1.4), (1.2, 1.2))
    c.part(c.ellipse(x, y, 12.4, 11.3, 2.3), SKIN, (2.6, 2.6), (1.7, 1.7))

    # The fringe is a row of locks; the sideburn goes down to the ear.
    face_area = c.polygon((x - 5.4, y + 20), (x - 5.4, y + 1.4), (x - 4.2, y - 2.6), (x - 1.6, y - 5.8), (x + 0.4, y - 3.8), (x + 3.4, y - 6.6),
                          (x + 5.2, y - 4.4), (x + 8.4, y - 6.4), (x + 10, y - 3.6), (x + 20, y - 4.6), (x + 20, y + 20))
    ear_line = y + 2.4
    if hair == "curls":
        cap_area = c.ellipse(x - 0.8, y - 3, 13.4, 11.6)
        for i in range(9):
            angle = math.pi * (0.86 + i * 0.128)
            cap_area = cap_area | c.ellipse(x - 0.8 + 12.6 * math.cos(angle), y - 3 + 11.2 * math.sin(angle), 3.7, 3.7)
    else:
        cap_area = c.ellipse(x - 0.8, y - 1.2, 13.2, 11.9, 2.25)
    mane = cap_area & ~face_area & (c.y < ear_line)
    if hair == "cap":
        c.part(mane, HAIR, None, None)
        dome = c.ellipse(x - 0.4, y - 2.2, 13.6, 11.8, 2.3) & (c.y < y - 3.4)
        c.part(dome, cap, (2.4, 1.6), (2, 1.8))
        c.part(c.polygon((x + 0.5, y - 5.6), (x + 12, y - 5.8), (x + 18.4, y - 3.6), (x + 18.0, y - 1.6), (x + 8, y - 2.4), (x - 0.5, y - 2.6)), cap, (0, 1.2), (0.8, 0.8))
        c.part(c.ellipse(x - 0.6, y - 13.8, 1.6, 1.1), cap, None, None)
    else:
        if hair == "crop":
            mane = mane | c.polygon((x - 1.6, y - 11.4), (x + 3.4, y - 15.6), (x + 4.4, y - 10.6)) | c.polygon((x - 6, y - 10.4), (x - 3, y - 14.6), (x + 0.2, y - 11))
        c.part(mane, HAIR, (1.8, 1.6), (1.9, 1.7))
    c.part(c.ellipse(x - 6.6, y + 3.0, 2.5, 3.0), SKIN, (0.9, 0.9), None)
    c.fill(c.ellipse(x - 6.2, y + 3.2, 1.0, 1.4), SKIN["d"])
    face(c, x, y - (0.6 if moustache else 0), mood, 1.9 if moustache else 0)
    if moustache:
        c.fill(c.capsule(x + 1.4, y + 6.9, x + 3.9, y + 6.2, 0.75, 1.0) | c.capsule(x + 4.9, y + 6.2, x + 7.4, y + 6.9, 1.0, 0.75), HAIR["o"])


def man(body="player", turn=0.0, move=(0, 0), hip=(0, 0), lean=0.0, tilt=(0, 0), mood="calm", near=((-7, 6.4), (-8, 13)),
        away=((7, 6.4), (7.6, 13)), leg=((-3.6, 7), (-4.6, 14.4)), far_leg=((4, 7), (4.4, 14.4)), foot=0.0, far_foot=0.0,
        phone=False, open_hands=False):
    """
    One pose. Limbs are pairs of points: elbow and hand from the shoulders, knee and foot from
    the hips. "near" is the arm of the viewer's side.
    """
    shape = BODIES[body]
    is_keeper = body == "keeper"
    c = Canvas(MAN, turn, CENTER, move)
    limb, tall = shape["limb"], shape["tall"]
    hx, hy = 46 + hip[0], 57.4 + hip[1] - max(0, tall) * 0.3 + (1.2 if tall < 0 else 0)
    sx, sy = hx + lean, hy - 14.6 - tall
    stretch = 1 + tall * 0.02

    def draw_leg(joints, is_far, angle):
        skin, kit, sock = (far(m) if is_far else m for m in (SKIN, KIT, SOCK))
        (kx, ky), (fx, fy) = joints
        kx, ky, fx, fy = hx + kx, hy + ky * stretch, hx + fx, hy + fy * stretch
        top = hx + (3.6 if is_far else -3.4)
        c.part(c.capsule(top, hy, kx, ky, limb + 0.5, limb), skin, (1.2, 1.2), (0.9, 0.9))
        c.part(c.capsule(kx, ky, fx, fy - 1, limb, limb - 0.5), skin, (1.2, 1.2), (0.9, 0.9))

        # One sock always sits on the ankle.
        start = 0.12 if is_far else 0.56
        c.part(c.capsule(mix(kx, fx, start), mix(ky, fy - 1, start), fx, fy - 1, limb + 0.35, limb + 0.1), sock, (1.1, 1.1), (0.9, 0.9))
        boot(c, fx, fy + 0.6, angle, BOOT if is_far else LOOSE_BOOT)
        c.part(c.capsule(top, hy - 1, mix(top, kx, 0.6), mix(hy - 1, ky, 0.6), limb + 1.6, limb + 1.8), kit, (1.5, 1.6), (1.1, 1.1))

    def draw_arm(joints, is_far):
        skin, kit = (far(m) if is_far else m for m in (SKIN, KIT))
        (ex, ey), (wx, wy) = joints
        ex, ey, wx, wy = sx + ex, sy + ey, sx + wx, sy + wy
        ax, ay = sx + (shape["chest"] - 1.4) * (1 if is_far else -1), sy + 3
        hand = (far(GLOVE) if is_far else GLOVE) if is_keeper else skin
        angle = math.atan2(wy - ey, wx - ex)
        c.part(c.capsule(ax, ay, ex, ey, limb - 0.6, limb - 0.7), skin, (1, 1), (0.8, 0.8))
        c.part(c.capsule(ex, ey, wx, wy, limb - 0.7, limb - 0.9), skin, (1, 1), (0.8, 0.8))
        size = 3.5 if is_keeper else 2.9
        if open_hands:
            for spread in (-0.75, 0.0, 0.75):
                c.part(c.capsule(wx, wy, wx + (size + 1.9) * math.cos(angle + spread), wy + (size + 1.9) * math.sin(angle + spread), 1.35), hand, None, None)
            c.part(c.ellipse(wx, wy, size - 0.2, size - 0.2), hand, (1, 1), (0.8, 0.8), line=False)
        else:
            c.part(c.ellipse(wx, wy, size, size - 0.1), hand, (1, 1), (0.8, 0.8))
        c.part(c.capsule(ax, ay, mix(ax, ex, 0.85), mix(ay, ey, 0.85), limb + 0.8, limb + 0.4), kit, (1.3, 1.5), (1, 1))

    draw_arm(away, True)
    draw_leg(far_leg, True, far_foot)
    draw_leg(leg, False, foot)

    belly, chest = shape["belly"], shape["chest"]
    if belly > 8:
        # The shirt shrank in the wash.
        c.part(c.ellipse(hx + 0.6, hy - 3.0, belly - 0.5, 5.4), SKIN, (2, 2), None)
    hem = -1.6 if belly > 8 else 1.2
    torso = c.polygon((sx - chest, sy + 1.4), (sx - 3, sy - 0.2), (sx + 3.4, sy - 0.2), (sx + chest, sy + 1.4), (hx + belly, hy - 4), (hx + belly - 0.9, hy + hem), (hx - belly + 0.9, hy + hem), (hx - belly, hy - 4))
    torso |= c.ellipse(hx + 0.3, hy - 5.4, belly, 4.2) & (c.y < hy + hem)
    c.part(torso, KIT, (2.2, 2.0), (1.5, 1.5))
    c.shirt |= torso
    for x1, y1, x2, y2 in ((-belly + 2.4, -3.6, -belly + 5.2, -4.8), (belly - 2.2, -6.4, belly - 4.4, -5)):
        c.fill(c.capsule(hx + x1, hy + y1, hx + x2, hy + y2, 0.45), KIT["d"], torso, keep_shirt=True)

    middle = np.array([(sx + hx) / 2 + 0.7, (sy + hy) / 2 + (0.2 if belly > 8 else 0.9)])
    offset = middle - CENTER
    cos, sin = math.cos(turn), math.sin(turn)
    c.number = (offset[0] * cos - offset[1] * sin + CENTER[0] + move[0], offset[0] * sin + offset[1] * cos + CENTER[1] + move[1], turn)

    arm_over_head = near[1][1] < -2
    if not arm_over_head:
        draw_arm(near, False)
    c.part(c.capsule(sx + 0.4, sy + 1, sx + 1, sy - 3, 2.8), SKIN, None, None)
    head(c, sx + 1.4 + tilt[0], sy - 10.4 + tilt[1], mood, shape["hair"], shape.get("moustache", False))
    if arm_over_head:
        draw_arm(near, False)
    if phone:
        px, py = sx + near[1][0] + 1.5, sy + near[1][1] - 2.5
        c.part(c.polygon((px - 2, py - 4), (px + 2, py - 4.4), (px + 2.4, py + 3.6), (px - 1.6, py + 4)), ramp("#2c2a3a"), None, None)
        c.fill(c.polygon((px - 1, py - 3), (px + 1.1, py - 3.2), (px + 1.4, py + 2), (px - 0.7, py + 2.2)), fixed("#8ae0ff"))
    return c


def person(name):
    def pose(**options):
        return man(name, **options)

    # Two strides: contact, passing and flight for each leg.
    legs = [((8.5, 4.5), (13.5, 11)), ((6.5, 6.5), (5.5, 13)), ((0.5, 7.5), (-4.5, 13.4)), ((-3.5, 7), (-12.5, 9)), ((-1, 7.4), (-9, 5.6)), ((6, 5), (3, 10.5))]
    feet = [-0.35, 0.0, 0.45, 1.25, 1.55, 0.5]
    back_arm = [((7, 6), (12, 2)), ((7, 7), (10, 8)), ((4, 8), (4, 12)), ((-1, 8), (-4, 9)), ((4, 8), (4, 12)), ((7, 7), (10, 8))]
    front_arm = [((-9, 5), (-14, 7)), ((-8, 7), (-10, 11)), ((-5, 8), (-3, 12)), ((-2, 8), (4, 8)), ((-5, 8), (-3, 12)), ((-8, 7), (-10, 11))]
    bob = [1.4, 0.2, -1.4] * 2
    run = [pose(hip=(-1, bob[i]), lean=3.4, tilt=(1, (bob[i - 1] - bob[i]) * 0.4), mood="effort", leg=legs[i], far_leg=legs[(i + 3) % 6],
                foot=feet[i], far_foot=feet[(i + 3) % 6], near=front_arm[i], away=back_arm[i]) for i in range(6)]
    spread = dict(near=((-9, -1), (-15, -5)), away=((9, -1), (15, -5)), leg=((-6.5, 5), (-12, 10)), far_leg=((7, 5), (12.5, 9.5)), foot=0.5, far_foot=-0.4, open_hands=True)
    # Only the goalkeeper, and a certain kind of fan, flies on purpose: stretched out, up or down the screen.
    stretched = dict(near=((-7, -13), (-3, -27)), away=((10, -13), (8, -27)), leg=((-4, 7), (-6, 14)), far_leg=((4, 7), (2, 14.4)), foot=0.9, far_foot=0.8, open_hands=True)
    dives = {
        "dive_up": (1, [pose(turn=0.55, move=(0, -2), mood="effort", **stretched)]),
        "dive_down": (1, [pose(turn=2.3, move=(-4, 0), mood="scared", **stretched)]),
    } if name in ("keeper", "invader") else {}
    write(name, FEET, {
        **dives,
        "idle": (2.5, [pose(), pose(hip=(0, 0.7), tilt=(0, -0.3))]),
        "run": (13, run),
        "kick": (12, [
            pose(lean=-1, mood="effort", leg=((-6, 5), (-13.5, 6.5)), foot=1.35, far_leg=((3.5, 7), (3, 14.4)), near=((-9, 5), (-13, 9)), away=((9, 4), (14, 2))),
            pose(lean=-3, mood="shout", leg=((5.5, 4), (15, 4)), foot=-0.7, far_leg=((0.5, 7), (-0.5, 14.4)), near=((-9, 3), (-15, 1)), away=((8, -1), (13, -5)), open_hands=True),
            pose(lean=-4, mood="shout", leg=((5.5, 2), (14.5, -3)), foot=-1.15, far_leg=((0, 7), (-1, 14.4)), near=((-9, 2), (-15, -1)), away=((8, -2), (12.5, -7)), open_hands=True)]),
        "header": (1, [pose(hip=(-3, -1), lean=6, tilt=(3.5, 1), mood="effort", leg=((-4, 5), (-12, 7.5)), foot=1.35, far_leg=((2, 6.5), (-4, 11)), far_foot=1.0, near=((-9, 3), (-15, 0)), away=((9, 2), (14, -2)))]),
        "win": (8, [
            pose(hip=(0, 1.2), mood="happy", leg=((-5.5, 6), (-5.6, 13.2)), far_leg=((5.6, 6), (5.6, 13.2)), near=((-10, -1), (-13, -8)), away=((10, -1), (13, -8)), open_hands=True),
            pose(hip=(0, -3.4), mood="shout", leg=((-6, 5), (-10, 10.5)), foot=0.6, far_leg=((7, 5), (5, 11.5)), far_foot=0.3, near=((-10, -2), (-15, -7)), away=((10, -2), (15, -7)), open_hands=True),
            pose(hip=(0, -1.6), mood="shout", leg=((-7, 5), (-5.4, 11.5)), far_leg=((6.4, 5), (9.6, 10.5)), far_foot=-0.3, near=((-10, -1), (-12, -9)), away=((10, -1), (12, -9)), open_hands=True)]),
        "phone": (2, [
            pose(near=((-11, 3), (-9.5, -4.6)), phone=True, mood="happy"),
            pose(near=((-11, 3), (-9.5, -4.6)), phone=True, hip=(0, 0.7), away=((9, 5), (14, 3)), open_hands=False)]),
        "slide": (1, [pose(turn=-1.0, move=(4, 14), mood="effort", leg=((-2.5, 6), (4, 11)), foot=0.8, far_leg=((5, 7), (6, 15)), far_foot=0.9, near=((-10, 3), (-14, 7)), away=((9, -1), (13, -5)), open_hands=True)]),
        "down": (3, [
            pose(turn=math.pi / 2, move=(-4, 18), mood="dizzy", near=((-9, 1), (-13, 4)), away=((9, -1), (13, -5)), open_hands=True),
            pose(turn=math.pi / 2, move=(-4, 18), mood="dizzy", near=((-9, 2), (-13, 6)), away=((9, 1), (14, -2)), far_leg=((6, 5), (10, 12)), open_hands=True)]),
        "tumble": (16, [pose(turn=i * math.pi / 4, mood="scared" if name == "player_thin" else "shout", **spread) for i in range(8)]),
    })


# ---------------------------------------------------------------------------------------------
# Animals, the seller and the fans.

COW_WHITE, COW_BLACK, COW_PINK, COW_HORN = ramp("#f6efe8"), ramp("#3c3444"), ramp("#f2a8a4"), ramp("#ecd8a0")


def cow_pose(steps=(0, 0, 0, 0), bob=0.0, head_at=(34, -10), angry=False, tail=0.0):
    c = Canvas((116, 84), line=1.05)
    x, y = 52, 44 + bob
    for i, (at, is_far) in enumerate(((-13, True), (17, True), (-19, False), (11, False))):
        hide = far(COW_WHITE) if is_far else COW_WHITE
        ground = 72 - max(0, abs(steps[i]) - 3) * 0.6 - (1.5 if is_far else 0)
        c.part(c.capsule(x + at, y + 8, x + at + steps[i], ground - 3, 4.2, 3.4), hide, (1.6, 1), (1, 1))
        c.part(c.polygon((x + at + steps[i] - 3.8, ground - 4), (x + at + steps[i] + 3.8, ground - 4), (x + at + steps[i] + 4.4, ground), (x + at + steps[i] - 4.2, ground)), COW_BLACK, None, None)
    c.part(c.capsule(x - 27, y - 8, x - 34, y + 4 + tail, 1.3), COW_WHITE, None, None)
    c.part(c.ellipse(x - 34.6, y + 7 + tail, 2.6, 4), COW_BLACK, None, (0.8, 0.8))
    c.part(c.ellipse(x - 7, y + 14, 7, 4.6), COW_PINK, (1.4, 1.4), None)
    for teat in (-10, -5):
        c.part(c.capsule(x + teat, y + 17, x + teat, y + 19.5, 1.3), COW_PINK, None, None)
    body = c.part(c.ellipse(x, y, 29, 16.5, 2.7), COW_WHITE, (3.5, 4), (2.6, 2.6))
    inner = body & c.ellipse(x, y, 28, 15.5, 2.7)
    for cx, cy, rx, ry in ((-13, -9, 11, 8.5), (12, -3, 9, 8), (-20, 9, 6, 5), (24, 8, 5, 6)):
        c.part(c.ellipse(x + cx, y + cy, rx, ry, 2.2), COW_BLACK, (2, 2), (2, 2), line=False, clip=inner)

    hx, hy = x + head_at[0], y + head_at[1]
    c.part(c.capsule(x + 22, y - 5, hx - 4, hy + 2, 8.5, 6.5), COW_WHITE, (2, 2), None)
    for side, material in ((-1, COW_WHITE), (1, COW_BLACK)):
        c.part(c.capsule(hx + side * 7, hy - 9, hx + side * 9, hy - 15.5, 2.0, 0.9), COW_HORN, (0.8, 0.6), None)
        c.part(c.ellipse(hx + side * 13, hy - 4, 5, 2.9), material, (1, 1), None)
    skull = c.part(c.ellipse(hx, hy, 10.6, 11.4, 2.3), COW_WHITE, (2, 2), (1.6, 1.6))
    c.part(c.ellipse(hx + 7.4, hy - 4, 6.4, 7, 2.1), COW_BLACK, None, (1.4, 1.4), line=False, clip=skull & c.ellipse(hx, hy, 9.7, 10.5, 2.3))
    c.part(c.ellipse(hx + 1.6, hy + 8.4, 9.6, 6.4, 2.2), COW_PINK, (1.8, 1.8), (1.4, 1.4))
    for nostril in (-1.8, 5):
        c.fill(c.ellipse(hx + nostril, hy + 7.4, 1.2, 1.6), COW_PINK["o"])
    c.fill(c.capsule(hx - 2.4, hy + 11.8, hx + 5.4, hy + (10.8 if angry else 11.8), 0.5), COW_PINK["o"])
    for eye in (-3.6, 5.4):
        c.fill(c.ellipse(hx + eye, hy - 2.6, 2.7, 3.2), WHITE)
        c.fill(c.ellipse(hx + eye + 0.7, hy - 2.2, 1.5, 2.1), EYE)
        c.fill(c.ellipse(hx + eye + 0.2, hy - 3.2, 0.6, 0.7), WHITE)
        if angry:
            side = 1 if eye < 0 else -1
            c.fill(c.capsule(hx + eye - 3, hy - 6.6 - side * 1.5, hx + eye + 3, hy - 6.6 + side * 1.5, 1.0), COW_BLACK["o"])
        else:
            c.fill(c.ellipse(hx + eye, hy - 4.9, 2.9, 1.7), (COW_WHITE if eye < 0 else COW_BLACK)["d"])
    return c


def animals():
    write("cow", (52, 72), {
        "graze": (2, [cow_pose(head_at=(36, 14)), cow_pose(head_at=(36, 15.4), tail=-4)]),
        "stand": (1.5, [cow_pose(), cow_pose(head_at=(34, -9), tail=-4)]),
        "walk": (7, [cow_pose((-5, 5, 5, -5), 0.8), cow_pose((0, 0, 0, 0), -0.6, tail=-2), cow_pose((5, -5, -5, 5), 0.8, tail=-4), cow_pose((0, 0, 0, 0), -0.6, tail=-2)]),
        "offended": (3, [cow_pose(head_at=(33, -12), angry=True), cow_pose(head_at=(35, -11), angry=True, tail=-6)]),
    })

    fur, light = ramp("#d8924a"), ramp("#f4cc92")

    def dog_pose(back, front, dy, tail):
        c = Canvas((68, 48), line=0.95)
        x, y = 30, 28 + dy
        for at, step, is_far in ((-8, back, True), (8, front, True), (-11, back * 0.7 + 2, False), (5, front * 0.7 - 2, False)):
            leg = far(fur) if is_far else fur
            c.part(c.capsule(x + at, y + 3, x + at + step, y + 11 - abs(step) * 0.2, 2.5, 1.9), leg, (0.9, 0.9), None)
            c.part(c.ellipse(x + at + step + 0.8, y + 12 - abs(step) * 0.2, 2.6, 1.7), light, None, None)
        c.part(c.capsule(x - 13, y - 3, x - 20, y - 9 + tail, 2.3, 1.6), fur, (0.8, 0.8), None)
        c.part(c.capsule(x - 9, y, x + 9, y - 0.8, 6.6, 7.0), fur, (2, 2.2), (1.6, 1.6))
        c.part(c.ellipse(x + 11, y + 1.6, 4.6, 5), light, None, None, line=False, clip=c.capsule(x - 9, y, x + 9, y - 0.8, 5.7, 6.1))
        hx, hy = x + 17, y - 9
        c.part(c.ellipse(hx, hy, 8, 7.4, 2.2), fur, (1.8, 1.8), (1.5, 1.5))
        c.part(c.ellipse(hx + 7, hy + 2.6, 5, 3.7), light, (1, 1.2), None)
        c.part(c.ellipse(hx + 11, hy + 0.8, 1.9, 1.6), ramp("#2c2430"), None, None)
        c.part(c.capsule(hx + 6, hy + 6.4, hx + 5.4, hy + 10.4, 1.7, 2.0), ramp("#f07888"), None, None)
        c.part(c.capsule(hx - 5, hy - 4.6, hx - 8.6, hy + 2.6, 2.6, 3.0), far(fur), (0.8, 0.8), None)
        c.fill(c.ellipse(hx + 2, hy - 1.6, 1.5, 2.1), EYE)
        c.fill(c.ellipse(hx + 1.6, hy - 2.5, 0.6, 0.7), WHITE)
        return c

    write("dog", (30, 42), {"run": (14, [dog_pose(-7, 7, 1, 0), dog_pose(-2, 2, -1.5, 3), dog_pose(6, -6, 0, 5), dog_pose(2, -2, -2, 2)])})


def seller():
    white, trousers = ramp("#f4f2f6"), ramp("#4a5a86")

    def pose(step, dy):
        c = Canvas((104, 88), line=0.95)
        x, y = 26, 56 + dy
        for at, move, is_far in ((3, -step, True), (-3, step, False)):
            cloth = far(trousers) if is_far else trousers
            c.part(c.capsule(x + at, y, x + at + move, 72.4, 3.8, 3.2), cloth, (1.2, 1.2), (1, 1))
            boot(c, x + at + move, 74.6, 0)
        c.part(c.capsule(x + 5, y - 13, x + 20, y - 9, 2.4, 2.1), far(SKIN), None, None)
        c.part(c.polygon((x - 7, y - 16), (x + 7, y - 16), (x + 8.4, y + 1.6), (x - 8.4, y + 1.6)) | c.ellipse(x + 1, y - 4, 9, 6), white, (2.2, 2.2), (1.5, 1.5))
        head(c, x + 1.4, y - 26, "happy", "cap", True, white)
        c.part(c.capsule(x - 4, y - 12, x + 7, y - 6, 2.4), SKIN, (1, 1), None)
        c.part(c.capsule(x + 7, y - 6, x + 19, y - 8.4, 2.3, 2.1), SKIN, (1, 1), None)
        c.part(c.ellipse(x + 20, y - 8.6, 2.9, 2.8), SKIN, (1, 1), None)
        c.part(c.capsule(x - 4.6, y - 12.4, x + 3, y - 8.2, 3.8, 3.5), white, (1.3, 1.4), (1, 1))

        blue, pink, yellow, metal = ramp("#5cc0dc"), ramp("#f0709a"), ramp("#f8d050"), ramp("#c8c8d4")
        left, top = 50, 46
        c.part(c.capsule(left - 5, top + 2, left + 4, top + 5, 1.2), metal, None, None)
        c.part(c.capsule(left + 20, top, left + 20, top - 26, 1.3), metal, None, None)
        umbrella = c.ellipse(left + 20, top - 24, 24, 13) & (c.y < top - 23)
        c.part(umbrella, yellow, (2.4, 0), (1.8, 1.8))
        inside = c.ellipse(left + 20, top - 24, 23, 12) & (c.y < top - 24)
        for stripe in (-13, 13):
            c.fill(c.ellipse(left + 20 + stripe, top - 23, 5, 15), pink["b"], inside)
        c.fill(c.ellipse(left + 20, top - 23, 4.4, 14), pink["b"], inside)
        c.part(c.ellipse(left + 20, top - 37.6, 1.8, 1.6), pink, None, None)
        c.part(c.polygon((left, top), (left + 40, top), (left + 37, top + 20), (left + 3, top + 20)), blue, (2.4, 2.4), (1.8, 1.8))
        c.part(c.polygon((left - 1.6, top - 2), (left + 41.6, top - 2), (left + 41.6, top + 3), (left - 1.6, top + 3)), pink, (0, 1.4), None)
        c.part(c.capsule(left + 12, top + 8.6, left + 12, top + 12, 2.7), ramp("#ff9a5c"), (1, 1), (0.8, 0.8))
        c.fill(c.capsule(left + 12, top + 15, left + 12, top + 17.4, 0.75), fixed("#e8d0a0"))
        c.part(c.capsule(left + 22, top + 8.6, left + 22, top + 12, 2.7), ramp("#f4f0ff"), (1, 1), None)
        c.fill(c.capsule(left + 22, top + 15, left + 22, top + 17.4, 0.75), fixed("#e8d0a0"))
        for wheel in (9, 31):
            cx, cy = left + wheel, 71.4
            c.part(c.ellipse(cx, cy, 5.8, 5.8), ramp("#3a3646"), None, None)
            c.part(c.ellipse(cx, cy, 3.4, 3.4), metal, None, None, line=False)
            for i in range(2):
                angle = step * 0.25 + dy + i * math.pi / 2
                c.fill(c.capsule(cx - 3 * math.cos(angle), cy - 3 * math.sin(angle), cx + 3 * math.cos(angle), cy + 3 * math.sin(angle), 0.5), fixed("#3a3646"))
        return c

    write("seller", (46, 77), {"walk": (6, [pose(6, 0.6), pose(0, -0.6), pose(-6, 0.6), pose(0, -0.6)])})


def fans():
    def pose(mood, arms, dy=0.0, tilt=0.0):
        c = Canvas((44, 48), line=0.9)
        x, y = 22, 40 + dy

        def arm(points, is_far):
            (ex, ey), (wx, wy) = points
            skin, kit = (far(m) if is_far else m for m in (SKIN, KIT))
            ax, ay = x + (5 if is_far else -5), y - 3
            c.part(c.capsule(x + ex, y + ey, x + wx, y + wy, 2.0, 1.8), skin, None, None)
            c.part(c.ellipse(x + wx, y + wy, 2.4, 2.4), skin, (0.8, 0.8), None)
            c.part(c.capsule(ax, ay, x + ex, y + ey, 2.8, 2.5), kit, (1, 1), None)

        raised = arms[0][1][1] < -8
        if not raised:
            arm(arms[0], False), arm(arms[1], True)
        c.part(c.polygon((x - 6.4, y - 5), (x + 6.4, y - 5), (x + 7.6, y + 12), (x - 7.6, y + 12)), KIT, (1.8, 1.8), (1.4, 1.4))
        s = 0.72
        hx, hy = x + 0.6 + tilt, y - 13
        c.part(c.ellipse(hx, hy, 12.8 * s, 11.6 * s, 2.3), SKIN, (2, 2), (1.3, 1.3))
        front = c.ellipse(hx + 3.9 * s, hy + 4.6 * s, 10.6 * s, 9.9 * s, 2.3) | c.polygon((hx - 6.6 * s, hy + 12), (hx - 7.2 * s, hy + 1.2), (hx + 14, hy + 1.2), (hx + 14, hy + 12))
        c.part(c.ellipse(hx - 0.5, hy - 0.9, 13.6 * s, 12.2 * s, 2.25) & ~front & (c.y < hy + 2.4), HAIR, (1.6, 1.5), (1.4, 1.3))
        for eye in (0.9, 5.6):
            c.fill(c.ellipse(hx + eye, hy + 1.4, 1.35, 2.0), EYE)
        if mood == "joy":
            mouth = c.fill(c.ellipse(hx + 3.2, hy + 4.4, 2.6, 2.6) & (c.y > hy + 4), fixed("#7a1c2c"))
            c.fill(c.ellipse(hx + 3.2, hy + 4.1, 2, 0.6), WHITE, mouth)
        elif mood == "grief":
            c.fill(c.ellipse(hx + 3.2, hy + 5.4, 1.3, 1.6), fixed("#7a1c2c"))
        else:
            c.fill(c.capsule(hx + 1.8, hy + 5.1, hx + 4.6, hy + 5, 0.45), SKIN["o"])
        if raised:
            arm(arms[0], False), arm(arms[1], True)
        return c

    down = (((-7, 2), (-7, 8)), ((7, 2), (7, 8)))
    write("fan", (22, 46), {
        "idle": (1, [pose("calm", down), pose("calm", down, tilt=0.8)]),
        "jump": (7, [pose("joy", (((-9, -9), (-11, -18)), ((9, -9), (13, -16)))), pose("joy", (((-9, -9), (-14, -16)), ((9, -9), (10, -19))))]),
        "grief": (1, [pose("grief", (((-11, -9), (-7, -17)), ((11, -9), (8, -17))), dy=1)]),
    })


# ---------------------------------------------------------------------------------------------
# Things.

def things():
    size, middle = (28, 28), (14, 14)

    def ball_frame(angle):
        c = Canvas(size, line=1.0)
        area = c.part(c.ellipse(14, 14, 9.6, 9.6), ramp("#f8f6fa"), (2.4, 2.6), (1.8, 1.8))
        clip = area & c.ellipse(14, 14, 8.8, 8.8)
        black = fixed("#2c2636")
        points = [(14 + 3.3 * math.cos(angle + i * math.tau / 5), 14 + 3.3 * math.sin(angle + i * math.tau / 5)) for i in range(5)]
        c.fill(c.polygon(*points), black, clip)
        for i in range(5):
            a = angle + i * math.tau / 5
            c.fill(c.capsule(14 + 3 * math.cos(a), 14 + 3 * math.sin(a), 14 + 7 * math.cos(a), 14 + 7 * math.sin(a), 0.42), fixed("#8a8498"), clip)
            c.fill(c.ellipse(14 + 9 * math.cos(a), 14 + 9 * math.sin(a), 2.9, 2.9), black, clip)
        return c

    def sock_frame(angle):
        c = Canvas(size, angle, middle, line=1.0)
        area = c.part(c.ellipse(14, 14, 9.8, 8.9, 2.2) | c.ellipse(20.5, 9.5, 3.4, 3.2), ramp("#e4dcea"), (2.4, 2.4), (1.6, 1.6))
        clip = area & c.ellipse(14, 14, 8.9, 8.1, 2.2)
        for at in (-4.6, 0.4, 5.4):
            c.fill(c.ellipse(14 + at, 13.4, 1.5, 9.4) & ~c.ellipse(14 + at - 2.2, 13.4, 1.6, 9.4), fixed("#d84c50"), clip)
        c.part(c.polygon((9, 15), (13.4, 14.4), (14, 18.6), (9.8, 19)), ramp("#6a9ad8"), None, None)
        return c

    write("ball", (14, 23), {"roll": (8, [ball_frame(i * math.tau / 5 / 6) for i in range(6)])})
    write("sock", (14, 23), {"roll": (8, [sock_frame(i * math.tau / 8) for i in range(8)])})

    c = Canvas((36, 32), line=1.0)
    green = ramp("#46a850")
    area = c.part(c.ellipse(18, 18, 14.4, 11.4), green, (3, 3), (2.2, 2.2))
    clip = area & c.ellipse(18, 18, 13.4, 10.4)
    for at in (-10, -5, 0, 5, 10):
        for k in range(5):
            t = (k - 2) / 2
            bulge = at * math.sqrt(max(0.0, 1 - 0.55 * t * t))
            c.fill(c.ellipse(18 + bulge + (0.7 if k % 2 else -0.7), 18 + t * 9.4, 1.35, 2.9), fixed("#1c5c34"), clip)
    c.fill(c.ellipse(11, 11.4, 2.6, 1.5), green["l"], clip)
    c.part(c.capsule(18, 7, 21, 3.4, 1.2), ramp("#8a6a3a"), None, None)
    write("melon", (18, 29), {"still": (1, [c])})

    def boot_frame(angle):
        c = Canvas((36, 36), angle, (18, 18))
        for stud in (9, 14, 22, 27):
            c.part(c.capsule(stud, 23, stud, 25.4, 1.3), ramp("#3a3444"), None, None)
        c.part(c.polygon((5, 10), (13.6, 9.4), (17.4, 14), (26, 16), (31, 20), (30.6, 23.4), (5, 23.4)), BOOT, (0, 2.4), (1.8, 1.8))
        c.part(c.ellipse(9.4, 10, 4.8, 1.9), ramp("#5a2430"), None, None)
        for lace in (14, 17.6, 21):
            c.fill(c.capsule(lace, 12.6 + (lace - 14) * 0.45, lace + 2.4, 16.4 + (lace - 14) * 0.2, 0.7), WHITE)
        return c

    def slipper_frame(angle):
        c = Canvas((36, 36), angle, (18, 18))
        blue = ramp("#3c9ae0")
        c.part(c.ellipse(24, 18, 9, 6.8) | c.ellipse(10.6, 18, 6.6, 5.4) | c.capsule(10, 18, 24, 18, 4.9), blue, (1.6, 1.8), (1.6, 1.6))
        for side in (-1, 1):
            c.part(c.capsule(28, 18, 15.6, 18 + side * 5, 1.4), ramp("#f8f6ff"), None, None)
        return c

    write("boot", (18, 24), {"spin": (16, [boot_frame(i * math.tau / 8) for i in range(8)])})
    write("slipper", (18, 24), {"spin": (16, [slipper_frame(i * math.tau / 8) for i in range(8)])})


# ---------------------------------------------------------------------------------------------
# What fans bring from home. Each one has "spin", in the air, and "ground", after that.

def thrown():
    size, middle = (44, 44), (22, 22)

    def write_thing(name, draw, ground, fps=6):
        spin = [draw(Canvas(size, i * math.tau / 8, middle), i) for i in range(8)]
        write(name, (22, 34), {"spin": (15, spin), "ground": (fps, ground)})

    def clog(c, _):
        wood, strap = ramp("#c98d4e"), ramp("#d2453c")
        c.part(c.ellipse(29, 22, 10, 7.4) | c.ellipse(13, 22, 7.4, 5.8) | c.capsule(13, 22, 29, 22, 5.4), wood, (1.8, 2), (1.6, 1.6))
        for y in (18.4, 25):
            c.fill(c.capsule(10, y, 20, y + 0.4, 0.45), wood["d"])
        c.part(c.capsule(28, 15.4, 28, 28.6, 2.8), strap, (1.2, 0), (0.9, 0.6))
        for y in (16, 28):
            c.fill(c.ellipse(28, y, 0.9, 0.9), fixed("#ffe08a"))
        return c

    write_thing("clog", clog, [clog(Canvas(size, 0.2, middle, (0, 6)), 0)])

    corn, butter, bag = ramp("#fff4d0"), ramp("#ffd970"), ramp("#f8f4f0")

    def kernel(c, x, y, r=2.6):
        c.part(c.ellipse(x - r * 0.6, y, r * 0.8, r * 0.8) | c.ellipse(x + r * 0.6, y - 0.4, r * 0.8, r * 0.8) | c.ellipse(x, y - r * 0.6, r * 0.8, r * 0.8), corn, (0.8, 0.8), None)
        c.fill(c.ellipse(x, y, 0.8, 0.7), butter["b"])

    def popcorn(c, _):
        for x, y in ((15, 12), (21, 9.4), (27, 11), (18, 14), (25, 14.4)):
            kernel(c, x, y, 3)
        body = c.part(c.polygon((12, 14), (31, 14), (28.6, 34), (14.4, 34)), bag, (2, 1.4), (1.4, 1.4))
        for x in (15.4, 21.4, 27.4):
            c.fill(c.polygon((x - 1.4, 14), (x + 1.4, 14), (x * 0.86 + 4.2, 34), (x * 0.86 + 1.8, 34)), fixed("#e24a44"), body & c.polygon((13, 15), (30, 15), (27.8, 33), (15.2, 33)))
        return c

    spilled = Canvas(size)
    for x, y in ((8, 30), (13, 34), (17, 28), (22, 35), (27, 30), (32, 34), (36, 29), (24, 26), (30, 25), (12, 25)):
        kernel(spilled, x, y)
    write_thing("popcorn", popcorn, [spilled])

    pink, snout = ramp("#f2a6a4"), ramp("#e88488")

    def pig(c, _):
        for side in (-1, 1):
            c.part(c.polygon((22 + side * 5, 12), (22 + side * 15, 7), (22 + side * 13, 18)), snout, (1, 1), None)
        c.part(c.ellipse(22, 22, 13.4, 12, 2.2), pink, (2.4, 2.4), (1.8, 1.8))
        c.part(c.ellipse(22, 26, 6.4, 4.6), snout, (1.2, 1.2), (1, 1))
        for side in (-1, 1):
            c.fill(c.ellipse(22 + side * 2.4, 26, 1.1, 1.7), snout["o"])
            for turn in (-1, 1):
                c.fill(c.capsule(22 + side * 6.4 - 1.8, 18.4 - turn * 1.8, 22 + side * 6.4 + 1.8, 18.4 + turn * 1.8, 0.6), EYE)
        c.part(c.ellipse(27, 32.4, 2.0, 2.8), ramp("#f0606c"), None, None)
        return c

    write_thing("pighead", pig, [pig(Canvas(size, 0, middle), 0)])

    paper = ramp("#fbfaff")

    def roll(c, i):
        c.part(c.polygon((22, 13), (38, 11 + i % 3), (41, 17), (36, 20), (22, 18)), paper, (0.8, 1.4), None)
        c.part(c.ellipse(19, 22, 9.6, 9.6), paper, (2, 2), (1.6, 1.6))
        for r in (6.6, 4.8):
            c.fill(c.ellipse(19, 22, r, r) & ~c.ellipse(19, 22, r - 0.5, r - 0.5), paper["d"])
        c.part(c.ellipse(19, 22, 3, 3), ramp("#b89468"), None, None)
        return c

    unrolled = Canvas(size)
    unrolled.part(unrolled.polygon((8, 30), (18, 27), (28, 31), (40, 28), (41, 33), (29, 36), (18, 32), (8, 35)), paper, (0.8, 1.6), None)
    unrolled.part(unrolled.ellipse(9, 28, 6.4, 6.4), paper, (1.6, 1.6), (1.2, 1.2))
    unrolled.part(unrolled.ellipse(9, 28, 2.2, 2.2), ramp("#b89468"), None, None)
    write_thing("paperroll", roll, [unrolled])

    def radio(c, loud):
        body = ramp("#4a5c74")
        c.part(c.capsule(31, 13, 38, 3, 0.8), ramp("#c8ccd6"), None, None)
        c.part(c.polygon((7, 13), (37, 13), (37, 32), (7, 32)), body, (2, 2), (1.6, 1.6))
        c.part(c.ellipse(15.4, 22.4, 6.2, 6.2), ramp("#20242e"), None, None)
        for r in (4.4, 2.4 + loud % 2):
            c.fill(c.ellipse(15.4, 22.4, r, r) & ~c.ellipse(15.4, 22.4, r - 0.7, r - 0.7), fixed("#8a94a8"))
        c.part(c.polygon((24, 16), (34, 16), (34, 21), (24, 21)), ramp("#ffe6a0"), None, None)
        c.fill(c.capsule(29 + loud % 2, 17, 29 + loud % 2, 20, 0.4), fixed("#e24a44"))
        for x in (26, 32):
            c.part(c.ellipse(x, 26.6, 2.1, 2.1), ramp("#e8e4ec"), None, None)
        return c

    def playing(i):
        c = Canvas(size, 0.1 if i else -0.06, middle, (0, 2))
        radio(c, i)
        for r in (4, 7):
            c.fill((c.ellipse(5, 13, r + i, r + i) & ~c.ellipse(5, 13, r + i - 0.8, r + i - 0.8)) & (c.x < 5) & (c.y < 13), fixed("#ffe08a"))
        return c

    write_thing("radio", lambda c, i: radio(c, 0), [playing(0), playing(1)], 5)

    feathers, comb, beak = ramp("#fdf6ee"), ramp("#e23c3c"), ramp("#f6a828")

    def hen(c, i, step=0.0, wings=0.0):
        for side in (-1, 1):
            c.part(c.capsule(20 + side * 2.6, 29, 20 + side * 2.6 + side * step, 34.4, 0.9), beak, None, None)
            c.part(c.capsule(20 + side * 2.6 + side * step, 34.6, 23.4 + side * 2.6 + side * step, 34.8, 0.8), beak, None, None)
        c.part(c.polygon((12, 24), (4, 13), (9, 14), (10, 10), (17, 18)), feathers, (1.4, 1.4), None)
        c.part(c.ellipse(20, 24, 10.4, 7.6, 2.1), feathers, (2, 2), (1.6, 1.6))
        c.part(c.ellipse(28, 9.6, 1.9, 2.4) | c.ellipse(31, 9.2, 1.8, 2.4), comb, None, None)
        c.part(c.capsule(27, 22, 29.4, 14, 4.8, 4.4), feathers, (1.4, 1.2), (1.2, 1.2))
        c.part(c.polygon((32.6, 13), (38, 15), (32.6, 17)), beak, (0, 0.8), None)
        c.part(c.ellipse(32, 19.4, 1.4, 2.2), comb, None, None)
        c.fill(c.ellipse(30.6, 13.2, 1.9, 2.0), WHITE)
        c.fill(c.ellipse(31, 13.3, 1.0, 1.2), EYE)
        c.part(c.polygon((13, 22), (24, 22), (17, 28 - wings), (9, 25 - wings)), far(feathers), (1, 1), None)
        return c

    write_thing("hen", lambda c, i: hen(c, i, 3, 12 if i % 2 else 0), [hen(Canvas(size, turn, middle, (0, dy)), 0, step, wings) for step, dy, wings, turn in ((4, 0, 0, 0.08), (0, -2.4, 9, -0.05), (-4, 0, 0, 0.08), (0, -2.4, 9, -0.05))], 12)

    gum, tooth = ramp("#ee7c8c"), ramp("#fffdf2")

    def dentures(c, gap):
        c.fill(c.ellipse(22, 24, 9, 5 + gap * 0.6), fixed("#6a1c2c"))
        for side in (-1, 1):
            y = 24 + side * (4.2 + gap)
            c.part((c.ellipse(22, y, 12, 6)) & ((c.y - y) * side > -2), gum, (1.4, 1.4), (1.2, 1.2))
            for k in range(6):
                x = 13.6 + k * 3.35
                c.part(c.ellipse(x, y - side * 2.4, 1.9, 2.7, 2.8), tooth, None, None)
        return c

    write_thing("dentures", lambda c, i: dentures(c, 2.6 if i % 2 else 0), [dentures(Canvas(size, 0, middle, (0, 2)), gap) for gap in (0, 3)], 9)

    beer, foam = ramp("#f0b83c"), ramp("#fff8e4")

    def cup(c, i):
        c.part(c.polygon((13, 14), (31, 14), (28, 34), (16, 34)), beer, (2.4, 1.6), (1.8, 1.4))
        c.part(c.ellipse(16, 13.4, 3.6, 3.2) | c.ellipse(22, 12, 4.4, 3.8) | c.ellipse(28, 13.4, 3.6, 3.2), foam, (1, 1), None)
        for k in range(3):
            c.part(c.ellipse(9 + k * 12 + i % 2 * 2, 5 + k % 2 * 3, 1.5, 1.8), beer, None, None)
        return c

    puddle = Canvas(size)
    puddle.part(puddle.ellipse(21, 30, 18, 6.4) | puddle.ellipse(31, 34, 9, 4) | puddle.ellipse(10, 33.4, 7, 3.6), beer, (0, 1.6), (2, 1))
    puddle.fill(puddle.ellipse(15, 28.4, 5, 1.2) | puddle.ellipse(28, 32, 3, 0.9), beer["l"])
    fallen = puddle.polygon((27, 20), (38, 23), (36, 31), (26, 30))
    puddle.part(fallen, ramp("#f4f0f6"), (1.4, 1.4), (1, 1))
    write_thing("cup", cup, [puddle])


def ambulance():
    """Long, white, and with the word written backwards, as the manual says."""
    font = ImageFont.truetype(str(FONT), 64)
    left, top, right, bottom = font.getbbox("AMBUL\u00c2NCIA")
    word = Image.new("L", (right - left, bottom - top))
    ImageDraw.Draw(word).text((-left, -top), "AMBUL\u00c2NCIA", font=font, fill=255)

    def frame(light, broken, turn=0.0):
        c = Canvas((132, 84), turn, (66, 74), line=1.0)
        white, grey, glass = ramp("#f8f6fa"), ramp("#b8b6c4"), ramp("#7cc4e4")
        red, tire = ramp("#e23c3c"), ramp("#32303c")
        lamps = (ramp("#ff5a4c"), ramp("#58a0ff"))
        for x, lamp in ((52, lamps[light]), (62, lamps[1 - light])):
            if broken:
                lamp = ramp("#8a7c90")
            c.part(c.ellipse(x, 20, 5, 4.4), lamp, (1, 1), (1, 1))
        body = c.part(c.polygon((10, 24), (13, 21), (88, 21), (104, 40), (121, 46), (123, 50), (123, 66), (10, 66)), white, (3, 3), (2.2, 2.2))
        c.fill(c.polygon((8, 48), (124, 48), (124, 53), (8, 53)), red["b"], body & c.polygon((11, 22), (87, 22), (122, 47), (122, 65), (11, 65)))
        c.part(c.polygon((83, 26), (87, 26), (99, 40), (83, 40)), glass, (1.2, 1.2), (1.4, 1.4))
        c.part(c.polygon((68, 26), (79, 26), (79, 40), (68, 40)), glass, (1.2, 1.2), (1.4, 1.4))
        c.part(c.polygon((29, 27), (35, 27), (35, 45), (29, 45)) | c.polygon((23, 33), (41, 33), (41, 39), (23, 39)), ramp("#2f78d0"), None, None)
        c.fill(c.capsule(64, 24, 64, 64, 0.5), white["d"])
        c.part(c.ellipse(119, 55, 2.8, 3.4), ramp("#fff0a0" if not broken else "#c8c0a8"), None, None)
        c.part(c.polygon((8, 63), (125, 63), (125, 68), (8, 68)), grey, (0, 1.4), None)
        if broken:
            # The bonnet is open, as if looking inside ever helped anybody.
            c.part(c.polygon((103, 41), (107, 40), (118, 24), (114, 22)), white, (1, 1), None)
            c.part(c.polygon((104, 42), (121, 47), (120, 50), (104, 47)), ramp("#4a4656"), None, None)
        for x in (32, 100):
            flat = 2.4 if broken and x == 100 else 0
            c.part(c.ellipse(x, 67 + flat / 2, 9.4 + flat * 0.5, 9.4 - flat / 2), tire, (1.6, 1.6), None)
            c.part(c.ellipse(x, 66.6 + flat / 2, 4.4, 4.4), grey, (1, 1), None)

        # The word goes into the lower stripe of paint, mirrored.
        width, height = 46 * ZOOM, 7 * ZOOM
        pixels = np.asarray(word.resize((width, height), Image.LANCZOS).transpose(Image.FLIP_LEFT_RIGHT)) > 127
        area = np.zeros_like(c.alpha)
        x, y = 43 * ZOOM, round(54.6 * ZOOM)
        area[y:y + height, x:x + width] = pixels
        c.fill(area, fixed("#c8303a"))
        return c

    write("ambulance", (66, 76), {"drive": (8, [frame(0, False), frame(1, False)]), "broken": (3, [frame(0, True, 0.035), frame(1, True, 0.028)])})


def visitors():
    """People and animals who did not come for the football."""

    # The walker: undershirt, shorts, flip-flops and warm bread.
    white, shorts, bag, bread = ramp("#f6f4f8"), ramp("#5a7aa8"), ramp("#d8a868"), ramp("#e8b060")

    def walk(step, dy):
        c = Canvas((72, 88), line=0.95)
        x, y = 32, 56 + dy
        for at, move, is_far in ((3.4, -step, True), (-3.4, step, False)):
            skin, cloth = (far(SKIN), far(shorts)) if is_far else (SKIN, shorts)
            c.part(c.capsule(x + at, y, x + at + move, 73, 3.2, 2.7), skin, (1.2, 1.2), (0.9, 0.9))
            c.part(c.capsule(x + at + move - 2.4, 75.8, x + at + move + 5, 75.8, 1.9), skin, None, None)
            c.part(c.capsule(x + at + move - 3.4, 77.4, x + at + move + 6, 77.4, 1.1), ramp("#3c9ae0"), None, None)
            c.part(c.capsule(x + at, y - 1, x + at + move * 0.5, y + 8, 4.8, 5.0), cloth, (1.5, 1.6), (1.1, 1.1))
        c.part(c.capsule(x + 6, y - 13, x + 11, y - 5, 2.4, 2.1), far(SKIN), None, None)
        c.part(c.polygon((x - 7, y - 16), (x + 7, y - 16), (x + 9, y + 1.4), (x - 9, y + 1.4)) | c.ellipse(x + 0.8, y - 4, 9.8, 6.2), white, (2.2, 2.2), (1.5, 1.5))
        for loaf, lean in ((11, 1.5), (15, 3.5), (19, 2.5)):
            c.part(c.capsule(x + loaf, y - 8, x + loaf + lean, y - 19, 2.7), bread, (1, 1), (0.9, 0.9))
            c.fill(c.capsule(x + loaf + lean * 0.5 - 1, y - 14, x + loaf + lean * 0.5 + 1.4, y - 15, 0.5), bread["d"])
        c.part(c.polygon((x + 7, y - 11), (x + 23, y - 11), (x + 21.6, y + 4), (x + 8.4, y + 4)), bag, (1.8, 1.8), (1.4, 1.4))
        head(c, x + 1.4, y - 26, "calm", "crop", True)
        c.part(c.capsule(x - 5, y - 12, x + 2, y - 3, 2.5), SKIN, (1, 1), (0.8, 0.8))
        c.part(c.capsule(x + 2, y - 3, x + 12, y - 2, 2.4, 2.2), SKIN, (1, 1), None)
        c.part(c.ellipse(x + 13, y - 2, 2.9, 2.8), SKIN, (1, 1), None)
        return c

    write("walker", (32, 79), {"walk": (6, [walk(6, 0.6), walk(0, -0.6), walk(-6, 0.6), walk(0, -0.6)])})

    # The cat: orange, striped, and right.
    fur, belly = ramp("#ee9438"), ramp("#fde4c0")

    def cat_pose(front, back, dy, stretch):
        c = Canvas((72, 44), line=0.9)
        x, y = 32, 24 + dy
        for at, reach, is_far in ((9, front - 3, True), (-10, back + 3, True), (7, front, False), (-12, back, False)):
            leg = far(fur) if is_far else fur
            c.part(c.capsule(x + at, y + 2, x + at + reach, y + 10 - abs(reach) * 0.24, 2.3, 1.7), leg, (0.8, 0.8), None)
            c.part(c.ellipse(x + at + reach + 0.8, y + 11 - abs(reach) * 0.26, 2.1, 1.5), belly, None, None)
        c.part(c.capsule(x - 13, y - 2, x - 20, y - 7, 2.1, 1.9) | c.capsule(x - 20, y - 7, x - 25, y - 15 + dy, 1.9, 1.7), fur, (0.7, 0.7), None)
        body = c.part(c.capsule(x - 10 - stretch, y, x + 9 + stretch, y - 1, 5.8, 5.6), fur, (1.8, 2), (1.4, 1.4))
        for at in (-9, -3, 3):
            c.fill(c.capsule(x + at, y - 6, x + at + 1.6, y - 1, 0.9), fixed("#b85c1c"), body & c.capsule(x - 10, y, x + 9, y - 1, 5.0, 4.8))
        hx, hy = x + 17 + stretch, y - 7
        for ear in (-4.4, 4.0):
            c.part(c.polygon((hx + ear - 3.2, hy - 4), (hx + ear - 0.6, hy - 11.4), (hx + ear + 3, hy - 4.6)), fur, None, None)
        c.part(c.ellipse(hx, hy, 7.6, 6.7, 2.2), fur, (1.6, 1.6), (1.3, 1.3))
        c.part(c.ellipse(hx + 3.4, hy + 2.8, 3.8, 2.7), belly, None, None, line=False)
        for eye in (-0.6, 5.2):
            c.fill(c.ellipse(hx + eye, hy - 1.2, 1.8, 2.2), fixed("#d8f070"))
            c.fill(c.ellipse(hx + eye + 0.3, hy - 1.1, 0.7, 1.9), EYE)
        c.fill(c.ellipse(hx + 4.4, hy + 1.8, 0.9, 0.7), fixed("#e0607a"))
        for whisker in (1.6, 3.4):
            c.fill(c.capsule(hx + 6.4, hy + whisker, hx + 11, hy + whisker + (whisker - 2.5) * 0.8, 0.3), WHITE)
        return c

    write("cat", (32, 36), {"run": (16, [cat_pose(8, -8, 0, 2.4), cat_pose(3, -3, -1.4, 0.6), cat_pose(-6, 7, 0, -1.6), cat_pose(1, 1, -1.8, 0)])})

    # The drone, bought in many installments.
    shell, dark = ramp("#e8e8f0"), ramp("#3a3848")

    def drone(blade, broken=False):
        c = Canvas((72, 44), 0.32 if broken else 0, (36, 24), line=0.95)
        for side in (-1, 1):
            c.part(c.capsule(36, 22, 36 + side * 22, 15, 2.0), dark, None, None)
            c.part(c.capsule(36 + side * 22, 16, 36 + side * 22, 10, 1.8), dark, None, None)
            reach = 5 if broken else 13 - blade * 6
            c.fill(c.ellipse(36 + side * 22, 9, reach, 1.4), fixed("#b8bccb"))
            c.part(c.capsule(36 + side * 8, 28, 36 + side * 11, 35, 1.1), dark, None, None)
            c.part(c.capsule(36 + side * 7, 35.4, 36 + side * 15, 35.4, 1.1), dark, None, None)
        c.part(c.ellipse(36, 22, 12.6, 7.6, 2.4), shell, (2, 2), (1.6, 1.6))
        c.part(c.ellipse(36, 28, 4.6, 3.8), dark, None, None)
        c.fill(c.ellipse(36, 28, 2.4, 2.1), fixed("#ff5a4c") if not broken else fixed("#6a6474"))
        c.fill(c.ellipse(35.2, 27.2, 0.8, 0.7), WHITE)
        return c

    write("drone", (36, 36), {"fly": (18, [drone(0), drone(1)]), "broken": (1, [drone(0, True)])})

    # The hive, and everybody who lived in it.
    honey, stripe = ramp("#e8a83c"), fixed("#a86a1c")

    def hive(is_broken):
        c = Canvas((72, 60), 0.35 if is_broken else 0, (36, 34), line=1.05)
        area = np.zeros_like(c.alpha)
        for y, rx in ((14, 8), (22, 13), (31, 15.4), (40, 13), (47, 8)):
            area |= c.ellipse(36, y, rx, 6.6)
        c.part(area, honey, (3, 3), (2.2, 2.2))
        for y, rx in ((18, 10), (26.6, 14), (35.6, 14), (43.6, 10)):
            c.fill(c.ellipse(36, y - 3, rx, 5) & ~c.ellipse(36, y - 4.2, rx + 1, 5), stripe, area)
        c.part(c.ellipse(36, 34, 4.4, 4.8), ramp("#4a2a14"), None, None)
        if is_broken:
            for crack in ((30, 12, 34, 20), (34, 20, 30, 25), (44, 40, 40, 46)):
                c.fill(c.capsule(*crack, 0.8), fixed("#4a2a14"), area)
            c.part(c.ellipse(24, 51, 9, 2.8) | c.ellipse(44, 52, 7, 2.2), ramp("#ffc84c"), None, (1, 0.6))
        else:
            c.part(c.polygon((22, 9), (50, 6), (52, 10), (24, 13)), ramp("#8a5a34"), None, None)
        return c

    def swarm(phase):
        c = Canvas((72, 60), line=0.6)
        for i in range(13):
            angle = i * 2.4 + phase * math.tau / 4 * (1 if i % 2 else -1)
            radius = 7 + (i * 5) % 19
            x, y = 36 + math.cos(angle) * radius * 1.25, 30 + math.sin(angle) * radius * 0.85
            for wing in (-1.3, 1.3):
                c.fill(c.ellipse(x + wing, y - 2.6, 1.5, 2.1), fixed("#e4f2ff"))
            c.part(c.ellipse(x, y, 3.5, 2.6), ramp("#ffd23c"), None, None)
            for band in (-1, 1):
                c.fill(c.capsule(x + band, y - 1.5, x + band, y + 1.5, 0.5), fixed("#2c2030"))
        return c

    write("bees", (36, 52), {"hive": (1, [hive(False)]), "broken": (1, [hive(True)]), "swarm": (14, [swarm(i) for i in range(4)])})


def icon():
    """The sock ball, close enough to see the darning: 256 pixels for the window, and an .ico."""
    global ZOOM
    before, ZOOM = ZOOM, 32
    c = Canvas((32, 32), -0.12, (16, 16), line=0.8)
    knit, red, blue = ramp("#ece4f0"), fixed("#d8404a"), ramp("#5a90d8")
    c.part(c.ellipse(26.2, 7.4, 4.2, 3.4) | c.capsule(22, 11, 26, 7.6, 2.6), knit, (1.2, 1.2), (0.9, 0.9))
    for at in (24.4, 26.9):
        c.fill(c.capsule(at - 1.4, 4.6, at + 1.4, 10.0, 0.42), red, c.ellipse(26.2, 7.4, 3.4, 2.6))
    area = c.part(c.ellipse(15.4, 17, 13.2, 12.6, 2.1), knit, (2.4, 2.4), (1.5, 1.5))
    clip = area & c.ellipse(15.4, 17, 12.4, 11.8, 2.1)
    for at in (-9.0, -3.2, 2.6, 8.4):
        c.fill(c.ellipse(15.4 + at, 17, 3.0, 13.4) & ~c.ellipse(15.4 + at - 2.5, 17, 3.0, 13.4), red, clip)
    c.part(c.polygon((6.6, 18.4), (13.4, 17.4), (14.6, 24), (7.8, 25)), blue, (0.9, 0.9), (0.7, 0.7))
    for x1, y1, x2, y2 in ((6.0, 20, 7.8, 19.8), (6.6, 23, 8.4, 22.8), (13.0, 19.2, 14.8, 19), (13.6, 22.4, 15.4, 22.2), (9.0, 17.2, 9.2, 19), (11.6, 23.4, 11.8, 25.2)):
        c.fill(c.capsule(x1, y1, x2, y2, 0.34), fixed("#2c2636"))
    pixels = np.dstack([np.rint(c.color[..., :3]), c.alpha * 255.0]).astype(np.uint8)
    picture = Image.fromarray(pixels, "RGBA").resize((256, 256), Image.LANCZOS)
    ZOOM = before
    picture.save(ROOT / "src/VarzeaSoccer/Icon.bmp")
    picture.save(ROOT / "src/VarzeaSoccer/Icon.ico", sizes=[(n, n) for n in (16, 32, 48, 64, 128, 256)])


# ---------------------------------------------------------------------------------------------
# The neighborhood.

def scenery():
    def house(wall, height, roof, extra):
        c = Canvas((150, 104), line=0.9)
        base, top = 104, 104 - height
        brick = ramp(wall)
        c.part(c.polygon((6, base + 4), (6, top), (144, top), (144, base + 4)), brick, (4, 0), (2.4, 2.4))
        clip = c.polygon((8, base), (8, top + 2), (142, top + 2), (142, base))
        if extra != "painted":
            # Bricks here and there: drawing all of them would be noise at this size.
            random = np.random.default_rng(height)
            for _ in range(26):
                bx, by = random.uniform(10, 132), top + 6 + int(random.uniform(0, height / 6)) * 6
                c.fill(c.polygon((bx, by), (bx + 9, by), (bx + 9, by + 3.6), (bx, by + 3.6)), brick["d"], clip)
        c.part(c.polygon((2, top - 5), (148, top - 5), (148, top + 2), (2, top + 2)), ramp(roof), (0, 2), None)
        for at, is_lit in ((24, height % 2 == 0), (100, height % 3 == 0)):
            c.part(c.polygon((at, top + 13), (at + 26, top + 13), (at + 26, top + 33), (at, top + 33)), ramp("#ffd878" if is_lit else "#46587e"), None, (2, 2))
            c.fill(c.capsule(at + 13, top + 14, at + 13, top + 32, 0.8) | c.capsule(at + 1, top + 23, at + 25, top + 23, 0.8), fixed("#f0e8e0"))
            c.part(c.polygon((at - 3, top + 33), (at + 29, top + 33), (at + 29, top + 37), (at - 3, top + 37)), ramp("#cfc4c0"), None, None)
        if extra == "tank":
            blue = ramp("#3c84d8")
            c.part(c.polygon((56, top - 24), (90, top - 24), (87, top - 5), (59, top - 5)), blue, (3, 2), (2, 2))
            c.part(c.polygon((53, top - 28), (93, top - 28), (91, top - 23), (55, top - 23)), blue, None, None)
        elif extra == "clothes":
            for post in (14, 136):
                c.part(c.capsule(post, top - 5, post, top - 25, 1.2), ramp("#a89a94"), None, None)
            c.fill(c.capsule(14, top - 24, 75, top - 20, 0.4) | c.capsule(75, top - 20, 136, top - 24, 0.4), fixed("#e8e4ea"))
            for at, color in ((28, "#e85a5a"), (50, "#f8f4fa"), (76, "#f4c840"), (102, "#58b4e0")):
                c.part(c.polygon((at, top - 22), (at + 16, top - 21.4), (at + 15, top - 8), (at + 1, top - 8.6)), ramp(color), (1.6, 1.6), None)
        elif extra == "dish":
            c.part(c.capsule(112, top - 5, 112, top - 14, 1.2), ramp("#a89a94"), None, None)
            c.part(c.ellipse(114, top - 17, 9.4, 7.4), ramp("#dcd8e4"), (2, 2), None)
            c.part(c.ellipse(118, top - 20, 1.8, 1.8), ramp("#e85a5a"), None, None)
        return c

    write("house", (75, 103), {"stand": (1, [
        house("#c46a4a", 46, "#b8b0b0", "tank"), house("#b85c44", 60, "#a8a2a6", "clothes"), house("#e8b45c", 52, "#b87048", "painted"),
        house("#c06048", 40, "#b8b0b0", "dish"), house("#6ab4a4", 56, "#a86a54", "painted"), house("#cc7452", 66, "#aca6aa", "tank")])})

    # The goal of the left side; the game mirrors it for the other one. The net leans back.
    c = Canvas((64, 220), line=0.95)
    wood, top, bottom = ramp("#ecdcc0"), 22, 198
    c.fill(c.polygon((50, top), (12, top - 8), (12, bottom - 8), (50, bottom)), fixed("#5c3c34"))
    c.color[c.alpha] = fixed("#6e4838")
    net = fixed("#e8e0dc")
    for i in range(23):
        y = top + i * 8
        c.fill(c.capsule(50, y, 12, y - 8, 0.45), net)
    for i in range(6):
        x = 12 + i * 7.6
        lift = -8 * (50 - x) / 38
        c.fill(c.capsule(x, top + lift, x, bottom + lift, 0.45), net)
    c.part(c.capsule(12, top - 8, 12, bottom - 8, 1.3), far(wood), None, None)
    for y in (top, bottom):
        c.part(c.capsule(12, y - 8, 50, y, 1.5), wood, (0, 1), None)
    c.part(c.capsule(50, top, 50, bottom, 3.4), wood, (2, 0), (1.4, 0.5))
    for y in (top, bottom):
        c.part(c.ellipse(50, y, 5, 5), wood, (1.6, 1.6), (1.2, 1.2))
    write("goal", (50, 109), {"stand": (1, [c])})

    # A piece of fence: the posts are at the left edge, so the pieces can be repeated.
    c = Canvas((96, 34), line=0.8)
    wire, metal = fixed("#cfd4dc"), ramp("#aab0ba")
    for i in range(-3, 10):
        x = i * 12
        c.fill(c.capsule(x, 30, x + 24, 6, 0.42) | c.capsule(x + 24, 30, x, 6, 0.42), wire)
    c.part(c.polygon((-9, 4), (105, 4), (105, 7.6), (-9, 7.6)), metal, (0, 1.2), None)
    c.part(c.capsule(6, 3, 6, 33, 2.2), metal, (1.4, 0), (1, 0.4))
    c.part(c.ellipse(6, 2.8, 2.8, 2.4), metal, None, None)
    write("fence", (0, 32), {"stand": (1, [c])})

    c = Canvas((24, 18), line=0.6)
    grass = ramp("#6aa844")
    for x, lean in ((8, -5), (15, 5), (10, -1.4), (13, 2)):
        c.part(c.polygon((x - 1.7, 16), (x + 1.7, 16), (x + lean, 4 + abs(lean) * 0.7)), grass, (0.8, 0), None)
    write("grass", (12, 16), {"stand": (1, [c])})


def digits():
    """The numbers of the shirts: only the mask, because the game chooses color and angle."""
    font = ImageFont.truetype(str(FONT), 200)
    frames = []
    for digit in "0123456789":
        left, top, right, bottom = font.getbbox(digit)
        glyph = Image.new("L", (right - left, bottom - top))
        ImageDraw.Draw(glyph).text((-left, -top), digit, font=font, fill=255)
        c = Canvas((18, 24))
        height = 22 * ZOOM
        width = min(18 * ZOOM, round(glyph.width / glyph.height * height))
        pixels = np.asarray(glyph.resize((width, height), Image.LANCZOS)) > 127
        x, y = (18 * ZOOM - width) // 2, ZOOM
        c.alpha[y:y + height, x:x + width] = pixels
        frames.append(c)
    write("digits", (9, 23), {"digit": (1, frames)})


if __name__ == "__main__":
    if len(sys.argv) > 1:
        OUTPUT = Path(sys.argv[1])
    for body in BODIES:
        person(body)
    animals()
    seller()
    fans()
    things()
    thrown()
    ambulance()
    visitors()
    scenery()
    digits()
    if len(sys.argv) == 1:
        icon()
    print(f"{len(SHEETS)} sprites written to {OUTPUT}")
