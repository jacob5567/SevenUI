#!/usr/bin/env python3
"""Renders the object icons (art/objecticons/*.svg) to the PNGs the mod embeds (textures/objecticons/*.png).

The SVGs are the source: Round/Accent line drawings on a 30x30 grid, white lines with one colored detail, designed
on the G1 review pages. ObjectIcons loads the PNGs and shows them on Drifter's bag card and on pings and the Radar
Scanner's markers. multishop.svg is the whole three-terminal shop (what Drifter bags); terminal.svg is one of its
terminals. teleporter_mono.svg is the teleporter's lines in white, for the teleporter's own marker, which the game
tints by its charge state; teleporter_dot.svg is its red dot, drawn over the marker untinted. bag_weight.svg is the
weight sign on the bag panel, white so the panel tints it by weight. Each PNG is SIZE pixels square on a transparent
background.

Needs cairosvg (pip install cairosvg).
Usage: render_object_icons.py
"""
import glob
import os

import cairosvg

SIZE = 128
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOURCE = os.path.join(ROOT, "art", "objecticons")
OUT = os.path.join(ROOT, "textures", "objecticons")


def main():
    os.makedirs(OUT, exist_ok=True)
    paths = sorted(glob.glob(os.path.join(SOURCE, "*.svg")))
    for path in paths:
        name = os.path.splitext(os.path.basename(path))[0]
        cairosvg.svg2png(url=path, write_to=os.path.join(OUT, name + ".png"), output_width=SIZE, output_height=SIZE)
    print(f"{len(paths)} icons written to {OUT}")


if __name__ == "__main__":
    main()
