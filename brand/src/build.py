"""Builds every brand file: SVG marks, .ico files, GitHub banners, bilingual brand book.
Needs Pillow and Chrome. Put Anjoman Max in brand/fonts first (commercial, git-ignored)."""
import os, subprocess, sys, tempfile, math, random
from pathlib import Path
from PIL import Image
import marks
from marks import THEMES, wrap, mark, small, lockup, wordmark, mono
B=Path(__file__).resolve().parent.parent; ROOT=B.parent; CH=r"C:\Program Files\Google\Chrome\Application\chrome.exe"; TMP=Path(tempfile.mkdtemp())
def shot(html,out,w,h,scale=1):
    f=B/"src"/"_render.html"; f.write_text(html,encoding="utf-8")
    subprocess.run([CH,"--headless=new","--disable-gpu","--hide-scrollbars","--allow-file-access-from-files",f"--force-device-scale-factor={scale}","--default-background-color=00000000","--virtual-time-budget=4000",f"--user-data-dir={TMP}",f"--window-size={w},{h}",f"--screenshot={out}",f.as_uri()],capture_output=True); f.unlink()
FONTS='''@font-face{font-family:AMax;src:url("../fonts/AnjomanMaxV3.1VF.ttf");font-weight:100 1000}
@font-face{font-family:SG;src:url("../../assets/fonts/SpaceGrotesk-SemiBold.ttf");font-weight:600}@font-face{font-family:Int;src:url("../../assets/fonts/Inter-Regular.ttf");font-weight:400}@font-face{font-family:Int;src:url("../../assets/fonts/Inter-Medium.ttf");font-weight:500}@font-face{font-family:Int;src:url("../../assets/fonts/Inter-SemiBold.ttf");font-weight:600}
*{box-sizing:border-box;margin:0;padding:0}svg{display:block}'''
TILES='''.sky{position:relative;overflow:hidden}.glass.sky{background:linear-gradient(180deg,#1D3F9E,#5C8CF0 58%,#FFB27A)}.graphite.sky{background:linear-gradient(180deg,#3A3D45,#1B1C21 50%,#0D0E11)}
.orb{position:absolute;border-radius:50%}.glass .orb{background:#FFD9AE}.graphite .orb{background:#FF7A33;opacity:.42;filter:blur(40px)}
.t{position:absolute;border-radius:29%;backdrop-filter:blur(9px) saturate(1.25)}.glass .t{background:rgba(255,255,255,.30);box-shadow:inset 1.2px 1.2px 1px rgba(255,255,255,.85),inset -1px -1px 1px rgba(255,255,255,.45),0 8px 18px rgba(11,28,82,.22)}
.graphite .t{background:rgba(120,124,134,.22);box-shadow:inset 1.2px 1.2px 1px rgba(255,255,255,.42),inset -1px -1px 1px rgba(255,255,255,.18),0 8px 18px rgba(0,0,0,.4)}
.sky .t.hot{background:linear-gradient(180deg,#FF9F5E,#FF5A12)}'''
def field(w,h,size,gap,cols,rows,ox,oy,flip=False,seed=7,hot=None):
    """Scattered on one side, settled on the other: the product in one picture."""
    R=random.Random(seed); out=""; hot=hot or (int(cols*.45),0)
    for c in range(cols):
        for r in range(rows):
            k=(c/(cols-1)); k=k if flip else 1-k; m=max(0,(k-.36)/.64)**1.5; dx,dy,a=R.uniform(-1,1)*size*1.1*m,R.uniform(-1,1)*size*1.3*m,R.uniform(-70,70)*m
            if m>.12 and R.random()<.26*m: continue
            is_hot=(c,r)==hot
            if is_hot: dx,dy,a=size*.10,-size*.34,14
            out+=f'<i class="t{" hot" if is_hot else ""}" style="left:{ox+c*(size+gap)+dx:.0f}px;top:{oy+r*(size+gap)+dy:.0f}px;width:{size}px;height:{size}px;transform:rotate({a:.0f}deg);z-index:{3 if is_hot else 1}"></i>'
    return out
def save(im,f):
    """Saves a picture small enough to load at once: WebP for the pages on GitHub, JPEG where a network wants one."""
    im=im.convert("RGB"); im.save(f,"WEBP",quality=88,method=6) if f.suffix==".webp" else im.save(f,"JPEG",quality=90,subsampling=0,optimize=True,progressive=True)
def icons():
    o=B/"icons"; o.mkdir(exist_ok=True)
    for t in THEMES:
        ims=[]
        for s in (256,128,64,48,32,24,20,16):
            body=(mark if s>=48 else small)(t); f=o/f"_{s}.png"; shot(f'<style>*{{margin:0}}svg{{display:block;width:{s}px;height:{s}px}}</style>{wrap(body)}',f,max(s,300),max(s,300)); ims.append(Image.open(f).convert("RGBA").crop((0,0,s,s))); f.unlink()
        ims[0].save(o/f"deskchin-{t}.ico",sizes=[i.size for i in ims],append_images=ims[1:])
        shot(f'<style>*{{margin:0}}svg{{display:block;width:512px;height:512px}}</style>{wrap(mark(t))}',o/f"deskchin-{t}-512.png",512,512)
def banner(theme,w,h,out,social=False):
    ink="#fff"; en,ew,eh=wordmark("en",ink,"#FF8A45" if theme=="graphite" else "#FFC08F"); fa,fw,fh=wordmark("fa",ink,"#FF8A45" if theme=="graphite" else "#FFC08F"); z=h/640 if social else .84
    s=96*z if social else 88*z; g=18*z; cols=math.ceil(w/(s+g))+1
    orb=f'<b class="orb" style="width:{h*.52:.0f}px;height:{h*.52:.0f}px;left:{w*.60:.0f}px;top:{h*.40:.0f}px"></b>'
    tiles=field(w,h,round(s),round(g),cols,2 if social else 2,round(-s*.35),round(h-(s+g)*2-s*.38+ (s*.1)),seed=11,hot=(int(cols*.62),0))
    html=f'''<meta charset="utf-8"><style>{FONTS}{TILES}body{{width:{w}px;height:{h}px}}.sky{{width:{w}px;height:{h}px;color:#fff}}.c{{position:absolute;inset:{62*z:.0f}px {70*z:.0f}px auto;display:flex;justify-content:space-between;align-items:flex-start;z-index:5}}
.e{{font:500 {27*z:.0f}px/1.4 Int;letter-spacing:-.015em;margin-top:{26*z:.0f}px}}.f{{font:{30*z:.0f}px/1.5 AMax;font-variation-settings:'wght' 600,'DOTS' 1;direction:rtl;text-align:right;margin-top:{10*z:.0f}px}}</style>
<div class="sky {theme}">{orb}{tiles}<div class="c"><div><svg style="width:{ew*.52*z:.0f}px;height:{eh*.52*z:.0f}px;margin-top:{18*z:.0f}px" viewBox="0 0 {ew} {eh}">{en}</svg><p class="e">Every icon in its place.</p></div>
<div style="display:flex;flex-direction:column;align-items:flex-end"><svg style="width:{fw*.46*z:.0f}px;height:{fh*.46*z:.0f}px" viewBox="0 0 {fw} {fh}">{fa}</svg><p class="f">هر آیکون، سر جاش.</p></div></div></div>'''
    shot(html,out.with_suffix('.png'),w,h,1 if social else 2); save(Image.open(out.with_suffix('.png')),out); out.with_suffix('.png').unlink()
if __name__=="__main__":
    marks.main(); icons(); (B/"github").mkdir(exist_ok=True)
    for t in THEMES: banner(t,1280,440,B/"github"/f"readme-{t}.webp")
    banner("glass",1280,640,B/"github"/"social-preview.jpg",True)
