"""Prototype icon renderer: any icon -> Clear (light glass) / Smoked (dark glass) tile over the real wallpaper."""
import numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageFont
import json
LUM=np.array([.2126,.7152,.0722])
def smooth(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def shrink(m,r): q=np.pad(m,r+1); return (np.asarray(Image.fromarray((q*255).astype('uint8')).filter(ImageFilter.MinFilter(2*r+1)),float)/255)[r+1:-r-1,r+1:-r-1]
def bbox(m):
    ys,xs=np.where(m); return xs.min(),ys.min(),xs.max()+1,ys.max()+1

def load(p):
    im=Image.open(p).convert('RGBA'); a=np.asarray(im)[...,3]
    inner=a.copy(); inner[:4]=0; inner[-4:]=0; inner[:,:4]=0; inner[:,-4:]=0          # Explorer frames tiny legacy icons
    if (inner>40).any():
        b=bbox(inner>40)
        if b[2]-b[0]<100 and (a>0).sum()>(inner>0).sum(): im=im.crop(b)
    b=bbox(np.asarray(im)[...,3]>24); im=im.crop(b); s=256/max(im.size)
    im=im.resize((max(1,round(im.width*s)),max(1,round(im.height*s))),Image.LANCZOS); c=Image.new('RGBA',(256,256)); c.paste(im,((256-im.width)//2,(256-im.height)//2)); return c

def glyph(im):
    """Coverage mask 0..1 of the symbol, and which strategy was used."""
    px=np.asarray(im,float)/255; rgb,a=px[...,:3],px[...,3]; solid=(a>.5).astype(float)
    x0,y0,x1,y1=bbox(a>.5); fill=solid.sum()/((x1-x0)*(y1-y0)); asp=min(x1-x0,y1-y0)/max(x1-x0,y1-y0)
    if fill>.74 and asp>.9:
        ring=(shrink(solid,9)>.5)&~(shrink(solid,20)>.5); ys,xs=np.where(ring); A=np.c_[np.ones(len(xs)),xs/256,ys/256]; w=np.ones(len(xs))
        for _ in range(6):                                                           # robust plane = the plate, gradients included
            co=np.linalg.lstsq(A*w[:,None],rgb[ring]*w[:,None],rcond=None)[0]; res=np.linalg.norm(A@co-rgb[ring],axis=1); w=1/(1+(res/.06)**2)
        if np.median(res)<.07:
            Y,X=np.mgrid[:256,:256]; plate=co[0]+X[...,None]/256*co[1]+Y[...,None]/256*co[2]; d=np.linalg.norm(rgb-plate,axis=2)*(shrink(solid,7)>.5)
            top=np.percentile(d[d>.12],92) if (d>.12).sum()>200 else 0
            if top>.2: return smooth(d,.38*top,.8*top)*a,'plate'
    L=rgb@LUM; v=L[a>.5]; lo,hi=np.percentile(v,[4,96])
    if hi-lo<.12: return a,'flat'                                                    # single tone: silhouette
    return (.30+.70*np.clip((L-lo)/(hi-lo),0,1)**.9)*a,'tone'

def fit(m,n,frac):
    x0,y0,x1,y1=bbox(m>.15); g=Image.fromarray((m[y0:y1,x0:x1]*255).astype('uint8')); s=n*frac/max(g.size)
    g=g.resize((max(1,round(g.width*s)),max(1,round(g.height*s))),Image.LANCZOS); o=Image.new('L',(n,n)); o.paste(g,((n-g.width)//2,(n-g.height)//2)); return np.asarray(o,float)/255

def sample(img,x,y):
    h,w=img.shape[:2]; x=np.clip(x,0,w-1.001); y=np.clip(y,0,h-1.001); i=x.astype(int); j=y.astype(int); u=(x-i)[...,None]; v=(y-j)[...,None]
    return (img[j,i]*(1-u)+img[j,i+1]*u)*(1-v)+(img[j+1,i]*(1-u)+img[j+1,i+1]*u)*v

def tile(canvas,blur,x,y,n,mask,mode):
    """Draws one tile in place. canvas/blur: float RGB 0..1."""
    p=int(n*.22); N=n+2*p; Y,X=np.mgrid[:N,:N]; r=n/2; u=(X+.5-p-r)/r; v=(Y+.5-p-r)/r; f=(np.abs(u)**5+np.abs(v)**5)**.2
    cov=np.clip((1-f)*r+.5,0,1); reg=canvas[y-p:y-p+N,x-p:x-p+N]
    sh=np.asarray(Image.fromarray((np.roll(cov,int(n*.05),0)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(n*.07)),float)/255
    base=reg*(1-.30*sh[...,None]*(1-cov[...,None]))
    k=1-.34*smooth(f,.55,1.0)                                                         # lens: edges bend the wallpaper inwards
    g=sample(blur,x+r+u*r*k,y+r+v*r*k); lum=(g@LUM)[...,None]; g=lum+(g-lum)*(1.35 if mode=='clear' else .75)
    if mode=='clear': g=g*.74+.26; g+=.07*(1-(v[...,None]+1)/2)
    else: g=g*.34+np.array([.055,.06,.072]); g+=.035*(1-(v[...,None]+1)/2)
    edge=np.exp(-(((1-f)*r-.9*n/96)/(1.15*n/96))**2); lit=np.abs((u+v)/1.6)**1.4*.9+.16
    rim=(edge*lit*(.85 if mode=='clear' else .5))[...,None]; g=g*(1-rim)+rim
    m=np.zeros((N,N)); m[p:p+n,p:p+n]=mask
    ms=np.asarray(Image.fromarray((np.roll(m,max(1,n//60),0)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(n*.02)),float)[...,None]/255
    if mode=='clear': g=g*(1-.22*ms); ink,op=1.0,.97
    else: g=g*(1-.35*ms); ink,op=np.array([.80,.82,.85]),.92
    m=m[...,None]*op; g=g*(1-m)+ink*m
    c=cov[...,None]; canvas[y-p:y-p+N,x-p:x-p+N]=np.clip(base*(1-c)+g*c,0,1)
