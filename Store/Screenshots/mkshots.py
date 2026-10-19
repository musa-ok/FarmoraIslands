# The App Store screenshots: the game's own pictures (taken by the bot, see README "App Store ekran görüntüleri") laid
# on a coloured backdrop under a caption in the player's language.
#   python mkshots.py <raw folder> <device: iphone|ipad> <lang: tr|en|de|es|pt> <out folder> [full]
# The raw folder holds the bot's pictures (00_farm.png ...). Needs Pillow.
# "card" (the default): the picture on a white card under the caption, on a coloured backdrop; the bot takes it at the
# card's size. "full": the picture fills the screen and the caption is laid over its top; the bot takes it at the
# screen's size with FARM_STOREFULL=1 (no HUD buttons).
import os, sys, glob, math
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts', 'Game.ttf')

# Apple's sizes: iPhone 6.3" (1206 x 2622, what App Store Connect asks for "iPhone with Dynamic Island") and iPad 13"
# (2048 x 2732). For the card style the game picture is taken at the card's size.
DEVICES = {
    'iphone': dict(size=(1206, 2622), card=(1094, 1969), top=645, bottom=60, border=13, radius=66, title=142, sub=67, capw=1113),
    'ipad':   dict(size=(2048, 2732), card=(1546, 2062), top=620, bottom=70, border=18, radius=80, title=176, sub=86, capw=1840),
    # Google Play wants exactly 9:16 (phone and both tablet sizes take this one set)
    'android': dict(size=(1080, 1920), card=(980, 1420), top=440, bottom=46, border=12, radius=60, title=124, sub=60, capw=1000),
}

# the order on the store page, each scene's backdrop (top, bottom) and its caption: (big line, small line)
SCENES = ['islands', 'farm', 'animals', 'factories', 'pets', 'chest', 'lighthouse']
COLORS = {
    'islands':    ((0x4F, 0xC3, 0xF7), (0x1E, 0x78, 0xD6)),
    'farm':       ((0x8B, 0xDB, 0x4A), (0x2E, 0x9B, 0x3E)),
    'animals':    ((0xFF, 0xC2, 0x5A), (0xF0, 0x7A, 0x2C)),
    'factories':  ((0xFF, 0x9E, 0x7A), (0xD9, 0x4A, 0x5C)),
    'pets':       ((0xF7, 0x8F, 0xD2), (0x9B, 0x4D, 0xD8)),
    'chest':      ((0x9C, 0x6B, 0xF2), (0x4A, 0x2C, 0xB0)),
    'lighthouse': ((0x5C, 0xE0, 0xD2), (0x1A, 0x8C, 0xB8)),
}
CAPTIONS = {
    'tr': {
        'islands':    ('ADA ÇİFTLİĞİNİ KUR', 'Adaları keşfet, çiftliğini büyüt'),
        'farm':       ('EK, SULA, BİÇ!', 'İşçiler senin için çalışsın'),
        'animals':    ('SEVİMLİ HAYVANLAR', 'İnek, tavuk, koyun ve daha fazlası'),
        'factories':  ('ÜRET VE SAT', 'Buğday biç, pazarda sat, zengin ol'),
        'pets':       ('EVCİL DOSTLAR', 'Kedin ve köpeğin hep yanında'),
        'chest':      ('SANDIKLAR VE ÖDÜLLER', 'Her gün yeni sürprizler'),
        'lighthouse': ('FENERİN SIRRINI ÇÖZ', 'Hikâyenin sonunu keşfet'),
    },
    'en': {
        'islands':    ('BUILD YOUR ISLAND FARM', 'Explore islands, grow your farm'),
        'farm':       ('PLANT, WATER, HARVEST!', 'Hire workers to farm for you'),
        'animals':    ('ADORABLE ANIMALS', 'Cows, hens, sheep and more'),
        'factories':  ('PRODUCE & SELL', 'Harvest wheat, sell at the market'),
        'pets':       ('LOYAL PETS', 'Your cat and dog by your side'),
        'chest':      ('CHESTS & REWARDS', 'New surprises every day'),
        'lighthouse': ('SOLVE THE LIGHTHOUSE MYSTERY', 'Find out how the story ends'),
    },
    'de': {
        'islands':    ('BAU DEINE INSELFARM', 'Entdecke Inseln, lass deine Farm wachsen'),
        'farm':       ('SÄEN, GIESSEN, ERNTEN!', 'Arbeiter helfen dir auf dem Feld'),
        'animals':    ('SÜSSE TIERE', 'Kühe, Hühner, Schafe und mehr'),
        'factories':  ('HERSTELLEN & VERKAUFEN', 'Weizen ernten, auf dem Markt verkaufen'),
        'pets':       ('TREUE HAUSTIERE', 'Katze und Hund immer an deiner Seite'),
        'chest':      ('TRUHEN & BELOHNUNGEN', 'Jeden Tag neue Überraschungen'),
        'lighthouse': ('LÖSE DAS RÄTSEL DES LEUCHTTURMS', 'Finde heraus, wie die Geschichte endet'),
    },
    'es': {
        'islands':    ('CREA TU GRANJA EN LA ISLA', 'Explora islas y haz crecer tu granja'),
        'farm':       ('¡SIEMBRA, RIEGA, COSECHA!', 'Contrata trabajadores para tu granja'),
        'animals':    ('ANIMALES ADORABLES', 'Vacas, gallinas, ovejas y más'),
        'factories':  ('PRODUCE Y VENDE', 'Cosecha trigo y véndelo en el mercado'),
        'pets':       ('MASCOTAS FIELES', 'Tu gato y tu perro siempre contigo'),
        'chest':      ('COFRES Y PREMIOS', 'Nuevas sorpresas cada día'),
        'lighthouse': ('RESUELVE EL MISTERIO DEL FARO', 'Descubre cómo termina la historia'),
    },
    'pt': {
        'islands':    ('CRIE SUA FAZENDA NA ILHA', 'Explore ilhas e faça sua fazenda crescer'),
        'farm':       ('PLANTE, REGUE, COLHA!', 'Contrate trabalhadores para a fazenda'),
        'animals':    ('ANIMAIS FOFOS', 'Vacas, galinhas, ovelhas e mais'),
        'factories':  ('PRODUZA E VENDA', 'Colha trigo e venda no mercado'),
        'pets':       ('PETS FIÉIS', 'Seu gato e seu cachorro sempre por perto'),
        'chest':      ('BAÚS E RECOMPENSAS', 'Novas surpresas todo dia'),
        'lighthouse': ('DESVENDE O MISTÉRIO DO FAROL', 'Descubra como a história termina'),
    },
}


def mix(a, b, k):
    return tuple(int(a[i] + (b[i] - a[i]) * k) for i in range(3))


def backdrop(size, top, bottom):
    W, H = size
    im = Image.new('RGB', (W, H))
    px = ImageDraw.Draw(im)
    for y in range(H):
        px.line([(0, y), (W, y)], fill=mix(top, bottom, (y / (H - 1)) ** 0.9))
    # a soft light behind the caption, and big faint bubbles drifting about
    glow = Image.new('L', (W, H), 0)
    ImageDraw.Draw(glow).ellipse([W * 0.1, -H * 0.12, W * 0.9, H * 0.26], fill=120)
    im = Image.composite(Image.new('RGB', (W, H), (255, 255, 255)), im, glow.filter(ImageFilter.GaussianBlur(W * 0.12)))
    dots = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(dots)
    for i, (x, y, r) in enumerate([(0.06, 0.08, 0.05), (0.93, 0.16, 0.07), (0.88, 0.04, 0.025), (0.12, 0.2, 0.025), (0.97, 0.55, 0.09), (0.02, 0.7, 0.07), (0.9, 0.93, 0.06)]):
        d.ellipse([(x - r) * W, y * H - r * W, (x + r) * W, y * H + r * W], fill=46)
    im = Image.composite(Image.new('RGB', (W, H), (255, 255, 255)), im, dots.filter(ImageFilter.GaussianBlur(6)))
    return im


def fit_lines(text, font_path, size, width, max_lines):
    """The biggest font (up to size) at which the words fit in max_lines lines of the given width."""
    words = text.split(' ')
    while size > 20:
        f = ImageFont.truetype(font_path, size)
        lines, cur = [], ''
        for w in words:
            t = (cur + ' ' + w).strip()
            if f.getlength(t) <= width or not cur: cur = t
            else: lines.append(cur); cur = w
        lines.append(cur)
        if len(lines) <= max_lines and all(f.getlength(l) <= width for l in lines):
            # two lines are balanced: the break goes where the halves are closest in length
            if len(lines) == 2 and len(words) > 2:
                best = min(range(1, len(words)), key=lambda i: abs(f.getlength(' '.join(words[:i])) - f.getlength(' '.join(words[i:]))))
                a, b = ' '.join(words[:best]), ' '.join(words[best:])
                if f.getlength(a) <= width and f.getlength(b) <= width: lines = [a, b]
            return f, lines
        size -= 4
    return ImageFont.truetype(font_path, size), [text]


def text_block(im, lines, font, cy, fill, outline, stroke, shadow, line_gap):
    d = ImageDraw.Draw(im)
    W = im.width
    asc, desc = font.getmetrics()
    lh = asc + desc + line_gap
    y = cy - lh * len(lines) / 2
    for l in lines:
        w = font.getlength(l)
        x = (W - w) / 2
        if shadow:
            sh = Image.new('L', im.size, 0)
            ImageDraw.Draw(sh).text((x, y + shadow), l, font=font, fill=110, stroke_width=stroke, stroke_fill=110)
            im.paste(outline, (0, 0), sh.filter(ImageFilter.GaussianBlur(shadow * 0.6)))
        d.text((x, y), l, font=font, fill=fill, stroke_width=stroke, stroke_fill=outline)
        y += lh
    return y


def compose(raw, dev, top, bottom, title, sub):
    cfg = DEVICES[dev]
    W, H = cfg['size']
    im = backdrop((W, H), top, bottom)
    dark = mix(bottom, (10, 20, 60), 0.55)
    # the caption: a big white line (one or two lines) and a smaller one under it
    f2, l2 = fit_lines(sub, FONT, cfg['sub'], cfg['capw'], 1)
    h2 = sum(f2.getmetrics())
    size = cfg['title']
    while True:         # (smaller until the caption fits over the card with a margin)
        f1, l1 = fit_lines(title, FONT, size, cfg['capw'], 2)
        h1 = (sum(f1.getmetrics()) - 18) * len(l1)
        total = h1 + 14 + h2
        if total <= cfg['top'] - 110 or size < 60: break
        size -= 6
    cy0 = cfg['top'] / 2 + 10 - total / 2
    text_block(im, l1, f1, cy0 + h1 / 2, (255, 255, 255), dark, max(6, f1.size // 14), max(8, f1.size // 12), -18)
    text_block(im, l2, f2, cy0 + h1 + 14 + h2 / 2, (255, 247, 214), dark, max(3, f2.size // 18), 0, 0)
    # the game picture on a white card with rounded corners and a soft shadow
    cw, ch = cfg['card']
    b, r = cfg['border'], cfg['radius']
    room = H - cfg['top'] - cfg['bottom'] - 2 * b        # (shrunk to the room under the caption, if need be)
    if ch > room: cw, ch = round(cw * room / ch), room
    shot = Image.open(raw).convert('RGB').resize((cw, ch), Image.LANCZOS)
    x0, y0 = (W - cw) // 2 - b, cfg['top']
    shadow = Image.new('L', (W, H), 0)
    ImageDraw.Draw(shadow).rounded_rectangle([x0 + 6, y0 + 28, x0 + cw + 2 * b - 6, y0 + ch + 2 * b + 28], r + b, fill=120)
    im.paste((10, 25, 60), (0, 0), shadow.filter(ImageFilter.GaussianBlur(34)))
    frame = Image.new('L', (W, H), 0)
    ImageDraw.Draw(frame).rounded_rectangle([x0, y0, x0 + cw + 2 * b, y0 + ch + 2 * b], r + b, fill=255)
    im.paste((255, 255, 255), (0, 0), frame)
    mask = Image.new('L', (cw, ch), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, cw - 1, ch - 1], r, fill=255)
    im.paste(shot, (x0 + b, y0 + b), mask)
    return im


def compose_full(raw, dev, top, bottom, title, sub):
    cfg = DEVICES[dev]
    W, H = cfg['size']
    shot = Image.open(raw).convert('RGB')
    k = max(W / shot.width, H / shot.height)            # (cover the screen, cut what is over)
    shot = shot.resize((round(shot.width * k), round(shot.height * k)), Image.LANCZOS)
    im = shot.crop(((shot.width - W) // 2, (shot.height - H) // 2, (shot.width - W) // 2 + W, (shot.height - H) // 2 + H))
    dark = mix(bottom, (8, 18, 52), 0.6)
    # a soft shade from the top edge, so that the words read over any picture
    scrim = Image.new('L', (1, H), 0)
    reach = int(H * 0.34)
    for y in range(reach): scrim.putpixel((0, y), int(205 * (1 - y / reach) ** 1.7))
    im.paste(dark, (0, 0), scrim.resize((W, H)))
    # the big line: white, a thick outline in the scene's own dark colour, a soft shadow under it
    margin = int(W * 0.06)
    big = int(cfg['title'] * 1.08)
    f1, l1 = fit_lines(title, FONT, big, W - 2 * margin, 1)          # one line if it stays big enough, else two
    if f1.size < big * 0.8: f1, l1 = fit_lines(title, FONT, big, W - 2 * margin, 2)
    asc, desc = f1.getmetrics()
    lh = asc + desc - 22
    y = int(H * 0.035)
    stroke = max(8, f1.size // 11)
    d = ImageDraw.Draw(im)
    for l in l1:
        x = (W - f1.getlength(l)) / 2
        sh = Image.new('L', im.size, 0)
        ImageDraw.Draw(sh).text((x, y + f1.size // 10), l, font=f1, fill=150, stroke_width=stroke, stroke_fill=150)
        im.paste((5, 10, 30), (0, 0), sh.filter(ImageFilter.GaussianBlur(f1.size // 9)))
        d = ImageDraw.Draw(im)
        d.text((x, y), l, font=f1, fill=(255, 255, 255), stroke_width=stroke, stroke_fill=dark)
        y += lh
    # the small line on a pill in the scene's colour, with a white rim
    f2, l2 = fit_lines(sub, FONT, int(cfg['sub'] * 1.05), W - 2 * margin - 80, 1)
    tw = f2.getlength(l2[0]); a2, d2 = f2.getmetrics()
    pw, ph = tw + f2.size * 1.3, a2 + d2 + f2.size * 0.45
    px0, py0 = (W - pw) / 2, y + f2.size * 0.55
    rim = max(5, f2.size // 12)
    sh = Image.new('L', im.size, 0)
    ImageDraw.Draw(sh).rounded_rectangle([px0, py0 + 14, px0 + pw, py0 + ph + 14], ph / 2, fill=130)
    im.paste((5, 10, 30), (0, 0), sh.filter(ImageFilter.GaussianBlur(18)))
    pill = Image.new('RGB', (int(pw), int(ph)))
    pd = ImageDraw.Draw(pill)
    for yy in range(int(ph)): pd.line([(0, yy), (pw, yy)], fill=mix(top, bottom, yy / max(1, ph - 1)))
    m = Image.new('L', (int(pw), int(ph)), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, pw - 1, ph - 1], ph / 2, fill=255)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([px0 - rim, py0 - rim, px0 + pw + rim, py0 + ph + rim], ph / 2 + rim, fill=(255, 255, 255))
    im.paste(pill, (int(px0), int(py0)), m)
    d = ImageDraw.Draw(im)
    d.text(((W - tw) / 2, py0 + (ph - a2 - d2) / 2 + f2.size * 0.04), l2[0], font=f2, fill=(255, 255, 255), stroke_width=max(2, f2.size // 22), stroke_fill=dark)
    return im


def main():
    raw_dir, dev, lang, out = sys.argv[1:5]
    style = sys.argv[5] if len(sys.argv) > 5 else 'card'
    os.makedirs(out, exist_ok=True)
    files = {os.path.basename(p)[3:-4]: p for p in glob.glob(os.path.join(raw_dir, '[0-9][0-9]_*.png'))}
    for i, s in enumerate(SCENES):
        if s not in files: print('missing scene', s); continue
        top, bottom = COLORS[s]
        title, sub = CAPTIONS[lang][s]
        im = (compose_full if style == 'full' else compose)(files[s], dev, top, bottom, title, sub)
        p = os.path.join(out, '%s_%02d_%s.png' % (dev, i + 1, s))
        im.save(p, optimize=True)
        print(p, im.size)


if __name__ == '__main__':
    main()
