"""The pictures in the README -> docs/pictures. Windows only.
python tests/Deskchin.Demo/make.py   Needs the .NET 8 SDK and Pillow. Persian needs Anjoman Max in brand/fonts/app, or it falls back to Vazirmatn."""
import subprocess, sys, tempfile
from pathlib import Path
from PIL import Image, ImageDraw
HERE = Path(__file__).parent; OUT = HERE.parents[1] / "docs" / "pictures"

def rounded(im, width, radius=14):
    """Shrinks a picture and gives it the window's round corners."""
    im = im.convert("RGB").resize((width, round(im.height * width / im.width)), Image.LANCZOS); big = Image.new("L", (im.width * 4, im.height * 4))
    ImageDraw.Draw(big).rounded_rectangle((0, 0, big.width - 1, big.height - 1), radius * 4, fill=255); im.putalpha(big.resize(im.size, Image.LANCZOS)); return im

def film(folder, out, width=880):
    files = sorted(folder.glob("*.png")); at = [int(f.stem) for f in files] + [int((folder / "end.txt").read_text())]
    frames = [rounded(Image.open(f), width, 10) for f in files]; times = [max(20, b - a) for a, b in zip(at, at[1:])]; times[-1] += 900
    frames[0].save(out, save_all=True, append_images=frames[1:], duration=times, loop=0, quality=80, method=4, minimize_size=False, kmin=9, kmax=17)

if __name__ == "__main__":
    raw = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(tempfile.mkdtemp())
    if len(sys.argv) < 2: subprocess.run(["dotnet", "run", "--project", str(HERE), "--", str(raw)], check=True)
    OUT.mkdir(parents=True, exist_ok=True)
    for f in sorted(raw.glob("*-??.png")): rounded(Image.open(f), 1240).save(OUT / (f.stem + ".webp"), quality=84, method=6)
    for l in ("en", "fa"): film(raw / f"film-{l}", OUT / f"demo-{l}.webp")
    for f in sorted(OUT.glob("*.webp")): print(f"{f.name:28}{f.stat().st_size // 1024} KB")
