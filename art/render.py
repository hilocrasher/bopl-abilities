"""Writes the SVGs and renders them to PNG with a headless Chrome. Usage: python3 render.py [icons|forms|sheet ...]"""
import os, subprocess, sys, tempfile, pathlib
HERE = pathlib.Path(__file__).parent; sys.path.insert(0, str(HERE))
CHROME = os.environ.get("CHROME", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome")

def shoot(html, png, w, h, scale=1):
    with tempfile.TemporaryDirectory() as t:
        p = pathlib.Path(t, "p.html"); p.write_text(html, "utf-8")
        subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--no-first-run", f"--user-data-dir={t}/prof",
            "--default-background-color=00000000", f"--force-device-scale-factor={scale}", f"--window-size={w},{h}", f"--screenshot={png}", p.as_uri()],
            check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=90)

def save(kind, items):
    d = HERE / kind; d.mkdir(exist_ok=True)
    for n, f in items.items(): (d / f"{n}.svg").write_text(f() + "\n", "utf-8")

if __name__ == "__main__":
    want = sys.argv[1:] or ["icons", "forms", "sheet"]
    if "icons" in want: from icons import ICONS; save("icons", ICONS)
    if "forms" in want: from forms import FORMS; save("forms", FORMS)
    if "sheet" in want: from sheet import html, W, H; shoot(html(), HERE / "preview.png", W, H, 2)
