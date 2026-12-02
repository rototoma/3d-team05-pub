"""Combine unchanged Unity captures into a labeled four-direction review sheet."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[2]
output = root / "Docs/StageMap/Builds/CardinalBoundary"
font = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 25)
labels = [
    ("north", "북쪽 · 고목과 뿌리 아치"),
    ("east", "동쪽 · 은은하게 빛나는 암석"),
    ("south", "남쪽 · 큰 잎과 둥근 수풀"),
    ("west", "서쪽 · 쓰러진 고사목"),
]
for middle, name in [("", "cardinal-boundary-refined.png"), ("center-", "cardinal-boundary-center-refined.png")]:
    sheet = Image.new("RGB", (1600, 980), (14, 23, 29))
    draw = ImageDraw.Draw(sheet)
    for index, (direction, label) in enumerate(labels):
        frame = Image.open(output / f"refined-{middle}{direction}.png").convert("RGB")
        frame = frame.resize((800, 450), Image.Resampling.LANCZOS)
        x, y = index % 2 * 800, index // 2 * 490
        sheet.paste(frame, (x, y + 40))
        draw.text((x + 20, y + 5), label, font=font, fill=(224, 236, 234))
    sheet.save(output / name)
    print(output / name)
