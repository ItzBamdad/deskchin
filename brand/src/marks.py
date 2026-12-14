"""Deskchin marks, wordmarks and lockups as plain SVG. Stdlib only."""
import re
from pathlib import Path
from math import cos, sin, pi, copysign
HERE = Path(__file__).parent; LOGO = HERE.parent/"logo"
def squircle(x,y,s,n=5,steps=96):
    r=s/2; f=lambda v:copysign(abs(v)**(2/n),v)
    return "M"+"L".join(f"{x+r+r*f(cos(2*pi*i/steps)):.2f} {y+r+r*f(sin(2*pi*i/steps)):.2f}" for i in range(steps))+"z"
BG=squircle(0,0,100); T=26; REST=[(20,28),(20,59),(51,59)]; HOT=(54,17); ROT='transform="rotate(14 67 30)"'
def lin(i,st,x2=0,y2=1): return f'<linearGradient id="{i}" x1="0" y1="0" x2="{x2}" y2="{y2}">'+"".join(f'<stop offset="{o}" stop-color="{c}"'+(f' stop-opacity="{a}"' if a<1 else "")+'/>' for o,c,a in st)+'</linearGradient>'
THEMES={
 "glass":   dict(bg=[(0,"#1D3F9E",1),(.55,"#5C8CF0",1),(1,"#FFB27A",1)], light="#FFD9AE", lo=.85, sun=(64,62,22), veil=("#FFFFFF",.40), rim=(.95,.18,.7), sh=("#0B1C52",.35), tile="#FFFFFF", ink="#1B2440"),
 "graphite":dict(bg=[(0,"#43464F",1),(.5,"#1F2126",1),(1,"#0D0E11",1)], light="#FF7A33", lo=.34, sun=(64,60,25), veil=("#0B0C0F",.30), rim=(.80,.14,.46), sh=("#000000",.55), tile="#B9BEC8", ink="#F2F3F5")}
def mark(theme, p=""):
    t=THEMES[theme]; a,b,c=t["rim"]
    d=lin(p+"bg",t["bg"])+lin(p+"rim",[(0,"#fff",a),(.5,"#fff",b),(1,"#fff",c)],1)+lin(p+"hot",[(0,"#FF9F5E",1),(1,"#FF5A12",1)])
    d+=f'<filter id="{p}bl" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="9"/></filter><filter id="{p}sh" x="-50%" y="-50%" width="200%" height="200%"><feDropShadow dx="0" dy="2" stdDeviation="2.3" flood-color="{t["sh"][0]}" flood-opacity="{t["sh"][1]}"/></filter>'
    sun=f'<circle cx="{t["sun"][0]}" cy="{t["sun"][1]}" r="{t["sun"][2]}" fill="{t["light"]}" opacity="{t["lo"]}"/>'
    soft=f'<g filter="url(#{p}bl)">{sun}</g>'
    body=f'<path d="{BG}" fill="url(#{p}bg)"/>'+f'<g clip-path="url(#{p}all)">{soft}</g>'+(f'<path d="{squircle(.5,.5,99)}" fill="none" stroke="url(#{p}rim)" stroke-width=".9" opacity=".55"/>' if theme=="graphite" else "")
    d+=f'<clipPath id="{p}all"><path d="{BG}"/></clipPath>'
    for i,q in enumerate(REST):
        s=squircle(*q,T); d+=f'<clipPath id="{p}c{i}"><path d="{s}"/></clipPath>'
        body+=f'<path d="{s}" fill="{t["sh"][0]}" fill-opacity=".02" filter="url(#{p}sh)"/><g clip-path="url(#{p}c{i})"><path d="{BG}" fill="url(#{p}bg)"/>{soft}<rect width="100" height="100" fill="{t["veil"][0]}" opacity="{t["veil"][1]}"/>'
        if theme=="graphite": body+=f'<rect x="{q[0]}" y="{q[1]}" width="{T}" height="{T}" fill="#fff" opacity=".24"/>'
        body+=f'</g><path d="{s}" fill="none" stroke="url(#{p}rim)" stroke-width="1"/>'
    h=squircle(*HOT,T); body+=f'<g {ROT}><path d="{h}" fill="url(#{p}hot)" filter="url(#{p}sh)"/><path d="{h}" fill="none" stroke="url(#{p}rim)" stroke-width="1"/></g>'
    return f'<defs>{d}</defs>{body}'
def small(theme,p=""):
    """16-32 px: solid tiles, bigger shapes, no blur."""
    t=THEMES[theme]; S=[(15,27,32),(15,63,24)]; g=lin(p+"bg",t["bg"] if theme=="glass" else [(0,"#34363D",1),(1,"#131418",1)])
    sq=lambda x,y:squircle(x,y,30)
    return f'<defs>{g}</defs><path d="{BG}" fill="url(#{p}bg)"/>'+"".join(f'<path d="{sq(x,y)}" fill="{t["tile"]}"/>' for x,y in ((16,22),(16,56),(50,56)))+f'<path d="{sq(54,14)}" fill="#FF6A1F" transform="rotate(14 69 29)"/>'
def mono(color): return "".join(f'<path d="{squircle(*q,T)}" fill="{color}"/>' for q in REST)+f'<path d="{squircle(*HOT,T)}" fill="{color}" {ROT}/>'
def wrap(body,w=100,h=100,label="Deskchin"): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w:.1f} {h:.1f}" role="img" aria-label="{label}">{body}</svg>'
def short(p): return re.sub(r"-?\d+\.\d{3,}",lambda m:f"{float(m[0]):.2f}",p)
def wordmark(lang,ink,hot):
    L=(HERE/f"wordmark-{lang}.paths").read_text(encoding="utf-8").splitlines(); x,y,w,h=map(float,L[0].split()[1:5]); ps=[re.sub(r"^F[01]","",l.split("|",1)[1]) for l in L[1:]]
    k=len(ps)-1 if lang=="fa" else 9                                   # the dot of nun / the dot of i
    return f'<g transform="translate({-x:.1f} {-y:.1f})"><path fill="{ink}" d="{short("".join(p for i,p in enumerate(ps) if i!=k))}"/><path fill="{hot}" d="{short(ps[k])}"/></g>',w,h
def lockup(theme,lang,p=""):
    t=THEMES[theme]; wm,w,h=wordmark(lang,t["ink"],"#FF6A1F" if theme=="glass" else "#FF7A33"); s=.60 if lang=="fa" else .62
    W,H=w*s,h*s; mk=f'<svg x="{{}}" y="0" width="200" height="200" viewBox="0 0 100 100">{mark(theme,p)}</svg>'; gap=44
    if lang=="fa": return wrap(f'<g transform="translate(0 {100-H*.46:.1f}) scale({s})">{wm}</g>'+mk.format(f"{W+gap:.1f}"),W+gap+200,200,"دسک‌چین")
    return wrap(mk.format(0)+f'<g transform="translate({200+gap} {100-H/2:.1f}) scale({s})">{wm}</g>',W+gap+200,200)
def main():
    LOGO.mkdir(exist_ok=True); w=lambda n,s:(LOGO/n).write_text(s,encoding="utf-8")
    for t in THEMES:
        w(f"mark-{t}.svg",wrap(mark(t))); w(f"mark-{t}-small.svg",wrap(small(t)))
        for l in ("fa","en"): w(f"lockup-{l}-{t}.svg",lockup(t,l))
    w("mark-mono-dark.svg",wrap(mono("#1B2440"))); w("mark-mono-light.svg",wrap(mono("#FFFFFF")))
if __name__=="__main__": main()
