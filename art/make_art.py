"""Original art for Tenfold, drawn in code (no licences). Writes PNGs into the Unity Resources folder.

    python art/make_art.py [dest]
"""
import math
import os
import sys

import cairocffi as cairo

DEST = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "unity", "Tenfold", "Assets", "Resources", "Sprites")


def rgb(h, a=1.0):
    h = h.lstrip("#")
    return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)


def rrect(ctx, x, y, w, h, r):
    ctx.new_sub_path()
    ctx.arc(x + w - r, y + r, r, -math.pi / 2, 0)
    ctx.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    ctx.arc(x + r, y + h - r, r, math.pi / 2, math.pi)
    ctx.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2)
    ctx.close_path()


def save(surf, name):
    os.makedirs(DEST, exist_ok=True)
    surf.write_to_png(os.path.join(DEST, name))


def tile():
    S = 256
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    c = cairo.Context(s)
    # soft drop shadow
    for k in range(6):
        c.set_source_rgba(0, 0, 0, 0.05)
        rrect(c, 14 - k, 22 - k, S - 28 + 2 * k, S - 30 + 2 * k, 40 + k)
        c.fill()
    body = cairo.LinearGradient(0, 10, 0, S - 24)
    body.add_color_stop_rgba(0, 1, 1, 1, 1)
    body.add_color_stop_rgba(1, 0.80, 0.80, 0.80, 1)
    c.set_source(body)
    rrect(c, 12, 10, S - 24, S - 34, 40)
    c.fill()
    # bevel + gloss
    c.set_source_rgba(1, 1, 1, 0.55)
    rrect(c, 24, 18, S - 48, 62, 28)
    c.fill()
    c.set_source_rgba(0, 0, 0, 0.16)
    c.set_line_width(5)
    rrect(c, 14, 12, S - 28, S - 38, 38)
    c.stroke()
    save(s, "tile.png")


def round_btn():
    S = 256
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    c = cairo.Context(s)
    for k in range(6):
        c.set_source_rgba(0, 0, 0, 0.05)
        c.arc(S / 2, S / 2 + 12, 108 - 3 + k, 0, 2 * math.pi)
        c.fill()
    g = cairo.LinearGradient(0, 20, 0, S - 20)
    g.add_color_stop_rgba(0, 1, 1, 1, 1)
    g.add_color_stop_rgba(1, 0.78, 0.78, 0.78, 1)
    c.set_source(g)
    c.arc(S / 2, S / 2, 104, 0, 2 * math.pi)
    c.fill()
    c.set_source_rgba(1, 1, 1, 0.5)
    c.save()
    c.translate(S / 2, 84)
    c.scale(70, 40)
    c.arc(0, 0, 1, 0, 2 * math.pi)
    c.restore()
    c.fill()
    c.set_source_rgba(0, 0, 0, 0.16)
    c.set_line_width(5)
    c.arc(S / 2, S / 2, 102, 0, 2 * math.pi)
    c.stroke()
    save(s, "round.png")


def tile_flat():
    S = 256
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    c = cairo.Context(s)
    c.set_source_rgba(0, 0, 0, 0.22)
    rrect(c, 14, 24, S - 28, S - 34, 36)
    c.fill()
    c.set_source_rgba(1, 1, 1, 1)
    rrect(c, 14, 12, S - 28, S - 34, 36)
    c.fill()
    save(s, "tile_flat.png")
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    c = cairo.Context(s)
    c.set_source_rgba(0, 0, 0, 0.22)
    c.arc(S / 2, S / 2 + 10, 104, 0, 2 * math.pi)
    c.fill()
    c.set_source_rgba(1, 1, 1, 1)
    c.arc(S / 2, S / 2, 104, 0, 2 * math.pi)
    c.fill()
    save(s, "round_flat.png")


def tile_glass():
    S = 256
    for kind in ("tile", "round"):
        s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
        c = cairo.Context(s)

        def shape(inset=0):
            if kind == "tile":
                rrect(c, 14 + inset, 12 + inset, S - 28 - 2 * inset, S - 34 - 2 * inset, 36)
            else:
                c.new_sub_path()
                c.arc(S / 2, S / 2, 104 - inset, 0, 2 * math.pi)
        c.set_source_rgba(1, 1, 1, 0.38)
        shape()
        c.fill()
        g = cairo.LinearGradient(0, 12, 0, S * 0.55)
        g.add_color_stop_rgba(0, 1, 1, 1, 0.55)
        g.add_color_stop_rgba(1, 1, 1, 1, 0.0)
        c.set_source(g)
        shape(10)
        c.clip()
        c.rectangle(0, 0, S, S * 0.5)
        c.fill()
        c.reset_clip()
        c.set_source_rgba(1, 1, 1, 0.95)
        c.set_line_width(7)
        shape(3)
        c.stroke()
        save(s, kind + "_glass.png")


def tile_neon():
    S = 256
    for kind in ("tile", "round"):
        s = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
        c = cairo.Context(s)

        def shape(inset=0):
            if kind == "tile":
                rrect(c, 22 + inset, 20 + inset, S - 44 - 2 * inset, S - 44 - 2 * inset, 30)
            else:
                c.new_sub_path()
                c.arc(S / 2, S / 2, 96 - inset, 0, 2 * math.pi)
        c.set_source_rgba(1, 1, 1, 0.10)
        shape()
        c.fill()
        for w, a in ((26, 0.06), (18, 0.10), (12, 0.18)):
            c.set_source_rgba(1, 1, 1, a)
            c.set_line_width(w)
            shape()
            c.stroke()
        c.set_source_rgba(1, 1, 1, 1)
        c.set_line_width(8)
        shape()
        c.stroke()
        save(s, kind + "_neon.png")


def symbol(c, kind, x, y, r, col):
    c.set_source_rgba(*col)
    t = r * 0.28
    if kind in "+x":
        c.save()
        c.translate(x, y)
        if kind == "x":
            c.rotate(math.pi / 4)
        rrect(c, -r, -t / 2, 2 * r, t, t / 2)
        c.fill()
        rrect(c, -t / 2, -r, t, 2 * r, t / 2)
        c.fill()
        c.restore()
    elif kind == "-":
        rrect(c, x - r, y - t / 2, 2 * r, t, t / 2)
        c.fill()
    else:  # divide
        rrect(c, x - r, y - t / 2, 2 * r, t, t / 2)
        c.fill()
        c.arc(x, y - r * 0.62, t * 0.75, 0, 2 * math.pi)
        c.fill()
        c.arc(x, y + r * 0.62, t * 0.75, 0, 2 * math.pi)
        c.fill()


def background(W, H, name, u, top, bottom, glowc, symc, decor="symbols"):
    import random
    rnd = random.Random(name)
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    c = cairo.Context(s)
    g = cairo.LinearGradient(0, 0, 0, H)
    g.add_color_stop_rgba(0, *rgb(top))
    g.add_color_stop_rgba(1, *rgb(bottom))
    c.set_source(g)
    c.paint()
    glow = cairo.RadialGradient(W / 2, H * 0.28, 10, W / 2, H * 0.28, max(W, H) * 0.55)
    glow.add_color_stop_rgba(0, *rgb(glowc, 0.22))
    glow.add_color_stop_rgba(1, *rgb(glowc, 0.0))
    c.set_source(glow)
    c.paint()
    if decor == "stars":
        for _ in range(int(W * H / 5500)):
            x, y = rnd.random() * W, rnd.random() * H
            r = rnd.choice((1.2, 1.6, 2.2, 3.0)) * u
            c.set_source_rgba(*rgb("#ffffff", rnd.choice((0.25, 0.4, 0.6))))
            c.arc(x, y, r, 0, 2 * math.pi)
            c.fill()
    if decor == "leaves":
        for _ in range(int(W * H / 26000)):
            x, y = rnd.random() * W, rnd.random() * H
            c.save()
            c.translate(x, y)
            c.rotate(rnd.random() * math.pi)
            c.scale(rnd.choice((26, 36, 48)) * u, rnd.choice((10, 14, 18)) * u)
            c.arc(0, 0, 1, 0, 2 * math.pi)
            c.restore()
            c.set_source_rgba(*rgb("#6fe0a0", 0.06))
            c.fill()
    if decor == "grid":
        c.set_source_rgba(*rgb("#ffffff", 0.05))
        c.set_line_width(2 * u)
        step = 90 * u
        x = 0
        while x < W:
            c.move_to(x, 0)
            c.line_to(x, H)
            x += step
        y = 0
        while y < H:
            c.move_to(0, y)
            c.line_to(W, y)
            y += step
        c.stroke()
    if decor != "stars":
        kinds = "+-x/"
        step = 150 * u
        row = 0
        y = 70 * u
        while y < H + step:
            x = (70 if row % 2 == 0 else 145) * u
            while x < W + step:
                k = kinds[(row + int(x // step)) % 4]
                symbol(c, k, x, y, 26 * u, rgb(symc, 0.07))
                x += step
            y += 120 * u
            row += 1
    save(s, name)


BGS = {
    "bg_play": ("#0a1620", "#12394a", "#2fb5c0", "#4fd1d9", "symbols"),
    "bg_night": ("#070a1c", "#1d1b4b", "#6a5acd", "#9aa8ff", "stars"),
    "bg_dusk": ("#1a0f2e", "#5b2a4e", "#ff8a5c", "#ffb199", "symbols"),
    "bg_forest": ("#07160f", "#1b4a35", "#3ddc97", "#8be6b4", "leaves"),
    "bg_chalk": ("#141c20", "#26343a", "#5f8f9a", "#ffffff", "grid"),
}


if __name__ == "__main__":
    tile()
    round_btn()
    tile_flat()
    tile_glass()
    tile_neon()
    for n, (t, b, g, sy, d) in BGS.items():
        background(720, 1280, n + ".png", 1.0, t, b, g, sy, d)
        background(1280, 720, n + "_wide.png", 0.8, t, b, g, sy, d)
    print("art ->", os.path.abspath(DEST))
