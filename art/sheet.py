"""One picture with every icon and form, for approving the look."""
import base64, pathlib
HERE = pathlib.Path(__file__).parent; W, H = 1600, 1400
CARDS = [("Repulsor", "repulsor", "repulsor", "#FCFF52"), ("Shield", "shield", "shield", "#73C7FF"), ("Batons", "batons", "batons", "#FFABC2"),
         ("Hawkeye's Bow", "bow_explosive", "bow", "#FCFF52"), ("Mjolnir", "mjolnir", "mjolnir", "#73C7FF"), ("Hulk Smash", "hulk_smash", "hulk_smash", "#FF737A")]

def uri(kind, name, colour=None):
    t = (HERE / kind / f"{name}.svg").read_text("utf-8")
    if colour: t = t.replace("#00FF00", colour)
    return "data:image/svg+xml;base64," + base64.b64encode(t.encode()).decode()

def html():
    cards = "".join(f'<div class="card"><div class="top"><div class="disc"><img src="{uri("icons", i)}"></div><b>{n}</b></div><img class="form" src="{uri("forms", f, c)}"></div>' for n, i, f, c in CARDS)
    small = "".join(f'<div class="disc s" style="background:{c}"><img src="{uri("icons", i)}"></div>' for i, c in (("repulsor", "#33414e"), ("shield", "#33414e"), ("batons", "#33414e"), ("bow_explosive", "#33414e"), ("bow_fire", "#33414e"), ("bow_gravity", "#33414e"), ("mjolnir", "#33414e"), ("hulk_smash", "#33414e")))
    big = "".join(f'<div class="disc m"><img src="{uri("icons", i)}"></div>' for i in ("bow_explosive", "bow_fire", "bow_gravity"))
    slimes = "".join(f'<img src="{uri("forms", "slime", c)}">' for c in ("#F6F83E", "#4DA8FF", "#FFABC2"))
    return f"""<!doctype html><meta charset="utf-8"><style>
*{{box-sizing:border-box;margin:0}} body{{width:{W}px;height:{H}px;padding:36px;font:700 30px 'Arial Rounded MT Bold','Arial Rounded Bold',sans-serif;color:#17212b;background:linear-gradient(#8fbfe0,#c9e4ee)}}
.grid{{display:grid;grid-template-columns:repeat(3,1fr);gap:24px}} .card{{background:#ffffff59;border-radius:36px;padding:22px;height:520px}}
.top{{display:flex;align-items:center;gap:20px;height:132px}} .disc{{width:132px;height:132px;border-radius:50%;background:#33414e;display:grid;place-items:center;flex:none}} .disc img{{width:98px}}
.form{{width:100%;margin-top:12px}} .row{{display:grid;grid-template-columns:1fr 1fr 1.15fr;gap:24px;margin-top:24px}} .box{{background:#ffffff59;border-radius:36px;padding:22px;height:236px}}
.box p{{margin-bottom:18px}} .line{{display:flex;gap:14px;align-items:center;flex-wrap:wrap}} .m{{width:126px;height:126px}} .m img{{width:94px}} .s{{width:54px;height:54px}} .s img{{width:40px}} .slimes img{{width:33%}} .slimes{{display:flex;margin-top:30px}}
</style><div class="grid">{cards}</div><div class="row"><div class="box"><p>Plain slimes, to compare</p><div class="slimes">{slimes}</div></div>
<div class="box"><p>Bow icon: next arrow</p><div class="line" >{big}</div></div><div class="box"><p>Icons at small size</p><div class="line" style="margin-top:40px;gap:9px">{small}</div></div></div>"""
