"""Every picture for social media -> brand/social. All black: smoked glass tiles, and the only light is the orange one.
English on the left, Persian on the right, always side by side.
python brand/src/social.py [part of a name]   Needs Pillow, Chrome and Anjoman Max in brand/fonts."""
import sys
from math import cos, sin, pi
from build import *
O=B/"social"
CSS=FONTS+'''body{position:relative;overflow:hidden;background:#08090B;color:#F2F3F5}
.bg{position:absolute;inset:0;background:radial-gradient(120% 90% at 50% -10%,#24262C 0%,#131418 42%,#08090B 100%)}
.t{position:absolute;border-radius:29%;background:linear-gradient(155deg,rgba(255,255,255,.24),rgba(255,255,255,.07) 64%);backdrop-filter:blur(12px);box-shadow:inset 0 1.5px .5px rgba(255,255,255,.34),inset 1px 0 .5px rgba(255,255,255,.12),inset 0 -1px .5px rgba(255,255,255,.07),0 10px 24px rgba(0,0,0,.5)}
.t.solid{background:linear-gradient(155deg,#8B909C,#565A65)}
.t.ghost{background:none;box-shadow:none;backdrop-filter:none;border:2.5px dashed rgba(255,255,255,.3)}
.t.hot{background:linear-gradient(170deg,#FFA064,#FF5A12);backdrop-filter:none;box-shadow:inset 0 2px 1px rgba(255,255,255,.55),0 12px 30px rgba(0,0,0,.5);z-index:3}
.glow{position:absolute;border-radius:50%;background:radial-gradient(circle,rgba(255,122,51,.46) 0%,rgba(255,106,31,.17) 32%,rgba(255,106,31,.06) 58%,transparent 72%)}
.x{position:absolute;z-index:5}.x svg{display:block}.r{right:0;display:flex;flex-direction:column;align-items:flex-end}
.en{font-family:Int;font-weight:500;letter-spacing:-.016em;line-height:1.42;text-align:left}.fa{font-family:AMax;direction:rtl;text-align:right;line-height:1.65;font-variation-settings:'wght' 560,'DOTS' 1}p{color:#A3A8B3}
h1.en{font-family:SG;font-weight:600;letter-spacing:-.035em;line-height:1.1}h1.fa{line-height:1.36;font-variation-settings:'wght' 850,'DOTS' 1}
.lid{position:absolute;border:9px solid rgba(255,255,255,.2);border-radius:28px;background:rgba(255,255,255,.025)}.foot{position:absolute;height:10px;border-radius:9px;background:rgba(255,255,255,.2)}
.area{position:absolute;border:2.5px solid rgba(255,255,255,.24);background:rgba(255,255,255,.03);color:#F2F3F5}'''
def wm(l,h): b,w,H=wordmark(l,"#F2F3F5","#FF7A33"); return f'<svg style="width:{w*h/H:.0f}px;height:{h:.0f}px" viewBox="0 0 {w} {H}">{b}</svg>'
def tile(x,y,s,a=0,k=""): return f'<i class="t {k}" style="left:{x-s/2:.1f}px;top:{y-s/2:.1f}px;width:{s:.1f}px;height:{s:.1f}px;transform:rotate({a}deg)"></i>'
def cells(rows,cx,cy,s,g,lift=.3,k=""):
    """Draws a text picture: # tile, o empty place, . nothing, * the orange tile, hovering over its place."""
    p=s+g; out=[]; w,h=max(map(len,rows)),len(rows)
    for r,line in enumerate(rows):
        for c,ch in enumerate(line):
            x,y=cx+(c-(w-1)/2)*p,cy+(r-(h-1)/2)*p
            if ch=="#": out.append((x,y,s,0,k))
            elif ch=="o": out.append((x,y,s,0,"ghost"))
            elif ch=="*": out.append((x+s*lift/3,y-s*lift,s,14,"hot"))
    return out
def scene(name,w,h,tiles,text="",under="",light=2.5):
    if len(sys.argv)>1 and sys.argv[1] not in name: return
    glow="".join(f'<b class="glow" style="left:{x-s*light:.0f}px;top:{y-s*light:.0f}px;width:{s*light*2:.0f}px;height:{s*light*2:.0f}px"></b>' for x,y,s,_,k in (q for q in tiles if q[-1]=="hot"))
    html=f'<meta charset="utf-8"><style>{CSS}body{{width:{w}px;height:{h}px}}</style><div class="bg"></div>{glow}{under}{"".join(tile(*t) for t in tiles)}{text}'
    f=O/name; f.parent.mkdir(parents=True,exist_ok=True); raw=f.with_suffix('.png'); shot(html,raw,max(w,520),max(h,620)); im=Image.open(raw).crop((0,0,w,h)); raw.unlink(); save(im,f); print(f"{name:34}{im.width}x{im.height}  {f.stat().st_size//1024} KB")
def pair(m,en,fa,top=None,bottom=None):
    e=f"top:{top}px" if bottom is None else f"bottom:{bottom}px"; return f'<div class="x" style="left:{m}px;{e}">{en}</div><div class="x r" style="right:{m}px;{e}">{fa}</div>'
def names(m,hh,sub=0,**at):
    """Both names on one baseline, taglines under them."""
    t=lambda l,s:f'<p class="{l}" style="font-size:{sub if l=="en" else sub*1.12:.0f}px;margin-top:{hh*(.34 if l=="en" else .12):.0f}px">{s}</p>' if sub else ""
    return pair(m,f'<div style="padding-top:{hh*.17:.0f}px">{wm("en",hh*.74)}</div>'+t("en","Every icon in its place."),wm("fa",hh*1.12)+t("fa","هر آیکون، سر جاش."),**at)
def words(m,size,en,fa,sub,bottom):
    return pair(m,f'<h1 class="en" style="font-size:{size}px">{en}</h1><p class="en" style="font-size:{size*.47:.0f}px;margin-top:{size*.32:.0f}px">{sub[0]}</p>',f'<h1 class="fa" style="font-size:{size*1.02:.0f}px;margin-top:{-size*.16:.0f}px">{fa}</h1><p class="fa" style="font-size:{size*.5:.0f}px;margin-top:{size*.12:.0f}px">{sub[1]}</p>',top=bottom)
def mark_tiles(cx,cy,w,k="solid"):
    u=w/65; f=lambda x,y:(cx+(x-50)*u,cy+(y-50.5)*u); return [(*f(x+13,y+13),26*u,0,k) for x,y in marks.REST]+[(*f(67,30),26*u,14,"hot")]
def profile():
    scene("profile.jpg",1080,1080,mark_tiles(540,540,620),light=1.7); scene("youtube/watermark.jpg",600,600,mark_tiles(300,300,390),light=1.7)
def banners():
    # 2560x1440 on a TV, only the middle 2560x423 on a computer, only the middle 1546x423 on a phone
    s,g=118,30; p=s+g; t=[(1280+c*p,720+r*p,s,0,"") for c in range(-9,10) for r in range(-5,6) if not(abs(r)<=1 and abs(c)<6)]
    scene("youtube/banner.jpg",2560,1440,t+[(1280,720,150,14,"hot")],names(548,112,36,top=622))
    def wide(name,w,h,s,g,y,m,hh,sub):
        p=s+g; n=int(w/p/2)+2; ty=h-s*.66; scene(name,w,h,[(w/2+c*p,ty,s,0,"") for c in range(-n,n+1) if c]+[(w/2+s*.1,ty-s*.42,s,14,"hot")],names(m,hh,sub,top=y))
    wide("x/header.jpg",1500,500,104,26,84,96,104,30); wide("facebook/cover.jpg",1640,624,118,30,130,290,100,30)
    wide("linkedin/personal-cover.jpg",1584,396,84,22,58,190,84,25); wide("link-preview.jpg",1280,640,108,27,112,84,112,32)
    scene("linkedin/page-cover.jpg",1512,256,[(756+c*88,128+r*88,68,0,"") for c in (-9,-8,8,9) for r in (-1,0,1)]+[(756,126,84,14,"hot")],names(262,78,24,top=66))
def ring(n,cx,cy,r,s): return [(cx+r*sin(2*pi*i/n),cy-r*cos(2*pi*i/n),s,0,"") for i in range(1,n)]+[(cx+s*.12,cy-r-s*.34,s,14,"hot")]
def area(x,y,w,h,label="",l="en",r=34,dash=False):
    t=f'<span class="{l}" style="position:absolute;{"left" if l=="en" else "right"}:24px;top:{15 if l=="en" else 8}px;font-size:{29 if l=="en" else 32}px">{label}</span>' if label else ""
    return f'<b class="area" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;border-radius:{r}px{";border-style:dashed" if dash else ""}">{t}</b>'
def grid(x,y,c,r,s,g): return [(x+s/2+i*(s+g),y+s/2+j*(s+g),s,0,"") for j in range(r) for i in range(c)]
HEART=[".##.##.","#######","###*###",".#####.","..###..","...#..."]; CODE=["..#...#..",".#.....#.","#...*...#",".#.....#.","..#...#.."]
POINTER='<svg class="x" style="left:{x}px;top:{y}px;width:78px;height:78px;z-index:8;filter:drop-shadow(0 4px 8px rgba(0,0,0,.6))" viewBox="0 0 24 24"><path d="M5 3l14.5 8.2-6.6 1.5-3.2 6.2z" fill="#fff" stroke="#15161A" stroke-width="1.1" stroke-linejoin="round"/></svg>'
def posts():
    W,H,cx,cy,m=1080,1440,540,590,80; C=lambda rows,s,g,y=cy:cells(rows,cx,y,s,g)
    def post(name,tiles,en,fa,sub,text="",**k): scene(f"instagram/{name}.jpg",W,H,tiles,names(m,50,top=72)+words(m,62,en,fa,sub,1074)+text,**k)
    scene("instagram/post-1-hello.jpg",W,H,C(["#######","#######","###*###","#######","#######"],112,26,540),names(m,94,33,top=1122))
    post("post-2-pick",C(HEART,102,24),"Pick a<br>layout first.","اول مدلش رو<br>انتخاب کن.",("Columns, groups,<br>a dock or a heart.","ستونی، دسته‌ای،<br>داک یا قلب."))
    post("post-3-preview",C(["##ooo##","##o*o##","##ooo##","##ooo##"],108,26),"See it before<br>it moves.","اول ببین،<br>بعد بچین.",("Nothing moves<br>without a preview.","هیچ آیکونی بی‌خبر<br>جابه‌جا نمی‌شه."))
    lid=lambda x:f'<b class="lid" style="left:{x}px;top:410px;width:440px;height:310px"></b><b class="foot" style="left:{x+160}px;top:752px;width:120px"></b>'
    s,g=52,14; post("post-4-monitors",grid(100,440,1,4,s,g)+grid(928,440,1,4,s,g)+grid(236,638,4,1,s,g)+grid(586,638,4,1,s,g)+[(cx,480,72,14,"hot")],"Two monitors.<br>Three, too.","دو مانیتور؟<br>سه تا هم می‌شه.",("One layout<br>across all of them.","یه مدل<br>برای همه‌شون."),under=lid(70)+lid(570))
    post("post-5-one-look",[(cx,cy,560,0,"")]+mark_tiles(cx,cy,364),"All your icons,<br>one look.","آیکون‌هات،<br>همه یه‌دست.",("Redraw them<br>in Graphite.","گرافیتی‌شون کن."),light=1.5)
    post("post-6-put-back",ring(12,cx,cy+20,290,108),"Changed<br>your mind?","پشیمون<br>شدی؟",("One click<br>puts it all back.","با یه کلیک<br>همه‌چی برمی‌گرده."))
    a=[(80,300,"Work","en"),(80,600,"Games","en"),(560,300,"عکس‌ها","fa"),(560,600,"اسناد","fa")]; t=sum([grid(x+30,y+82,4,2,82,17) for x,y,*_ in a],[]); t.pop(3)
    post("post-7-groups",t+[(468,396,82,14,"hot")],"Work here.<br>Games there.","کار این‌ور،<br>بازی اون‌ور.",("It knows your apps<br>and your files.","برنامه‌ها و فایل‌هات<br>رو می‌شناسه."),under="".join(area(x,y,440,280,n,l) for x,y,n,l in a))
    t=grid(188,316,6,4,98,23); post("post-8-your-own",t[:9]+t[10:17]+[(t[9][0]+12,t[9][1]-28,98,14,"hot")],"Draw your<br>own layout.","مدل خودت<br>رو بکش.",("Say where,<br>and what goes there.","بگو کجا،<br>چی توش بیاد."),under=area(152,280,776,530,r=36,dash=True),text=POINTER.format(x=908,y=792))
    post("post-9-open-source",C(CODE,84,19),"Free and<br>open source.","رایگان<br>و متن‌باز.",("MIT licence.<br>Nothing is uploaded.","مجوز MIT. هیچی<br>آپلود نمی‌شه."))
    scene("instagram/post-blank.jpg",W,H,[],names(m,50,top=72))
def tall():
    W,H=1080,1920; scene("instagram/story-hello.jpg",W,H,cells(["######"]*2+["###*##"]+["######"]*3,540,800,124,28),names(84,94,33,top=1330))
    dock=lambda y:[(540+c*140,y,108,0,"") for c in range(-4,5) if c]+[(552,y-44,108,14,"hot")]
    scene("instagram/story-blank.jpg",W,H,dock(1500),names(84,56,top=280)); scene("instagram/reel-cover-blank.jpg",W,H,dock(1560),names(84,56,top=310))
def highlights():
    for n,rows in {"layouts":["#.#","#*#","#.#"],"download":["..#..","..#..","#####",".###.","..*.."],"help":[".###.","#...#","...#.","..#..",".....","..*.."],"you":[".#.#.","#####","#####",".###.","..*.."]}.items():
        s=118 if len(rows)==3 else 80; scene(f"instagram/highlight-{n}.jpg",1080,1920,cells(rows,540,960,s,s*.2,.3 if n=="layouts" else .02,"solid"),light=1.8)
    scene("instagram/highlight-about.jpg",1080,1920,mark_tiles(540,960,350),light=1.8)
def videos():
    W,H=1920,1080; row=[(960+c*160,H-88,124,0,"") for c in range(-7,8) if c]+[(974,H-146,124,14,"hot")]
    scene("youtube/thumbnail-hello.jpg",W,H,row,pair(100,'<h1 class="en" style="font-size:158px">Tidy<br>your<br>desktop</h1>','<h1 class="fa" style="font-size:164px;line-height:1.24;margin-top:-30px">دسکتاپت<br>رو<br>بچین</h1>',top=110))
    scene("youtube/thumbnail-blank.jpg",W,H,row,names(100,78,top=84))
if __name__=="__main__": profile(); banners(); posts(); tall(); highlights(); videos()
