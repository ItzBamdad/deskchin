from glass import *
d=json.load(open('icons/icons.json',encoding='utf-8'))['items']; ims=[load(f"icons/{i['i']}.png") for i in d]; gl=[glyph(i) for i in ims]
for i,(m,s) in zip(d,gl): print(i['i'],s,i['name'].encode('ascii','replace').decode())
W=Image.open('wall.img').convert('RGB').resize((1920,1200),Image.LANCZOS); n=96; w,h=1600,400; crop=W.crop((60,200,60+w,200+h)); out=Image.new('RGB',(w,h*3))
F=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
for b,mode in enumerate(('orig','clear','smoked')):
    c=np.asarray(crop,float)/255; bl=np.asarray(crop.filter(ImageFilter.GaussianBlur(9)),float)/255; pos=[(52+(k%10)*152,44+(k//10)*176) for k in range(len(d))]
    if mode!='orig':
        for (x,y),(m,s) in zip(pos,gl): tile(c,bl,x,y,n,fit(m,n,.60 if s!='tone' else .66),mode)
    im=Image.fromarray((c*255).astype('uint8')); dr=ImageDraw.Draw(im)
    for (x,y),o,i in zip(pos,ims,d):
        if mode=='orig': t=o.resize((n,n),Image.LANCZOS); im.paste(t,(x,y),t)
        t=i['name'].replace(' (Preview)','').replace('.txt',''); t=t if len(t)<15 else t[:13]+'…'
        for dx,dy,cl in ((1,1,'#000'),(0,1,'#000'),(0,0,'#fff')): dr.text((x+n/2+dx,y+n+20+dy),t,font=F,fill=cl,anchor='mm')
    out.paste(im,(0,h*b))
out.save('preview.png')
