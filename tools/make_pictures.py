#!/usr/bin/env python3
"""Draws the game's pictures (original art). Run from the repo root; needs cairocffi."""
import math, random
import cairocffi as cairo

W, H = 960, 600
OUT = 'GoldenSprings/Pictures/'

def rgb(c, a=1.0): return ((c >> 16 & 255)/255, (c >> 8 & 255)/255, (c & 255)/255, a)
def col(x, c, a=1.0): x.set_source_rgba(*rgb(c, a))
def rect(x, l, t, w, h, c, a=1.0): col(x, c, a); x.rectangle(l, t, w, h); x.fill()
def poly(x, c, pts, a=1.0):
    col(x, c, a); x.move_to(*pts[0])
    for p in pts[1:]: x.line_to(*p)
    x.close_path(); x.fill()
def oval(x, cx, cy, rx, ry, c, a=1.0):
    x.save(); x.translate(cx, cy); x.scale(rx, ry); x.arc(0, 0, 1, 0, 2*math.pi); x.restore(); col(x, c, a); x.fill()
def line(x, c, w, *pts):
    col(x, c); x.set_line_width(w); x.set_line_cap(cairo.LINE_CAP_ROUND); x.set_line_join(cairo.LINE_JOIN_ROUND)
    x.move_to(*pts[0])
    for p in pts[1:]: x.line_to(*p)
    x.stroke()
def text(x, s, cx, y, size, c):
    x.select_font_face('serif', cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD); x.set_font_size(size)
    w = x.text_extents(s)[2]; col(x, c); x.move_to(cx - w/2, y); x.show_text(s)

def sky(x, top=0x78b4e0, low=0xfbe3b0, sun=True):
    g = cairo.LinearGradient(0, 0, 0, 420); g.add_color_stop_rgb(0, *rgb(top)[:3]); g.add_color_stop_rgb(1, *rgb(low)[:3])
    x.set_source(g); x.paint()
    if sun:
        oval(x, 800, 100, 80, 80, 0xfff2b0, .35); oval(x, 800, 100, 46, 46, 0xffdd55)
        for cx, cy in ((180, 90), (480, 60)):
            for dx, dy, r in ((0, 0, 34), (38, -12, 40), (80, 2, 30)): oval(x, cx+dx, cy+dy, r, r*.7, 0xffffff, .9)
def hills(x, base=380, far=0x8fa6b8, near=0x8aa860):
    x.move_to(0, base); x.curve_to(150, base-200, 300, base-60, 450, base-150); x.curve_to(620, base-230, 760, base-40, 960, base-170)
    x.line_to(960, H); x.line_to(0, H); col(x, far); x.fill()
    x.move_to(0, base-20); x.curve_to(200, base-90, 420, base+40, 620, base-40); x.curve_to(780, base-100, 880, base-20, 960, base-50)
    x.line_to(960, H); x.line_to(0, H); col(x, near); x.fill()
def pine(x, cx, base, h):
    rect(x, cx-h*.045, base-h*.2, h*.09, h*.2, 0x6b4423)
    for i, (w, t) in enumerate(((.36, .15), (.29, .38), (.21, .6))):
        poly(x, (0x2f5d3a, 0x376b42, 0x40794a)[i], [(cx-h*w, base-h*t), (cx+h*w, base-h*t), (cx, base-h*(t+.4))])
def ground(x, top, c, seed, speck):
    rect(x, 0, top, W, H-top, c); r = random.Random(seed)
    for _ in range(260): oval(x, r.uniform(0, W), r.uniform(top+5, H), r.uniform(1, 5), 2, speck, .6)
def planks(x, l, t, w, h, c, dark, step=26):
    rect(x, l, t, w, h, c)
    for i in range(int(l)+step, int(l+w), step): line(x, dark, 2, (i, t), (i, t+h))
def window(x, l, t, w=70, h=70, lit=False):
    rect(x, l-6, t-6, w+12, h+12, 0x5a3a20); rect(x, l, t, w, h, 0xffd873 if lit else 0xbfe0ef)
    line(x, 0x5a3a20, 5, (l+w/2, t), (l+w/2, t+h)); line(x, 0x5a3a20, 5, (l, t+h/2), (l+w, t+h/2))
def door(x, l, t, w=80, h=140, c=0x6e4326):
    rect(x, l, t, w, h, c); line(x, 0x4a2a15, 3, (l+w/2, t+8), (l+w/2, t+h-8)); oval(x, l+w-14, t+h*.55, 5, 5, 0xe8c25a)
def sign(x, s, cx, t, w, size=34):
    rect(x, cx-w/2-5, t-5, w+10, 66, 0x5a3a20); rect(x, cx-w/2, t, w, 56, 0xf2e2bd); text(x, s, cx, t+39, size, 0x4a2a15)
def shop(x, l, w, c, dark, name, top=150, floor=480, size=34):
    rect(x, l-10, floor, w+20, 26, 0x8a6038)
    planks(x, l, top+60, w, floor-top-60, c, dark)
    poly(x, c, [(l, top+60), (l, top+10), (l+w*.25, top+10), (l+w*.35, top-30), (l+w*.65, top-30), (l+w*.75, top+10), (l+w, top+10), (l+w, top+60)])
    sign(x, name, l+w/2, top+15, w*.86, size)
def person(x, cx, base, coat, hat=None, s=1.0, hair=0x6b4423, skirt=False):
    if skirt: poly(x, coat, [(cx-14*s, base-80*s), (cx+14*s, base-80*s), (cx+38*s, base), (cx-38*s, base)])
    else:
        line(x, 0x3b3b52, 13*s, (cx-10*s, base-50*s), (cx-12*s, base)); line(x, 0x3b3b52, 13*s, (cx+10*s, base-50*s), (cx+12*s, base))
    poly(x, coat, [(cx-22*s, base-105*s), (cx+22*s, base-105*s), (cx+18*s, base-45*s), (cx-18*s, base-45*s)])
    line(x, coat, 11*s, (cx-20*s, base-100*s), (cx-34*s, base-58*s)); line(x, coat, 11*s, (cx+20*s, base-100*s), (cx+34*s, base-58*s))
    oval(x, cx, base-125*s, 19*s, 21*s, 0xe8b48c); oval(x, cx, base-139*s, 20*s, 11*s, hair)
    oval(x, cx-7*s, base-126*s, 2.4*s, 3*s, 0x2a1a10); oval(x, cx+7*s, base-126*s, 2.4*s, 3*s, 0x2a1a10)
    line(x, 0x8a3a2a, 2*s, (cx-7*s, base-115*s), (cx, base-112*s), (cx+7*s, base-115*s))
    if hat: oval(x, cx, base-143*s, 33*s, 7*s, hat); rect(x, cx-18*s, base-166*s, 36*s, 24*s, hat)
def dog(x, cx, base, s=1.0):
    """A golden retriever with a squeaky goose."""
    gold, dk = 0xe0a548, 0xc4862f
    x.save(); x.translate(cx, base); x.scale(s, s)
    line(x, gold, 18, (-50, -48), (-78, -76), (-80, -100))
    for lx in (-38, -20, 26, 42): line(x, dk if lx in (-20, 42) else gold, 15, (lx, -38), (lx, -6))
    oval(x, 0, -45, 56, 28, gold); oval(x, 45, -82, 30, 28, gold); oval(x, 70, -74, 22, 14, gold); oval(x, 30, -78, 13, 25, dk)
    oval(x, 55, -90, 3.5, 4, 0x2a1a10); oval(x, 90, -79, 6, 5, 0x2a1a10)
    oval(x, 82, -62, 22, 12, 0xffffff); line(x, 0xffffff, 8, (96, -66), (106, -84)); oval(x, 108, -87, 9, 8, 0xffffff)
    poly(x, 0xf08c28, [(114, -90), (128, -85), (114, -82)]); oval(x, 109, -89, 2, 2, 0x2a1a10)
    x.restore()
def creek(x, pts, w):
    line(x, 0x4f93c4, w, *pts); line(x, 0x7db8de, w*.55, *pts)
    r = random.Random(7)
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        for _ in range(9):
            t = r.random(); px, py = ax+(bx-ax)*t, ay+(by-ay)*t + r.uniform(-w*.25, w*.25); line(x, 0xdff2fb, 3, (px, py), (px+r.uniform(10, 26), py))
def rocks(x, spots):
    for cx, cy, r in spots: oval(x, cx, cy, r, r*.65, 0x8b8880); oval(x, cx-r*.2, cy-r*.2, r*.55, r*.3, 0xaaa79e)

def title(x):
    sky(x, 0x5d8fd0, 0xffc978); hills(x, 400)
    ground(x, 440, 0xc2955a, 1, 0x9a7140); creek(x, [(-20, 470), (230, 500), (330, 620)], 90)
    for t in ((60, 430, 180), (130, 410, 130), (900, 440, 210), (830, 415, 140)): pine(x, *t)
    rect(x, 205, 122, 550, 170, 0x5a3a20); rect(x, 215, 132, 530, 150, 0xf2e2bd)
    text(x, 'Golden Springs', 480, 205, 60, 0xb8791a); text(x, 'From Gold to the Stars', 480, 258, 36, 0x4a2a15)
    r = random.Random(3)
    for _ in range(26):
        cx, cy, s = r.uniform(30, 930), r.uniform(20, 112), r.uniform(3, 8)
        poly(x, 0xfff4c2, [(cx, cy-s*2), (cx+s*.45, cy-s*.45), (cx+s*2, cy), (cx+s*.45, cy+s*.45), (cx, cy+s*2), (cx-s*.45, cy+s*.45), (cx-s*2, cy), (cx-s*.45, cy-s*.45)])
    person(x, 420, 530, 0xa8432f, 0x6b4a28, 1.3); dog(x, 560, 535, 1.2)

def street(x):
    sky(x); hills(x, 340); ground(x, 400, 0xc79a62, 2, 0x9a7140)
    for l, w, c, d, t in ((20, 200, 0xa85a42, 0x7d3f2e, 150), (250, 220, 0xd9b77e, 0xab8b57, 120), (500, 200, 0x7f9a8c, 0x5c756a, 160), (730, 210, 0xb98a5a, 0x8d6238, 135)):
        planks(x, l, t+60, w, 400-t-60, c, d); rect(x, l, t+20, w, 45, c); window(x, l+22, 290); door(x, l+w-92, 270, 66, 130)
    for s, cx in (('BEDS', 120), ('STORE', 360), ('ASSAY', 600), ('EATS', 835)): sign(x, s, cx, 190, 150, 30)
    person(x, 320, 520, 0x3f6f9c, 0x4a3420, 1.0); person(x, 660, 480, 0x8a4a7a, None, .9, skirt=True)
    dog(x, 480, 555, 1.0)

def at_creek(x):
    sky(x); hills(x, 330); ground(x, 360, 0x9db566, 3, 0x6f8c44)
    for t in ((80, 370, 200), (170, 355, 140), (780, 365, 170), (890, 385, 220)): pine(x, *t)
    creek(x, [(-30, 470), (240, 440), (520, 500), (760, 455), (990, 490)], 130)
    ground_r = [(120, 560, 50), (210, 575, 28), (700, 560, 60), (860, 550, 34), (420, 420, 22)]; rocks(x, ground_r)
    person(x, 430, 490, 0xa8432f, 0x6b4a28, 1.3); oval(x, 500, 440, 52, 17, 0x5d5d66); oval(x, 500, 437, 42, 11, 0x8d7a52)
    for dx, dy in ((-18, 0), (2, 3), (16, -3), (-4, -4)): oval(x, 500+dx, 437+dy, 4, 3, 0xffd637)

def rockface(x):
    sky(x); hills(x, 330); ground(x, 450, 0xb4936a, 4, 0x8a6c48)
    poly(x, 0x8d8378, [(430, 480), (500, 210), (590, 90), (720, 130), (830, 40), (960, 90), (960, 480)])
    poly(x, 0x766c63, [(590, 90), (640, 250), (560, 480), (700, 480), (720, 130)]); poly(x, 0xa29789, [(830, 40), (780, 260), (860, 480), (960, 480), (960, 90)])
    line(x, 0xf2c94c, 9, (545, 260), (610, 300), (600, 345), (670, 375)); line(x, 0xf2c94c, 6, (760, 170), (800, 220), (855, 225))
    for t in ((80, 450, 230), (190, 430, 160)): pine(x, *t)
    person(x, 420, 525, 0x3f6f9c, 0x4a3420, 1.3); line(x, 0x6b4423, 10, (462, 450), (530, 370)); line(x, 0x55575e, 12, (495, 350), (532, 368), (558, 402))
    rocks(x, [(560, 510, 38), (620, 530, 26), (520, 545, 20), (300, 560, 30)])

def indoors(x, wall, dark, floor=0x8a6038):
    planks(x, 0, 0, W, 420, wall, dark, 60); rect(x, 0, 420, W, H-420, floor)
    for y in range(450, H, 34): line(x, 0x6e4a2a, 2, (0, y), (W, y))
    rect(x, 0, 410, W, 14, dark)
def lamp(x, cx, y):
    line(x, 0x3a2a1a, 3, (cx, 0), (cx, y-30)); oval(x, cx, y, 70, 70, 0xffdd77, .25); rect(x, cx-16, y-24, 32, 44, 0xffd35a); rect(x, cx-22, y-32, 44, 10, 0x4a3a2a); rect(x, cx-22, y+18, 44, 10, 0x4a3a2a)

def boarding(x):
    indoors(x, 0xc99f78, 0xa37c56); window(x, 90, 100, 150, 130); sign(x, "Widow Bell's", 480, 45, 320); lamp(x, 760, 140)
    rect(x, 640, 300, 270, 130, 0x6b4423); rect(x, 650, 280, 260, 60, 0xf3ead8); rect(x, 650, 310, 260, 60, 0x8a3a3a); oval(x, 690, 290, 34, 18, 0xffffff)
    person(x, 330, 450, 0x4a4a6a, None, 1.5, hair=0xb5b0a8, skirt=True)
    rect(x, 130, 420, 450, 26, 0x5a3a20); line(x, 0x5a3a20, 18, (160, 440), (150, 570)); line(x, 0x5a3a20, 18, (550, 440), (560, 570))
    for cx in (210, 350, 490):
        oval(x, cx, 418, 42, 10, 0xf3ead8); oval(x, cx, 411, 24, 9, 0xb5702f)
        line(x, 0xffffff, 3, (cx, 390), (cx-8, 374), (cx, 356))

def assayer(x):
    indoors(x, 0xa9b097, 0x838a72); sign(x, 'ASSAY OFFICE', 480, 45, 380); window(x, 80, 130, 130, 120); lamp(x, 820, 150)
    person(x, 480, 420, 0x2f3f4f, 0x22303c, 1.6, hair=0x8a8a8a)
    planks(x, 150, 370, 660, 170, 0x8a5a32, 0x6b4423, 110); rect(x, 135, 350, 690, 30, 0x6b4423)
    line(x, 0xc9a13b, 8, (290, 350), (290, 250)); line(x, 0xc9a13b, 8, (220, 258), (360, 246))
    for cx, cy in ((220, 258), (360, 246)):
        line(x, 0xc9a13b, 2, (cx, cy), (cx-32, cy+55)); line(x, 0xc9a13b, 2, (cx, cy), (cx+32, cy+55)); oval(x, cx, cy+57, 36, 9, 0xc9a13b)
    oval(x, 220, 308, 16, 8, 0xffd637)
    for i in range(4):
        for j in range(4-i): oval(x, 620+j*38+i*19, 340-i*14, 20, 9, 0xe0a82e); oval(x, 620+j*38+i*19, 336-i*14, 17, 6, 0xffd95a)
    rect(x, 520, 320, 70, 30, 0x7a2e2e); line(x, 0xf3ead8, 3, (526, 332), (584, 332))

def store(x):
    indoors(x, 0xd9b77e, 0xab8b57); sign(x, "Hattie's General Store", 480, 30, 500)
    r = random.Random(9)
    for y in (180, 270):
        for side in (40, 620):
            rect(x, side, y, 300, 14, 0x6b4423)
            for i in range(5):
                c = r.choice((0xa8432f, 0x3f6f9c, 0x6a8f4e, 0xc9932e, 0x8a4a7a)); h = r.uniform(34, 62)
                rect(x, side+12+i*58, y-h, 42, h, c); rect(x, side+18+i*58, y-h*.62, 30, 14, 0xf3ead8)
    person(x, 480, 400, 0x6a8f4e, None, 1.55, hair=0x8a4a22, skirt=True)
    planks(x, 200, 370, 560, 160, 0x9a6a3c, 0x75502c, 80); rect(x, 185, 350, 590, 28, 0x6b4423)
    for cx in (90, 860):
        oval(x, cx, 540, 55, 16, 0x6b4423); planks(x, cx-55, 440, 110, 100, 0x9a6a3c, 0x6b4423, 22); oval(x, cx, 440, 55, 16, 0x75502c)
        line(x, 0x55575e, 6, (cx-55, 465), (cx+55, 465)); line(x, 0x55575e, 6, (cx-55, 515), (cx+55, 515))
    oval(x, 290, 335, 30, 22, 0xd8d0b8); oval(x, 670, 346, 44, 10, 0x8d8d96)

def goose(x):
    indoors(x, 0xb0714a, 0x8a5234); sign(x, 'The Golden Goose', 480, 35, 440); lamp(x, 140, 160); lamp(x, 820, 160)
    oval(x, 480, 225, 78, 46, 0xf2c23e); line(x, 0xf2c23e, 24, (535, 210), (565, 140)); oval(x, 575, 135, 28, 23, 0xf2c23e)
    poly(x, 0xe0701c, [(598, 128), (640, 140), (598, 148)]); oval(x, 580, 128, 4, 5, 0x2a1a10); poly(x, 0xd9a521, [(430, 215), (500, 200), (520, 240), (440, 250)])
    person(x, 270, 470, 0x7a2e4a, None, 1.35, hair=0x3a2a1a, skirt=True); person(x, 690, 470, 0x3f6f9c, 0x6b4a28, 1.25)
    oval(x, 480, 440, 170, 42, 0x6b4423); line(x, 0x5a3a20, 26, (480, 460), (480, 570)); oval(x, 480, 430, 165, 36, 0x9a6a3c)
    for cx in (400, 480, 560): oval(x, cx, 426, 34, 11, 0xf3ead8); oval(x, cx, 418, 20, 10, 0x9a4f22)

def cabin(x):
    sky(x); hills(x, 350); ground(x, 400, 0x9db566, 5, 0x6f8c44)
    for t in ((90, 420, 250), (200, 400, 170), (860, 415, 230)): pine(x, *t)
    rect(x, 620, 170, 52, 130, 0x8b8880)
    for i, (cx, cy) in enumerate(((650, 140), (668, 105), (695, 72))): oval(x, cx, cy, 18+i*6, 15+i*4, 0xf4f4f4, .85)
    poly(x, 0xa9713f, [(300, 290), (480, 180), (700, 290)])
    for y in range(285, 470, 30): rect(x, 310, y, 380, 28, 0x9a6a3c); oval(x, 310, y+14, 14, 14, 0xd9b77e); oval(x, 690, y+14, 14, 14, 0xd9b77e)
    poly(x, 0x6b4423, [(270, 300), (480, 165), (730, 300), (710, 318), (480, 195), (290, 318)])
    door(x, 455, 345, 85, 130); window(x, 350, 350, lit=True); window(x, 585, 350, lit=True)
    r = random.Random(11)
    for _ in range(60):
        px, py = r.uniform(120, 860), r.uniform(500, 590); oval(x, px, py, 6, 6, r.choice((0xffffff, 0xf2c23e, 0xd96a8a))); oval(x, px, py, 2, 2, 0x8a5a10)
    dog(x, 270, 525, 1.0)

def cabin_site(x):
    sky(x); hills(x, 350); ground(x, 400, 0x9db566, 5, 0x6f8c44)
    for t in ((90, 420, 250), (200, 400, 170), (860, 415, 230)): pine(x, *t)
    poly(x, 0xb4936a, [(300, 450), (660, 450), (730, 540), (260, 540)])
    for px, py in ((300, 450), (660, 450), (730, 540), (260, 540)): line(x, 0x6b4423, 10, (px, py), (px, py-40))
    line(x, 0xf3ead8, 3, (300, 415), (660, 415), (730, 505), (260, 505), (300, 415))
    for i, (l, y) in enumerate(((380, 510), (420, 482), (400, 525))): log(x, l, y, 170, 16)
    sign(x, 'My Claim to Home', 480, 250, 330); line(x, 0x6b4423, 12, (480, 312), (480, 440))
    dog(x, 160, 545, 1.0)

def stump(x, cx, y, r): rect(x, cx-r, y-r*.7, r*2, r*.9, 0x7a5232); oval(x, cx, y+r*.2, r, r*.35, 0x7a5232); oval(x, cx, y-r*.7, r, r*.38, 0xd9b77e); oval(x, cx, y-r*.7, r*.5, r*.18, 0xb8905a)
def log(x, l, y, w, r): rect(x, l, y-r, w, r*2, 0x8a5a32); oval(x, l, y, r*.5, r, 0x8a5a32); oval(x, l+w, y, r*.5, r, 0xd9b77e); oval(x, l+w, y, r*.25, r*.5, 0xb8905a)

def woodlot(x):
    sky(x); hills(x, 340); ground(x, 390, 0x8ba45c, 6, 0x67823f)
    for i, h in enumerate((200, 260, 180, 290, 210, 250, 190)): pine(x, 40+i*75, 410+(i % 2)*18, h)
    pine(x, 880, 500, 380)
    stump(x, 300, 520, 46); stump(x, 130, 555, 30); log(x, 560, 540, 190, 28); log(x, 590, 490, 150, 26)
    person(x, 440, 535, 0xa8432f, 0x6b4a28, 1.3); line(x, 0x6b4423, 10, (482, 455), (520, 370)); poly(x, 0x9a9ca4, [(505, 362), (545, 355), (552, 398), (522, 388)])

def sawmill(x):
    sky(x); hills(x, 340); ground(x, 420, 0xc2a06a, 7, 0x9a7a48)
    planks(x, 90, 200, 420, 240, 0xa9713f, 0x80522b, 34); poly(x, 0x6b4423, [(60, 215), (300, 95), (540, 215)]); sign(x, "Ashby's Sawmill", 300, 225, 340); door(x, 130, 310, 100, 130, 0x4a2a15); window(x, 370, 320)
    cx, cy, r = 650, 390, 95
    pts = []
    for i in range(48):
        a = i*math.pi/24; rr = r if i % 2 else r*.86; pts.append((cx+rr*math.cos(a), cy+rr*math.sin(a)))
    poly(x, 0xb9bcc4, pts); oval(x, cx, cy, 20, 20, 0x55575e)
    rect(x, 540, 415, 260, 26, 0x6b4423); line(x, 0x6b4423, 16, (560, 440), (550, 520)); line(x, 0x6b4423, 16, (780, 440), (790, 520))
    for row in range(4):
        for i in range(4-row): log(x, 50+i*62+row*31, 560-row*34, 40, 18)
    for i in range(6): rect(x, 780+i % 2*8, 550-i*17, 150, 13, 0xe2c08a)
    person(x, 480, 525, 0x6a8f4e, 0x4a3420, 1.25)

def night(x):
    sky(x, 0x0e1638, 0x2c3a6e, sun=False); r = random.Random(13)
    for _ in range(140): oval(x, r.uniform(0, W), r.uniform(0, 330), *(2*[r.uniform(1, 2.8)]), 0xfff4c2)
    oval(x, 780, 110, 52, 52, 0xf4efd0); oval(x, 802, 96, 46, 46, 0x1a2450)
    hills(x, 390, 0x1d2850, 0x1b3330); ground(x, 450, 0x233a30, 8, 0x17281f)
    for t in ((80, 470, 220), (880, 480, 260), (790, 450, 150)): pine(x, *t)
    poly(x, 0xcfc2a0, [(250, 500), (400, 340), (550, 500)]); poly(x, 0x4a3a2a, [(400, 390), (350, 500), (450, 500)])
    oval(x, 660, 500, 100, 60, 0xffb347, .22); log(x, 615, 515, 80, 10)
    poly(x, 0xf0702a, [(625, 510), (660, 415), (695, 510)]); poly(x, 0xffd34a, [(642, 510), (662, 450), (682, 510)])

def infant(x, cx, cy, s=1.0, cry=False):
    """A swaddled baby; (cx, cy) is the middle of the face."""
    oval(x, cx+26*s, cy+14*s, 46*s, 24*s, 0xf3ead8); line(x, 0xd9c9a8, 3*s, (cx+14*s, cy+2*s), (cx+40*s, cy+30*s))
    oval(x, cx, cy, 24*s, 22*s, 0xf2c4a0); line(x, 0x8a5a32, 3*s, (cx-2*s, cy-21*s), (cx+5*s, cy-27*s), (cx+10*s, cy-20*s))
    if cry:
        line(x, 0x2a1a10, 2*s, (cx-13*s, cy-8*s), (cx-5*s, cy-4*s)); line(x, 0x2a1a10, 2*s, (cx+13*s, cy-8*s), (cx+5*s, cy-4*s)); oval(x, cx, cy+8*s, 7*s, 8*s, 0x8a3a2a)
        oval(x, cx-18*s, cy+2*s, 3*s, 5*s, 0x7db8de); oval(x, cx+18*s, cy+2*s, 3*s, 5*s, 0x7db8de)
    else:
        for d in (-9, 9): line(x, 0x2a1a10, 2*s, (cx+(d-5)*s, cy-4*s), (cx+d*s, cy-1*s), (cx+(d+5)*s, cy-4*s))
        line(x, 0x8a3a2a, 2*s, (cx-6*s, cy+8*s), (cx, cy+11*s), (cx+6*s, cy+8*s))
    oval(x, cx-13*s, cy+6*s, 5*s, 3*s, 0xe8908a, .7); oval(x, cx+13*s, cy+6*s, 5*s, 3*s, 0xe8908a, .7)
def home(x):
    indoors(x, 0xb98a5a, 0x8d6238); window(x, 90, 110, 140, 120, lit=True); lamp(x, 820, 150); oval(x, 480, 520, 330, 60, 0x8a3a3a, .5)
def mother(x, cx, base, s): person(x, cx, base, 0x6a5a8a, None, s, hair=0x6b4423, skirt=True)

def baby_nurse(x):
    home(x)
    line(x, 0x5a3a20, 16, (370, 180), (370, 540)); rect(x, 370, 420, 210, 20, 0x5a3a20); line(x, 0x5a3a20, 14, (565, 430), (570, 540))
    mother(x, 470, 540, 2.3)
    poly(x, 0x3f6f9c, [(400, 320), (545, 330), (540, 390), (420, 385)]); infant(x, 440, 330, 1.3); line(x, 0xe8b48c, 18, (400, 375), (520, 385))

def baby_change(x):
    home(x); planks(x, 240, 400, 480, 150, 0x9a6a3c, 0x75502c, 80); rect(x, 225, 380, 510, 28, 0x6b4423)
    mother(x, 480, 400, 1.9)
    poly(x, 0xffffff, [(360, 362), (600, 362), (540, 392), (420, 392)]); infant(x, 440, 345, 1.4)
    for i in range(4): rect(x, 640, 360-i*12, 80, 10, 0xfaf7ee)
    line(x, 0x8d8d96, 4, (270, 372), (330, 372)); oval(x, 270, 372, 6, 6, 0x8d8d96)

def baby_rock(x):
    home(x); mother(x, 470, 550, 2.4); infant(x, 440, 320, 1.4)
    line(x, 0xe8b48c, 18, (405, 372), (525, 368))
    for px, py in ((640, 220), (700, 170), (620, 130)): oval(x, px, py, 14, 10, 0x4a2a15); line(x, 0x4a2a15, 5, (px+12, py), (px+12, py-46), (px+28, py-36))

def tub(x, l, t, w, h):
    oval(x, l+w/2, t+h, w/2, 24, 0x6b4423); planks(x, l, t, w, h, 0x9a6a3c, 0x6b4423, 34); line(x, 0x55575e, 8, (l, t+22), (l+w, t+22)); line(x, 0x55575e, 8, (l, t+h-18), (l+w, t+h-18))
def bubbles(x, l, t, w, seed):
    r = random.Random(seed)
    for _ in range(40):
        px, py, rr = r.uniform(l, l+w), r.uniform(t-14, t+12), r.uniform(6, 17); oval(x, px, py, rr, rr, 0xffffff, .9); oval(x, px-rr*.3, py-rr*.3, rr*.25, rr*.25, 0xbfe0ef)

def baby_bath(x):
    home(x); mother(x, 700, 540, 2.0); oval(x, 420, 390, 140, 30, 0x7db8de)
    infant(x, 400, 335, 1.7); tub(x, 280, 390, 280, 140); bubbles(x, 290, 390, 260, 21); line(x, 0xe8b48c, 17, (650, 345), (520, 375))
    poly(x, 0x75502c, [(590, 520), (660, 520), (645, 542), (605, 542)]); line(x, 0x5a3a20, 4, (625, 520), (625, 480)); poly(x, 0xf3ead8, [(628, 482), (655, 512), (628, 512)])

def baby_wash(x):
    sky(x); hills(x, 340); ground(x, 400, 0x9db566, 22, 0x6f8c44)
    for t in ((80, 420, 240), (900, 420, 250)): pine(x, *t)
    for px in (170, 800): line(x, 0x6b4423, 14, (px, 170), (px, 430))
    line(x, 0xf3ead8, 4, (170, 185), (480, 215), (800, 185))
    for i, px in enumerate((230, 340, 450, 560, 670)):
        y = 208 if 300 < px < 640 else 196
        rect(x, px, y, 70, 78, 0xfaf7ee); rect(x, px+8, y-8, 9, 20, 0x9a6a3c); rect(x, px+53, y-8, 9, 20, 0x9a6a3c)
    mother(x, 370, 540, 1.6); tub(x, 440, 440, 200, 100); bubbles(x, 450, 440, 180, 23); dog(x, 760, 550, 1.0)

def cradle(x):
    home(x)
    for d in (0,): line(x, 0x5a3a20, 18, (250, 500), (330, 540), (480, 555), (630, 540), (710, 500))
    poly(x, 0x9a6a3c, [(270, 390), (690, 390), (640, 530), (320, 530)])
    poly(x, 0x75502c, [(270, 390), (270, 270), (340, 250), (390, 320), (390, 390)])
    infant(x, 410, 372, 1.9); poly(x, 0x3f6f9c, [(450, 372), (680, 380), (650, 440), (430, 430)]); rect(x, 290, 420, 380, 14, 0x75502c)
    for px, py, sz in ((560, 250, 34), (610, 200, 26), (650, 160, 20)): text(x, 'z', px, py, sz*2, 0x4a2a15)

def creek_side(x, seed, flow, width, stones=(), stake=False):
    """A stretch of the creek bank."""
    sky(x); hills(x, 330); ground(x, 380, 0xa8a870, seed, 0x7f8050)
    for t in ((70, 400, 220), (890, 395, 240), (810, 390, 150)): pine(x, *t)
    creek(x, flow, width); rocks(x, stones)
    if stake:
        line(x, 0x6b4423, 12, (170, 500), (170, 380)); sign(x, 'My Claim', 170, 350, 190, 30)
    person(x, 560, 545, 0xa8432f, 0x6b4a28, 1.25); oval(x, 610, 500, 46, 13, 0x6e7078); oval(x, 610, 496, 36, 8, 0x3f434c); dog(x, 790, 550, .9)

def bend(x): creek_side(x, 12, [(960, 420), (520, 420), (330, 480), (330, 640)], 120, ((240, 440, 22), (600, 380, 16)))
def gravel_bar(x): creek_side(x, 13, [(-20, 440), (980, 470)], 130, tuple((c, 540+(c % 3)*18, 20+(c % 4)*9) for c in range(40, 960, 82)))
def claim_ground(x): creek_side(x, 14, [(980, 410), (600, 470), (360, 620)], 110, ((420, 470, 20), (880, 470, 26)), True)

def sewing(x):
    indoors(x, 0xc99f78, 0xa37c56)
    rect(x, 90, 400, 250, 24, 0x6e4326); line(x, 0x4a2a15, 14, (115, 424), (115, 520)); line(x, 0x4a2a15, 14, (315, 424), (315, 520))
    poly(x, 0x5f86b5, [(130, 398), (230, 370), (300, 398), (270, 440), (160, 436)])
    person(x, 480, 520, 0x5f86b5, None, 1.9, skirt=True)
    poly(x, 0xf3ead8, [(420, 390), (545, 385), (575, 460), (400, 468)]); line(x, 0xc0c4cc, 4, (505, 372), (540, 410))
    line(x, 0xa8432f, 2, (540, 410), (590, 380), (560, 450), (520, 430))
    oval(x, 210, 372, 22, 16, 0xa8432f); oval(x, 270, 385, 12, 14, 0xc9ced6); dog(x, 760, 540, 1.1)

def garden(x, stage):
    winter = stage == 'winter'
    sky(x, 0x9fb4c8, 0xe8edf2) if winter else sky(x)
    hills(x, 350); ground(x, 400, 0xeef2f5 if winter else 0x9db566, 15, 0xc8d2da if winter else 0x6f8c44)
    planks(x, 40, 250, 210, 190, 0x9a6a3c, 0x6b4423, 30); poly(x, 0x6b4423, [(20, 262), (145, 175), (270, 262)]); door(x, 110, 330, 66, 110)
    poly(x, 0xdfe5ea if winter else 0x8a6038, [(300, 420), (860, 420), (930, 570), (250, 570)])
    for i in range(4):
        y = 445 + i*34; line(x, 0x6b4423, 6, (320-i*14, y), (850+i*14, y))
        for j in range(8):
            cx = 345 - i*10 + j*66
            if stage == 'growing': oval(x, cx, y-9, 12, 11, 0x4f9a45)
            elif stage == 'ripe':
                oval(x, cx, y-14, 22, 18, 0x3f8a3a); oval(x, cx+9, y-8, 9, 9, (0xd9412e, 0xf2a23e, 0x7d3f98, 0xd9412e)[i])
    if stage == 'ripe': oval(x, 215, 535, 44, 26, 0xc99a55); oval(x, 215, 522, 34, 12, 0xd9412e)
    if not winter: line(x, 0x6b4423, 9, (890, 390), (940, 540)); rect(x, 868, 380, 42, 16, 0x6e7078)
    dog(x, 140, 560, .85)

def strongbox(x):
    indoors(x, 0xc99f78, 0xa37c56)
    rect(x, 330, 340, 300, 190, 0x4b4f58); rect(x, 330, 300, 300, 56, 0x636873)
    for l in (350, 470, 592): rect(x, l, 300, 18, 230, 0x2f3238)
    oval(x, 480, 400, 24, 24, 0xe8c25a); rect(x, 474, 402, 12, 34, 0x2f3238)
    for i in range(14): oval(x, 660+(i % 5)*30, 525-(i // 5)*13, 16, 7, 0xf2c23e)
    dog(x, 170, 540, 1.1)

def dog_pen(x):
    sky(x); hills(x, 350); ground(x, 400, 0x9db566, 16, 0x6f8c44)
    pine(x, 870, 420, 260)
    rect(x, 130, 330, 190, 130, 0x9a6a3c); poly(x, 0x6b4423, [(110, 340), (225, 262), (340, 340)]); oval(x, 225, 430, 40, 46, 0x2a1a10)
    dog(x, 520, 500, 1.3)
    for px in range(90, 930, 62): line(x, 0x8a5a32, 11, (px, 560), (px, 460))
    for y in (485, 530): line(x, 0x8a5a32, 9, (90, y), (900, y))

def jumper_scene(x, mood):
    sky(x); hills(x, 330); ground(x, 390, 0xa8a870, 17, 0x7f8050)
    for t in ((80, 410, 230), (880, 405, 250)): pine(x, *t)
    creek(x, [(-20, 440), (980, 455)], 80)
    if mood == 'faceoff':
        person(x, 330, 550, 0xa8432f, 0x6b4a28, 1.5); dog(x, 180, 555, 1.0)
        person(x, 660, 550, 0x4a5048, 0x222222, 1.5); rect(x, 640, 358, 42, 14, 0x2b2b2b)
    elif mood == 'beaten':
        # The jumper is flat on his back with X marks for eyes.
        poly(x, 0x4a5048, [(470, 520), (660, 505), (670, 560), (480, 560)]); line(x, 0x3b3b52, 24, (660, 530), (790, 515)); line(x, 0x3b3b52, 24, (660, 550), (800, 560))
        oval(x, 420, 525, 52, 50, 0xe8b48c); oval(x, 420, 488, 52, 20, 0x3b2a1a)
        for cx in (402, 440): line(x, 0x2a1a10, 6, (cx-10, 512), (cx+10, 530)); line(x, 0x2a1a10, 6, (cx+10, 512), (cx-10, 530))
        oval(x, 423, 550, 12, 8, 0x8a3a2a); oval(x, 290, 560, 46, 16, 0x222222)
        person(x, 190, 545, 0xa8432f, 0x6b4a28, 1.5); dog(x, 880, 555, .9)
    else:
        # Knocked out: little birds circle her head.
        poly(x, 0xa8432f, [(300, 510), (520, 500), (600, 565), (290, 565)]); oval(x, 250, 525, 56, 54, 0xe8b48c); oval(x, 250, 486, 58, 24, 0x6b4423)
        for cx in (232, 270): line(x, 0x2a1a10, 5, (cx-9, 524), (cx+9, 524))
        line(x, 0x8a3a2a, 4, (232, 554), (245, 548), (258, 555), (270, 549))
        for i, (bx, by) in enumerate(((150, 430), (235, 395), (330, 425), (300, 462))):
            c = (0x2f7fd0, 0xf2c23e, 0xd9412e, 0x3f9a55)[i]
            oval(x, bx, by, 20, 15, c); oval(x, bx+17, by-10, 11, 10, c); poly(x, 0xf2a23e, [(bx+26, by-12), (bx+40, by-8), (bx+26, by-4)])
            oval(x, bx+20, by-13, 2.5, 2.5, 0x111111); line(x, c, 7, (bx-6, by-4), (bx-28, by-22))
        dog(x, 700, 555, 1.2)

def thief(x, chased):
    sky(x, 0x14213d, 0x3b4a6b, sun=False); oval(x, 790, 100, 44, 44, 0xf3ead8); oval(x, 808, 88, 40, 40, 0x1c2a49)
    hills(x, 330, 0x26324a, 0x2c3f33); ground(x, 390, 0x4a5040, 18, 0x363c2e)
    creek(x, [(-20, 440), (980, 455)], 70)
    poly(x, 0x8a4a3a, [(90, 520), (380, 510), (430, 565), (80, 565)]); oval(x, 100, 525, 44, 42, 0xc99a78); oval(x, 100, 496, 46, 18, 0x4a2f1a)
    line(x, 0x2a1a10, 4, (86, 524), (102, 524)); line(x, 0x2a1a10, 4, (112, 524), (126, 524))
    if chased:
        person(x, 800, 545, 0x2f3440, 0x111111, 1.35); dog(x, 590, 555, 1.25)
        for i in range(3): line(x, 0xd8d8d8, 5, (870+i*16, 420+i*40), (940, 420+i*40))
    else:
        person(x, 470, 550, 0x2f3440, 0x111111, 1.35); oval(x, 530, 495, 26, 30, 0x8a6a3a); oval(x, 530, 468, 14, 8, 0x5a4020)
        oval(x, 556, 530, 9, 9, 0xf2c23e); oval(x, 578, 545, 9, 9, 0xf2c23e)

def mule_beast(x, cx, base, s=1.0, bags=True):
    """A brown mule with long ears, wearing saddlebags."""
    br, dk = 0x8a6a50, 0x5a4232
    x.save(); x.translate(cx, base); x.scale(s, s)
    line(x, dk, 9, (-100, -135), (-125, -95), (-122, -60))
    for lx in (-78, -50, 45, 75): line(x, dk if lx in (-50, 75) else br, 17, (lx, -90), (lx, -5)); oval(x, lx, -4, 12, 7, 0x2a1a10)
    oval(x, 0, -115, 104, 52, br); poly(x, br, [(55, -145), (105, -215), (140, -190), (100, -105)])
    oval(x, 138, -198, 34, 28, br); oval(x, 165, -180, 25, 19, 0xd8c4a8); oval(x, 170, -180, 4, 5, 0x2a1a10); oval(x, 140, -206, 4, 5, 0x2a1a10)
    for ex in (108, 136): poly(x, br, [(ex, -215), (ex+4, -285), (ex+22, -218)]); poly(x, 0xd8a090, [(ex+5, -220), (ex+7, -268), (ex+15, -220)])
    line(x, dk, 8, (62, -160), (108, -222))
    if bags:
        line(x, 0x4a2a15, 9, (-20, -166), (-20, -75)); rect(x, -58, -135, 72, 62, 0xa4602e); rect(x, -58, -135, 72, 20, 0x7a4420)
        oval(x, -22, -112, 6, 6, 0xf2c23e)
    x.restore()

def stable_scene(x, occupied):
    sky(x); hills(x, 350); ground(x, 400, 0x9db566, 24, 0x6f8c44); pine(x, 890, 420, 250)
    rect(x, 110, 250, 480, 250, 0x9a6a3c); planks(x, 110, 250, 480, 250, 0x9a6a3c, 0x6b4423, 34)
    poly(x, 0x6b4423, [(80, 265), (350, 140), (620, 265)]); rect(x, 250, 300, 200, 200, 0x2a1a10)
    for px, py in ((150, 500), (190, 520), (510, 505)): oval(x, px, py, 46, 18, 0xd9b84a)
    if occupied: mule_beast(x, 650, 545, 1.15, bags=True); dog(x, 150, 560, .85)
    else: rect(x, 290, 420, 120, 80, 0xd9b84a); dog(x, 690, 545, 1.1)

def meeting(x, man):
    sky(x, 0x8cc0e8, 0xfbd9b0); hills(x, 340); ground(x, 400, 0xc2a574, 25, 0x9a8054)
    for t in ((80, 420, 240), (900, 415, 230)): pine(x, *t)
    if man:
        person(x, 340, 550, 0x6a5a8a, None, 1.6, skirt=True); person(x, 600, 550, 0x4a6a48, 0x6b4a28, 1.65, hair=0x3a2a1a)
    else:
        person(x, 340, 550, 0xa8432f, 0x6b4a28, 1.65); person(x, 600, 550, 0x4f7fa8, None, 1.6, hair=0xb0702a, skirt=True)
    dog(x, 800, 555, .9)

def wedding(x):
    sky(x); hills(x, 340); ground(x, 400, 0x9db566, 26, 0x6f8c44)
    for i in range(24):
        a = math.pi*(1 + i/23); px, py = 480+230*math.cos(a), 360+230*math.sin(a)
        oval(x, px, py, 22, 22, 0x3f8a3a); oval(x, px, py, 9, 9, (0xffffff, 0xd96a8a, 0xf2c23e)[i % 3])
    for px in (250, 710): line(x, 0x3f8a3a, 16, (px, 360), (px, 545))
    person(x, 390, 550, 0xf3ead8, None, 1.7, skirt=True); person(x, 560, 550, 0x2f3440, None, 1.7, hair=0x3a2a1a)
    line(x, 0xe8b48c, 14, (445, 455), (505, 455))
    r = random.Random(27)
    for _ in range(90): oval(x, r.uniform(120, 840), r.uniform(60, 590), 5, 4, r.choice((0xffffff, 0xd96a8a, 0xf2c23e)))
    dog(x, 120, 560, .9); mule_beast(x, 790, 555, .8, bags=False)

def coffee(x):
    indoors(x, 0x9a6a42, 0x74502f); window(x, 90, 100, 130, 110, lit=True)
    rect(x, 520, 190, 320, 340, 0x777068); rect(x, 570, 270, 220, 250, 0x2a1d16)
    for c, w, h in ((0xd9531e, 90, 110), (0xf2a11e, 60, 80), (0xf8dc6a, 30, 45)):
        poly(x, c, [(680-w, 500), (680, 500-h*2), (680+w, 500)])
    line(x, 0x333333, 8, (590, 300), (770, 300)); line(x, 0x333333, 4, (680, 300), (680, 330))
    poly(x, 0xb9bec4, [(632, 420), (648, 330), (712, 330), (728, 420)]); line(x, 0xb9bec4, 12, (640, 370), (600, 335))
    rect(x, 650, 318, 60, 14, 0x8f959c); oval(x, 680, 312, 10, 10, 0x6e4326)
    person(x, 340, 540, 0x6f7f4f, None, 1.6, skirt=True)
    rect(x, 384, 420, 40, 46, 0xb9bec4); oval(x, 404, 420, 20, 6, 0x4a2c18)
    for cx in (392, 410): line(x, 0xffffff, 3, (cx, 402), (cx-8, 385), (cx, 368))

for name, draw in (('coffee', coffee), ('stable', lambda x: stable_scene(x, False)), ('mule', lambda x: stable_scene(x, True)), ('wedding', wedding),
                   ('sweetheart-man', lambda x: meeting(x, True)), ('sweetheart-woman', lambda x: meeting(x, False)), ('thief', lambda x: thief(x, False)), ('thief-chased', lambda x: thief(x, True)), ('creek-bend', bend), ('gravel-bar', gravel_bar), ('claim-ground', claim_ground), ('sewing', sewing),
                   ('garden-dug', lambda x: garden(x, 'dug')), ('garden-growing', lambda x: garden(x, 'growing')), ('garden-ripe', lambda x: garden(x, 'ripe')),
                   ('garden-winter', lambda x: garden(x, 'winter')), ('strongbox', strongbox), ('dog-pen', dog_pen),
                   ('jumper', lambda x: jumper_scene(x, 'faceoff')), ('jumper-beaten', lambda x: jumper_scene(x, 'beaten')), ('knocked-out', lambda x: jumper_scene(x, 'out')),
                   ('title', title), ('street', street), ('creek', at_creek), ('rock-face', rockface), ('boarding-house', boarding), ('assayer', assayer),
                   ('general-store', store), ('golden-goose', goose), ('cabin', cabin), ('cabin-site', cabin_site), ('woodlot', woodlot), ('sawmill', sawmill), ('night', night),
                   ('baby-nurse', baby_nurse), ('baby-change', baby_change), ('baby-rock', baby_rock), ('baby-bath', baby_bath), ('baby-wash', baby_wash), ('cradle', cradle)):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); draw(cairo.Context(s)); s.write_to_png(OUT + name + '.png')
