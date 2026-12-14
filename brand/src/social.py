"""Every picture for social media -> brand/social. Each one is a single scene drawn in both themes:
graphite with English on the left, glass with Persian on the right, cut along the 14 degree lean of the orange tile.
python brand/src/social.py [part of a name]   Needs Pillow, Chrome and Anjoman Max in brand/fonts."""
import sys
from math import tan, radians, cos, sin, pi
from build import *
O=B/"social"; LEAN=tan(radians(14)); INK="#1B2440"
CSS=FONTS+TILES+'''
.s{position:absolute;inset:0}.s.sky{overflow:hidden}.x{position:absolute;z-index:9;color:#fff}.x svg{display:block}
.en{font-family:Int;font-weight:500;letter-spacing:-.016em;line-height:1.4;text-align:left}.fa{font-family:AMax;direction:rtl;text-align:right;line-height:1.6;font-variation-settings:'wght' 620,'DOTS' 1}
h1.en{font-family:SG;font-weight:600;letter-spacing:-.035em;line-height:1.08}h1.fa{line-height:1.32;font-variation-settings:'wght' 850,'DOTS' 1}
.lid{position:absolute;border-style:solid;border-radius:5%/8%}.glass .lid{border-color:rgba(255,255,255,.8);background:rgba(255,255,255,.14)}.graphite .lid{border-color:rgba(255,255,255,.34);background:rgba(0,0,0,.2)}
.glass .t.ghost,.graphite .t.ghost{background:none;box-shadow:none;backdrop-filter:none;border:3px dashed rgba(255,255,255,.75)}.glass .t.ghost{border-color:rgba(29,63,158,.62)}.graphite .t.ghost{border-color:rgba(255,255,255,.42)}
.area{position:absolute;border:3px solid rgba(255,255,255,.7);background:rgba(255,255,255,.12)}.graphite .area{border-color:rgba(255,255,255,.4);background:rgba(255,255,255,.05)}'''
def wm(l,h,ink="#fff",hot=None):
    b,w,H=wordmark(l,ink,hot or ("#FF8A45" if l=="en" else "#FFC08F")); return f'<svg style="width:{w*h/H:.0f}px;height:{h:.0f}px" viewBox="0 0 {w} {H}">{b}</svg>'
def tile(x,y,s,a=0,k=""): return f'<i class="t {k}" style="left:{x-s/2:.1f}px;top:{y-s/2:.1f}px;width:{s:.1f}px;height:{s:.1f}px;transform:rotate({a}deg)"></i>'
def cells(rows,cx,cy,s,g,lift=.3):
    """Draws a text picture: # tile, o empty place, . nothing, * the orange tile, hovering over its place."""
    p=s+g; out=[]; w,h=max(map(len,rows)),len(rows)
    for r,line in enumerate(rows):
        for c,k in enumerate(line):
            x,y=cx+(c-(w-1)/2)*p,cy+(r-(h-1)/2)*p
            if k=="#": out.append((x,y,s))
            elif k=="o": out.append((x,y,s,0,"ghost"))
            elif k=="*": out.append((x+s*lift/3,y-s*lift,s,14,"hot"))
    return out
def scene(name,w,h,tiles,text="",orb=None,at=.5,under="",css="",scale=1):
    if len(sys.argv)>1 and sys.argv[1] not in name: return
    cx=w*at; a,b=cx+h/2*LEAN,cx-h/2*LEAN; ox,oy,r=orb or (cx,h*.52,h*.27); still="".join(tile(*t) for t in tiles if t[-1]!="hot"); hot="".join(tile(*t) for t in tiles if t[-1]=="hot"); e=max(2,min(w,h)/420)
    def side(theme,clip): return f'<div class="s sky {theme}" style="clip-path:polygon({clip})"><b class="orb" style="width:{2*r:.0f}px;height:{2*r:.0f}px;left:{ox-r:.0f}px;top:{oy-r:.0f}px"></b>{under}{still}</div>'
    line=f'''<svg class="s" style="z-index:4" width="{w}" height="{h}"><defs><linearGradient id="l" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".95"/><stop offset=".5" stop-color="#fff" stop-opacity=".6"/><stop offset="1" stop-color="#fff" stop-opacity=".95"/></linearGradient></defs>
<polygon points="{a},0 {a+e*7},0 {b+e*7},{h} {b},{h}" fill="#fff" opacity=".16"/><polygon points="{a-e/2},0 {a+e/2},0 {b+e/2},{h} {b-e/2},{h}" fill="url(#l)"/></svg>'''
    html=f'<meta charset="utf-8"><style>{CSS}body{{width:{w}px;height:{h}px;position:relative;overflow:hidden}}{css}</style>'+side("graphite",f"0 0,{a:.1f}px 0,{b:.1f}px {h}px,0 {h}px")+side("glass",f"{a:.1f}px 0,{w}px 0,{w}px {h}px,{b:.1f}px {h}px")+line+f'<div class="s sky glass" style="background:none;z-index:6;overflow:visible">{hot}</div>{text}'
    f=O/name; f.parent.mkdir(parents=True,exist_ok=True); shot(html,f,max(w,520),max(h,620),scale); im=Image.open(f).convert("RGB"); im=im.crop((0,0,w*scale,h*scale)); im.save(f,optimize=True); print(f"{name:34}{im.width}x{im.height}  {f.stat().st_size//1024} KB")
def names(y,m,hh,sub,gap=.34):
    """Both names at the same height, English left, Persian right, with the taglines on one line."""
    return (f'<div class="x" style="left:{m}px;top:{y}px"><div style="padding-top:{hh*.17:.0f}px">{wm("en",hh*.74)}</div><p class="en" style="font-size:{sub}px;margin-top:{hh*gap:.0f}px">Every icon in its place.</p></div>'
            f'<div class="x" style="right:{m}px;top:{y}px"><div style="display:flex;justify-content:flex-end">{wm("fa",hh*1.12)}</div><p class="fa" style="font-size:{sub*1.12:.0f}px;margin-top:{hh*(gap-.22):.0f}px">هر آیکون، سر جاش.</p></div>')
# ---- profile picture, for every network. The mark fills the picture so a round crop keeps all four tiles.
STRONG=".graphite .t{background:rgba(206,211,222,.46)}.glass .t{background:rgba(255,255,255,.66)}.graphite .orb{opacity:.34}"     # small pictures need solid tiles
MARK=[]
def avatar():
    k=.92; f=lambda x,y:(503+(x-50)*10.8*k,540+(y-50.5)*10.8*k); s=26*10.8*k
    t=[(*f(x+13,y+13),s) for x,y in marks.REST]+[(*f(67,30),s,14,"hot")]
    MARK[:]=t; scene("profile.png",1080,1080,t,orb=(*f(66,60),215),css=STRONG)
def banners():
    # 2560x1440 on a TV, only the middle 2560x423 on a computer, only the middle 1546x423 on a phone
    s,g=118,30; p=s+g; t=[]
    for c in range(-9,10):
        for r in range(-5,6):
            x,y=1280+c*p,720+r*p
            if abs(r)<=1 and abs(c)<6: continue
            t.append((x,y,s))
    scene("youtube/banner.png",2560,1440,t+[(1280+26,720-8,150,14,"hot")],names(622,548,112,36),orb=(1280,735,215))
    def wide(name,w,h,s,g,y,m,hh,sub,orb=None):
        p=s+g; n=int(w/p/2)+2; ty=h-s*.62; t=[(w/2+c*p,ty,s) for c in range(-n,n+1) if c]; 
        scene(name,w,h,t+[(w/2+s*.10,ty-s*.42,s,14,"hot")],names(y,m,hh,sub),orb=orb or (w/2,h*.70,h*.27))
    wide("x/header.png",1500,500,104,26,78,96,104,30)
    wide("facebook/cover.png",1640,624,118,30,118,290,98,30)
    wide("linkedin/personal-cover.png",1584,396,84,22,54,190,84,25)
    scene("linkedin/page-cover.png",1512,256,[(756+c*88,128+r*88,68) for c in (-9,-8,8,9) for r in (-1,0,1)]+[(756+8,120,84,14,"hot")],names(62,262,78,24),orb=(756,128,96))
    wide("link-preview.png",1280,640,108,27,104,84,112,32)
def ring(n,cx,cy,r,s): return [(cx+r*sin(2*pi*i/n),cy-r*cos(2*pi*i/n),s) for i in range(1,n)]+[(cx+s*.12,cy-r-s*.36,s,14,"hot")]
def words(w,h,en,fa,top,bottom,size,m=76,mark=34,sub=("","")):
    """Like a playing card: English from the top left, Persian from the bottom right, the two small names in the other corners."""
    s=f'<div class="x" style="left:{m}px;top:{top}px"><h1 class="en" style="font-size:{size}px">{en}</h1>'+(f'<p class="en" style="font-size:{size*.43:.0f}px;margin-top:{size*.34:.0f}px;opacity:.86">{sub[0]}</p>' if sub[0] else "")+'</div>'
    s+=f'<div class="x" style="right:{m}px;bottom:{bottom}px;color:{INK}"><h1 class="fa" style="font-size:{size*1.06:.0f}px">{fa}</h1>'+(f'<p class="fa" style="font-size:{size*.47:.0f}px;margin-top:{size*.1:.0f}px">{sub[1]}</p>' if sub[1] else "")+'</div>'
    return s+(f'<div class="x" style="right:{m}px;top:{top}px">{wm("fa",mark*1.5)}</div><div class="x" style="left:{m}px;bottom:{bottom+mark*.3:.0f}px">{wm("en",mark)}</div>' if mark else "")
def area(x,y,w,h,label="",l="en",r=34,dash=False):
    t=f'<span class="{l}" style="position:absolute;{"left" if l=="en" else "right"}:20px;top:{12 if l=="en" else 6}px;font-size:{28 if l=="en" else 31}px;color:#fff">{label}</span>' if label else ""
    return f'<b class="area" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;border-radius:{r}px;font-weight:500{";border-style:dashed" if dash else ""}">{t}</b>'
def grid(x,y,c,r,s,g): return [(x+s/2+i*(s+g),y+s/2+j*(s+g),s) for j in range(r) for i in range(c)]
HEART=[".##.##.","#######","###*###",".#####.","..###..","...#..."]; CODE=["..#...#..",".#.....#.","#...*...#",".#.....#.","..#...#.."]
POINTER='<svg class="x" style="left:{x}px;top:{y}px;width:74px;height:74px;z-index:8;filter:drop-shadow(0 4px 8px rgba(0,0,0,.4))" viewBox="0 0 24 24"><path d="M5 3l14.5 8.2-6.6 1.5-3.2 6.2z" fill="#fff" stroke="#1B2440" stroke-width="1.1" stroke-linejoin="round"/></svg>'
def posts():
    W,H,cy=1080,1440,716; C=lambda rows,s=88,g=20,y=cy:cells(rows,W/2,y,s,g)
    def post(name,tiles,en,fa,sub=("",""),**k):
        size=k.pop("size",74); k.setdefault("orb",(W/2,cy,250)); extra=k.pop("text",""); scene(f"instagram/{name}.png",W,H,tiles,words(W,H,en,fa,76,70,size,sub=sub)+extra,**k)
    big=lambda l,h,ink:wm(l,h,ink,"#FF6A1F" if ink==INK else None)
    scene("instagram/post-1-hello.png",W,H,C(["########","###*####","########"],98,22),
        f'<div class="x" style="left:76px;top:96px">{big("en",94,"#fff")}<p class="en" style="font-size:40px;margin-top:38px">Every icon in its place.</p></div><div class="x" style="right:76px;bottom:84px;color:{INK}"><div style="display:flex;justify-content:flex-end">{big("fa",136,INK)}</div><p class="fa" style="font-size:45px;margin-top:22px">هر آیکون، سر جاش.</p></div>',orb=(W/2,cy,290))
    post("post-2-pick",C(HEART,78,18),"Pick a<br>layout first.","اول مدلش رو<br>انتخاب کن.",("Columns, groups,<br>a dock or a heart.","ستونی، دسته‌ای، داک یا قلب."))
    post("post-3-preview",C(["##oooo##","##o*oo##","##oooo##","##oooo##"],88,20),"See it before<br>it moves.","اول ببین،<br>بعد بچین.",("Nothing moves<br>without a preview.","هیچ آیکونی بی‌خبر جابه‌جا نمی‌شه."))
    lid=lambda x:f'<b class="lid" style="left:{x}px;top:536px;width:420px;height:290px;border-width:9px;border-radius:26px"></b><b class="lid" style="left:{x+155}px;top:858px;width:110px;height:0;border-width:5px;border-radius:9px"></b>'
    s,g=48,13; post("post-4-monitors",grid(96,564,1,4,s,g)+grid(936,564,1,4,s,g)+grid(234,748,4,1,s,g)+grid(608,748,4,1,s,g)+[(W/2+4,600,66,14,"hot")],"Two monitors.<br>Three, too.","دو مانیتور؟<br>سه تا هم می‌شه.",("One layout<br>across all of them.","یه مدل برای همه‌شون."),under=lid(68)+lid(592),orb=(W/2,cy-40,200))
    k=4.4; q=lambda x,y:(W/2+(x-50)*k-9,cy+(y-50)*k); post("post-5-themes",[(W/2,cy,100*k)]+[(*q(x+13,y+13),26*k) for x,y in marks.REST]+[(*q(67,30),26*k,14,"hot")],"Glass<br>or Graphite?","شیشه‌ای<br>یا گرافیتی؟",("Your icons can match.","آیکون‌هات هم هم‌رنگ می‌شن."),orb=(W/2+52,cy+40,118),css=".s .t:not(.hot):not(:nth-of-type(1)){background:rgba(255,255,255,.34)}")
    post("post-6-put-back",ring(12,W/2,cy+14,212,84),"Changed<br>your mind?","پشیمون<br>شدی؟",("One click<br>puts it all back.","با یه کلیک همه‌چی برمی‌گرده."),orb=(W/2,cy+14,120))
    a=[(84,468,"Work","en"),(84,732,"Games","en"),(596,468,"عکس‌ها","fa"),(596,732,"اسناد","fa")]; t=sum([grid(x+30,y+72,4,2,72,18) for x,y,*_ in a],[]); hot=t.pop(3)
    post("post-7-groups",t+[(W/2-4,640,78,14,"hot")],"Work here.<br>Games there.","کار این‌ور،<br>بازی اون‌ور.",("It knows your apps<br>and your files.","برنامه‌ها و فایل‌هات رو می‌شناسه."),under="".join(area(x,y,400,246,n,l) for x,y,n,l in a),orb=(W/2,cy,170))
    t=grid(250,500,6,4,80,20); post("post-8-your-own",t[:9]+t[10:17]+[(t[9][0]+12,t[9][1]-24,80,14,"hot")],"Draw your<br>own layout.","مدل خودت<br>رو بکش.",("Say where,<br>and what goes there.","بگو کجا، چی توش بیاد."),under=area(222,472,636,436,r=30,dash=True),text=POINTER.format(x=842,y=892),orb=(W/2,cy-30,170))
    post("post-9-open-source",C(CODE,80,18),"Free and<br>open source.","رایگان<br>و متن‌باز.",("MIT licence.<br>Nothing is uploaded.","مجوز MIT. هیچی آپلود نمی‌شه."),orb=(W/2,cy,190))
    scene("instagram/post-blank.png",W,H,[(W/2+60,140,92,14,"hot")],words(W,H,"","",76,70,74),orb=(W/2,cy,230))
def tall():
    W,H,cy=1080,1920,930
    scene("instagram/story-hello.png",W,H,cells(["######","######","##*###","######"],W/2,cy-10,124,28),
        f'<div class="x" style="left:76px;top:270px">{wm("en",98)}<p class="en" style="font-size:42px;margin-top:38px">Every icon in its place.</p></div><div class="x" style="right:76px;bottom:350px;color:{INK}"><div style="display:flex;justify-content:flex-end">{wm("fa",138,INK,"#FF6A1F")}</div><p class="fa" style="font-size:47px;margin-top:20px">هر آیکون، سر جاش.</p></div>',orb=(W/2,cy,330))
    scene("instagram/story-blank.png",W,H,[(W/2+118,280,104,14,"hot")],words(W,H,"","",270,350,74,mark=40),orb=(W/2,H/2,250))
    scene("instagram/reel-cover-blank.png",W,H,[(W/2+118,330,104,14,"hot")],words(W,H,"","",310,420,74,mark=40),orb=(W/2,H/2,250))
def highlights():
    W,H=1080,1920
    for n,rows in {"about":["#*","##"],"layouts":["#.#","#*#","#.#"],"download":["..#..","..#..","#####",".###.","..*.."],"help":[".###.","#...#","...#.","..#..",".....","..*.."],"you":[".#.#.","#####","#####",".###.","..*.."]}.items():
        s={2:150,3:112}.get(len(rows),74); scene(f"instagram/highlight-{n}.png",W,H,cells(rows,W/2,H/2+(14 if n=="about" else 0),s,s*.2,.3 if n in("about","layouts") else .02),orb=(W/2,H/2,210),css=STRONG)
def videos():
    W,H=1920,1080; row=lambda:[(W/2+c*160,H-88,124) for c in range(-7,8) if c]+[(W/2+14,H-150,124,14,"hot")]
    t=lambda en,fa:f'<div class="x" style="left:100px;top:104px"><h1 class="en" style="font-size:150px">{en}</h1></div><div class="x" style="right:100px;top:76px"><h1 class="fa" style="font-size:158px;line-height:1.22">{fa}</h1></div>'
    scene("youtube/thumbnail-hello.png",W,H,row(),t("Tidy<br>your<br>desktop","دسکتاپت<br>رو<br>بچین"),orb=(W/2,H*.70,250))
    scene("youtube/thumbnail-blank.png",W,H,row(),f'<div class="x" style="left:100px;top:90px">{wm("en",58)}</div><div class="x" style="right:100px;top:76px">{wm("fa",88)}</div>',orb=(W/2,H*.70,250))
    scene("youtube/watermark.png",600,600,[(q[0]*600/1080,q[1]*600/1080,q[2]*600/1080,*q[3:]) for q in MARK],orb=(368,355,119),css=STRONG)
if __name__=="__main__":
    avatar(); banners(); posts(); tall(); highlights(); videos()
