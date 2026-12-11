#!/usr/bin/env python3
"""Renders the object icons (art/objecticons/*.svg) to the PNGs the mod embeds (textures/objecticons/*.png).

The SVGs are the source: Round/Accent line drawings on a 30x30 grid, white lines with one colored detail, designed
on the G1 review pages. ObjectIcons loads the PNGs and shows them on Drifter's bag card and on pings and the Radar
Scanner's markers. multishop.svg is the whole three-terminal shop (what Drifter bags); terminal.svg is one of its
terminals. teleporter_mono.svg is the teleporter's lines in white, for the teleporter's own marker, which the game
tints by its charge state; teleporter_dot.svg is its red dot, drawn over the marker untinted. bag_weight.svg is the
weight sign on the bag panel, white so the panel tints it by weight. The ground ping's pin, the screen-edge arrow, the
dead ally mark and the drone upgrade arrow are described at UNSCALED. Each PNG is SIZE pixels wide on a transparent
background, square unless its viewBox isn't.

Sizes are evened out here, not in the drawings: a tall, narrow icon (the barrel) filling the same height as a square
one (the printer) looks far smaller. Each icon is scaled about its drawn box's middle so the box's area matches
TARGET_AREA_SIDE squared, but no side longer than MAX_SIDE, with its strokes kept at their drawn width. The
teleporter is drawn larger (TELEPORTER_*), and its marker's lines and dot take exactly its transform so they stay
lined up. bag_weight is a glyph, not an object icon, and is left as drawn.

Tier-tinted icons come in layers that take their plain icon's transform (LAYERED), so they line up with it and with
each other: <name>_base.svg is the drawing in white lines, <name>_accent.svg the mark ObjectIcons tints in a tier's
color at run time (white, with any dark edge, which the tint leaves dark). The dropped item's bag takes its gem's
color from the pickup's tier, the printer's corner square that of the tier it takes. The temporary and ethereal bags
(LAYER_BOXES) are the bag with a mark in its corner, on the plain bag's box. A few icons are drawn smaller (SCALES).

Needs cairosvg and Pillow (pip install cairosvg Pillow).
Usage: render_object_icons.py
"""
import glob
import io
import math
import os
import re

import cairosvg
from PIL import Image, ImageChops

SIZE = 128
# The drawing grid.
GRID = 30.0
# In grid units: the side of the square whose area each icon's drawn box is scaled to, and the longest side allowed.
TARGET_AREA_SIDE = 19.5
MAX_SIDE = 26.0
TELEPORTER_AREA_SIDE = 22.5
TELEPORTER_MAX_SIDE = 27.5
# The teleporter's marker parts, which share the teleporter's transform.
TELEPORTER = "teleporter"
TELEPORTER_PARTS = ("teleporter", "teleporter_mono", "teleporter_dot")
# Plain icons whose tinted layers share their transform.
LAYERED = ("item", "printer")
# Tinted icons with no plain drawing of their own, laid out on another's box: the temporary and ethereal item bags,
# the item bag with a mark in its corner, keep the plain bag's size and place.
LAYER_BOXES = {"item_temp": "item", "item_ethereal": "item"}
# Icons drawn smaller than the even size (Jacob, 2026-12-10): the barrels, tall and narrow, still read big at it.
SCALES = {"barrel": 0.65, "eqbarrel": 0.8}
LAYER_SUFFIXES = ("_base", "_accent")
# Glyphs and markers drawn at their final size: the ground ping's pin (ping_pin, its head filled around a hole), the
# arrow at the screen's edge (edge_arrow, on the game's chevron's 123x68 canvas, pointing down as the game's does) and
# the dead ally mark (dead_mark) and the drone upgrade arrow on the ally cards (drone_upgrade), and the enemy ping's
# reticle (ping_target, a ring crossed by four ticks around a dot, white for the game's red tint).
UNSCALED = ("bag_weight", "ping_pin", "edge_arrow", "dead_mark", "drone_upgrade", "ping_target")
VIEWBOX = re.compile(r'viewBox="0 0 ([0-9.]+) ([0-9.]+)"')
# A pixel counts as drawn above this alpha.
ALPHA_THRESHOLD = 40
STROKE = re.compile(r'stroke-width="([0-9.]+)"')
# A fill that hides what is behind it by erasing it, so a drawing's overlapping parts (the multishop's terminals) stay
# see-through: the parts are drawn in order, and this fill clears what came before. Its color is only a marker.
KNOCKOUT = 'fill="#14161b"'
ELEMENT = re.compile(r'<(?:path|circle|ellipse|rect|line|polyline|polygon)\b[^>]*/>')
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOURCE = os.path.join(ROOT, "art", "objecticons")
OUT = os.path.join(ROOT, "textures", "objecticons")


# SIZE pixels wide; as tall as the drawing's viewBox is for its width (SIZE for the square grid). A drawing with
# KNOCKOUT fills is drawn part by part: each such fill erases what is drawn before it instead of painting.
def render(svg):
    if KNOCKOUT not in svg:
        return render_plain(svg)
    parts = list(ELEMENT.finditer(svg))
    head, tail = svg[:parts[0].start()], svg[parts[-1].end():]
    canvas = None
    for part in parts:
        element = part.group(0)
        if KNOCKOUT in element:
            if canvas is None:
                continue
            hole = render_plain(head + element.replace(KNOCKOUT, 'fill="#fff"') + tail).getchannel("A")
            red, green, blue, alpha = canvas.split()
            canvas = Image.merge("RGBA", (red, green, blue, ImageChops.multiply(alpha, ImageChops.invert(hole))))
        else:
            layer = render_plain(head + element + tail).convert("RGBA")
            canvas = layer if canvas is None else Image.alpha_composite(canvas, layer)
    return canvas


def render_plain(svg):
    match = VIEWBOX.search(svg)
    height = round(SIZE * float(match.group(2)) / float(match.group(1))) if match else SIZE
    return Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode(), output_width=SIZE, output_height=height)))


# The drawn box in grid units: (left, top, right, bottom).
def drawn_box(svg):
    alpha = render(svg).convert("RGBA").split()[3].point(lambda value: 255 if value > ALPHA_THRESHOLD else 0)
    left, top, right, bottom = alpha.getbbox()
    unit = SIZE / GRID
    return left / unit, top / unit, right / unit, bottom / unit


def fit(box, area_side, max_side):
    width, height = box[2] - box[0], box[3] - box[1]
    return min(area_side / math.sqrt(width * height), max_side / max(width, height))


# The drawing scaled by scale about the box's middle, moved to the grid's middle, its strokes kept at their width.
def scaled(svg, box, scale):
    center_x, center_y = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
    body = svg[svg.index(">") + 1:svg.rindex("</svg>")]
    body = STROKE.sub(lambda match: f'stroke-width="{float(match.group(1)) / scale:.4f}"', body)
    head = svg[:svg.index(">") + 1]
    return (f'{head}<g transform="translate({GRID / 2:g} {GRID / 2:g}) scale({scale:.4f}) '
            f'translate({-center_x:.3f} {-center_y:.3f})">{body}</g></svg>')


def main():
    os.makedirs(OUT, exist_ok=True)
    sources = {os.path.splitext(os.path.basename(path))[0]: open(path).read()
               for path in sorted(glob.glob(os.path.join(SOURCE, "*.svg")))}
    teleporter_box = drawn_box(sources[TELEPORTER])
    teleporter_scale = fit(teleporter_box, TELEPORTER_AREA_SIDE, TELEPORTER_MAX_SIDE)
    layer_of = {name + suffix: name for name in LAYERED for suffix in LAYER_SUFFIXES}
    layer_of.update({name + suffix: plain for name, plain in LAYER_BOXES.items() for suffix in LAYER_SUFFIXES})
    layered_boxes = {name: drawn_box(sources[name]) for name in LAYERED}
    for name, svg in sources.items():
        if name in UNSCALED:
            final = svg
        elif name in TELEPORTER_PARTS:
            final = scaled(svg, teleporter_box, teleporter_scale)
        elif name in layer_of:
            box = layered_boxes[layer_of[name]]
            final = scaled(svg, box, fit(box, TARGET_AREA_SIDE, MAX_SIDE))
        else:
            box = drawn_box(svg)
            final = scaled(svg, box, fit(box, TARGET_AREA_SIDE, MAX_SIDE) * SCALES.get(name, 1.0))
        render(final).save(os.path.join(OUT, name + ".png"))
    print(f"{len(sources)} icons written to {OUT}")


if __name__ == "__main__":
    main()
