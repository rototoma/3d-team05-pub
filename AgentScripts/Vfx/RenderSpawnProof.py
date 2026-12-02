"""Package actual Unity captures into a comparison sheet and a looping preview."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageSequence

root = Path(__file__).resolve().parents[2]
output = root / "Docs/VFX/MonsterSpawn"
labels = ["평지", "경사면 · 약 24°", "언덕 꼭대기", "계단"]
font = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 26)
sheet = Image.new("RGB", (1280, 1040), (16, 19, 25))
draw = ImageDraw.Draw(sheet)
for index, label in enumerate(labels):
    frame = Image.open(next(output.glob(f"surface-{index}-Case_*.png"))).convert("RGB")
    frame = frame.resize((640, 480), Image.Resampling.LANCZOS)
    x, y = (index % 2) * 640, (index // 2) * 520
    sheet.paste(frame, (x, y + 40))
    draw.text((x + 20, y + 5), label, font=font, fill=(232, 228, 245))
sheet.save(output / "surface-comparison.png")

frames = [Image.open(path).convert("RGB") for path in sorted((root / "Temp/MonsterSpawn/Frames").glob("*.png"))]
palette = frames[12].quantize(colors=192)
indexed = [frame.quantize(palette=palette, dither=Image.Dither.NONE) for frame in frames]
gif_path = output / "monster-spawn-preview.gif"
indexed[0].save(gif_path, save_all=True, append_images=indexed[1:], duration=50,
                loop=0, disposal=2, optimize=False)
with Image.open(gif_path) as gif:
    duration = sum(frame.info.get("duration", 0) for frame in ImageSequence.Iterator(gif))
    assert duration == 2200, duration
    print(f"GIF verified: {gif.n_frames} encoded frames; {duration} ms")
print(output / "surface-comparison.png")
