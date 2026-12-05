"""
Spec 034 §3.2 (US-289): the iOS launch image, the loader's panorama with the title "Farm to City" in Baloo 2 where the loader draws it
(left 6%, top 4.5%, 10% of the height), so the phone's own first frame and the loader match. Run from the repository root after
real_loader.py:  python3 tools/blender/loader_launch.py
"""
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
ASSETS = os.path.join(ROOT, "unity", "FarmToCity", "Assets")
INK = (0x3A, 0x2A, 0x1A)                                     # the title's ink in Preview 45

pano = Image.open(os.path.join(ASSETS, "Resources", "Art", "Loader", "loader_panorama.jpg")).convert("RGB")
w, h = pano.size
font = ImageFont.truetype(os.path.join(ASSETS, "Resources", "Fonts", "Baloo2-Bold.ttf"), int(h * 0.10))
ImageDraw.Draw(pano).text((int(w * 0.06), int(h * 0.045)), "Farm to City", font=font, fill=INK, anchor="lt")
out = os.path.join(ASSETS, "Art", "Launch", "loader_launch.jpg")
os.makedirs(os.path.dirname(out), exist_ok=True)
pano.save(out, quality=92, subsampling=0, optimize=True)
print("wrote", out)
