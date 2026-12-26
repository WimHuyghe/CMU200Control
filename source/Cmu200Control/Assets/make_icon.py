# CMU 200 Control - control software for the R&S CMU 200 radio communication tester
# Copyright (c) 2026 Wim Huyghe
# Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
# SPDX-License-Identifier: MIT

# Icon of CMU 200 Control: a wide white rhombus with the name on a blue ground, and a spectrum under it. The blue, the rhombus and the bold grotesque letters are a
# wink to the maker of the instrument; it is not the logo of Rohde & Schwarz. Small sizes have no letters: the spectrum is in the rhombus.
from PIL import Image, ImageDraw, ImageFont
import math, os
S = 1024; BLUE, DEEP, WHITE = (0, 158, 224), (0, 92, 158), (255, 255, 255)
def ground():
    g = Image.new("RGBA", (S, S)); d = ImageDraw.Draw(g)
    for y in range(S): t = y / (S - 1); d.line((0, y, S, y), fill=tuple(round(a + (b - a) * t) for a, b in zip(BLUE, DEEP)) + (255,))
    m = Image.new("L", (S, S), 0); ImageDraw.Draw(m).rounded_rectangle((24, 24, S - 24, S - 24), 176, fill=255); o = Image.new("RGBA", (S, S), (0, 0, 0, 0)); o.paste(g, (0, 0), m); return o
def rhombus(d, cx, cy, w, h, fill): d.polygon([(cx - w, cy), (cx, cy - h), (cx + w, cy), (cx, cy + h)], fill=fill)
def curve(peaks, x0, x1, base, high): return [(x0 + (x1 - x0) * i / 1000, base - high * sum(h * math.exp(-((i / 1000 - c) / w) ** 2 / 2) for c, h, w in peaks)) for i in range(1001)]
def big():
    im = ground(); d = ImageDraw.Draw(im); rhombus(d, S / 2, 340, 440, 248, WHITE); f = ImageFont.truetype("arialbd.ttf", 228); a, b, c, e = d.textbbox((0, 0), "CMU", font=f); d.text((S / 2 - (a + c) / 2, 340 - (b + e) / 2), "CMU", font=f, fill=DEEP)
    p = curve([(.29, .5, .022), (.71, 1, .024)], 120, S - 120, 880, 270)
    for q in range(len(p) - 1): d.line((p[q], p[q + 1]), fill=WHITE, width=36)
    for q in p: d.ellipse((q[0] - 18, q[1] - 18, q[0] + 18, q[1] + 18), fill=WHITE)
    return im
def small():
    im = ground(); d = ImageDraw.Draw(im); rhombus(d, S / 2, S / 2, 468, 420, WHITE); d.line([(290, 600), (430, 600), (S / 2, 330), (594, 600), (734, 600)], fill=DEEP, width=84, joint="curve"); return im
here = os.path.dirname(os.path.abspath(__file__)); a, b = big(), small(); a.resize((256, 256), Image.LANCZOS).save(os.path.join(here, "app.png"))
sizes = (16, 20, 24, 32, 40, 48, 64, 128, 256); im = [(b if s < 40 else a).resize((s, s), Image.LANCZOS) for s in sizes]; im[-1].save(os.path.join(here, "app.ico"), sizes=[(s, s) for s in sizes], append_images=im[:-1])
