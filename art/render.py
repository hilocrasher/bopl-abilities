"""Writes the SVGs and renders them to PNG with a headless Chrome. Usage: python3 render.py [icons|forms|sheet|mod|extras|release ...]"""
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

def embed(svg, name, w, h, zoom=1):
    """A transparent picture for the mod itself, centred in w by h."""
    shoot(f'<style>body{{margin:0;width:{w}px;height:{h}px;display:grid;place-items:center}}svg{{display:block;zoom:{zoom}}}</style>{svg}', HERE.parent / "mod/BoplAbilities/Art" / f"{name}.png", w, h)

# Only what the mod uses so far. Icons are 340 x 292, the size of a cell on the game's icon sheet.
# The number is how much of the cell the drawing fills. Less than 1 leaves the cooldown ring visible around it.
MOD_ICONS = {"repulsor": .88, "shield": .76, "batons": .84, "bow_explosive": .84, "bow_fire": .84, "bow_gravity": .84, "mjolnir": .84, "hulk_smash": .84}
MOD_PARTS = {"glove": (240, 240), "ring": (120, 120), "orb": (200, 200),
             "shield": (320, 320), "pointer": (120, 120), "baton": (120, 260), "spark": (140, 140), "well": (220, 220), "hammer": (400, 360), "hammer_handle": (400, 360), "pull": (400, 400), "hulk_body": (640, 440), "hulk_rim": (640, 440), "hulk_fist": (180, 180), "hulk_fist_rim": (180, 180), "pancake": (400, 200), "bang": (300, 300), "puff": (140, 140),
             "tip_explosive": (140, 140), "tip_fire": (140, 140), "tip_gravity": (140, 140)}

if __name__ == "__main__":
    want = sys.argv[1:] or ["icons", "forms", "sheet", "mod"]
    if "release" in want:
        import improvements
        shoot(f"<style>body{{margin:0}}svg{{display:block}}</style>{improvements.improvements()}", HERE.parent / "mod/release/GameImprovements/icon.png", 256, 256)
        import workshop
        shoot(f"<style>body{{margin:0}}svg{{display:block}}</style>{workshop.workshop()}", HERE.parent / "mod/release/AbilityWorkshop/icon.png", 256, 256)
    if "icons" in want: import extras, icons, night, cards, gear; save("icons", {**icons.ICONS, **extras.ICONS, **night.ICONS})
    if "forms" in want: from forms import FORMS; save("forms", FORMS)
    if "sheet" in want: from sheet import html, W, H; shoot(html(), HERE / "preview.png", W, H, 2)
    if "mod" in want:
        import extras, forms, icons
        for kind, zooms, parts in ((icons.ICONS, MOD_ICONS, {}), (extras.ICONS, extras.MOD_ICONS, {}), (forms.FORMS, {}, MOD_PARTS), (extras.FORMS, {}, extras.MOD_PARTS)):
            for n, zoom in zooms.items(): embed(kind[n](), f"icon_{n}", 340, 292, zoom)
            for n, (w, h) in parts.items(): embed(kind[f"part_{n}"](), n, w, h)
    if "night" in want or "night3" in want:
        import night, night3, cards, gear
        from concurrent.futures import ThreadPoolExecutor
        only = set(filter(None, os.environ.get("ONLY", "").split(",")))
        with ThreadPoolExecutor(6) as pool:
            jobs = [pool.submit(embed, night.ICONS[n](), f"icon_{n}", 340, 292, zoom) for n, zoom in night.MOD_ICONS.items() if not only or n in only]
            jobs += [pool.submit(embed, night.FORMS[f"part_{n}"](), n, w, h) for n, (w, h) in night.MOD_PARTS.items() if not only or n in only]
            for job in jobs: job.result()
    if "extras" in want:
        import extras
        for n, zoom in extras.MOD_ICONS.items(): embed(extras.ICONS[n](), f"icon_{n}", 340, 292, zoom)
        for n, (w, h) in extras.MOD_PARTS.items(): embed(extras.FORMS[f"part_{n}"](), n, w, h)
