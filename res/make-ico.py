# Значок exe: батарейка (без логотипа Marstek). python -I res/make-ico.py -> res/app.ico + res/app-256.png
import sys, os
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
S = 1024
im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
DARK, GREEN, WHITE = (38, 40, 44, 255), (40, 170, 75, 255), (255, 255, 255, 255)
# body + cap
d.rounded_rectangle((400, 40, 624, 150), 40, fill=DARK)
d.rounded_rectangle((210, 110, 814, 1000), 110, fill=DARK)
d.rounded_rectangle((270, 170, 754, 940), 70, fill=(70, 72, 78, 255))
d.rounded_rectangle((270, 400, 754, 940), 70, fill=GREEN)
d.rectangle((270, 400, 754, 520), fill=GREEN)
# bolt
cx, cy, h = 512, 590, 560
w = h * 0.62
pts = [(cx + w*0.18, cy - h/2), (cx - w*0.5, cy + h*0.08), (cx - w*0.04, cy + h*0.08),
       (cx - w*0.22, cy + h/2), (cx + w*0.5, cy - h*0.1), (cx + w*0.04, cy - h*0.1)]
d.polygon(pts, fill=WHITE)
sizes = [16, 20, 24, 32, 40, 48, 64, 256]
imgs = [im.resize((s, s), Image.LANCZOS) for s in sizes]
imgs[-1].save(os.path.join(HERE, "app-256.png"))
imgs[-1].save(os.path.join(HERE, "app.ico"), format="ICO", sizes=[(s, s) for s in sizes], append_images=imgs[:-1])
print("ok", os.path.getsize(os.path.join(HERE, "app.ico")))
