import numpy as np
from PIL import Image, ImageFilter, ImageDraw
OUT='/Users/musaok/Projects/Farmland/Assets/Resources/Studio/'
def lin(c): return np.where(c<=0.04045, c/12.92, ((c+0.055)/1.055)**2.4)
def srgb(c): c=np.clip(c,0,1); return np.where(c<=0.0031308, c*12.92, 1.055*c**(1/2.4)-0.055)
def sstep(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)

# ------------------------------------------------------------------ the studio's splash: dark, with the mark and the words in gold
im=Image.open('/Users/musaok/Projects/Farmland/Store/OpeningSource/nexvory.jpg').convert('RGB'); o=np.asarray(im).astype(np.float32)/255.
H,W,_=o.shape
boxes={'mark':(236,478,536,731),'title':(108,726,660,794),'tag':(165,796,602,830),'foot':(262,1303,504,1335)}
# the backdrop without them: what is left, smoothed over the gaps
keep=np.ones((H,W),np.float32)
for (x0,y0,x1,y1) in boxes.values(): keep[max(0,y0-24):y1+24, max(0,x0-24):x1+24]=0
def box(a,r,axis):
    a=np.moveaxis(a,axis,0); n=a.shape[0]
    p=np.concatenate([np.repeat(a[:1],r,axis=0),a,np.repeat(a[-1:],r,axis=0)],axis=0).astype(np.float64)
    c=np.cumsum(np.concatenate([np.zeros_like(p[:1]),p],axis=0),axis=0)
    out=(c[2*r+1:2*r+1+n]-c[:n])/(2*r+1)
    return np.moveaxis(out,0,axis)
def blur(a,s):
    r=int(s*0.9)
    for _ in range(3): a=box(box(a,r,0),r,1)
    return a.astype(np.float32)
# (smoothed at a few widths: where a narrow one does not reach into a gap, a wider one fills it)
bg=np.zeros_like(o); got=np.zeros((H,W),np.float32)
for sg in (46,110,240):
    wsum=blur(keep,sg)
    est=np.stack([blur(o[:,:,c]*keep,sg)/np.maximum(wsum,1e-4) for c in range(3)],axis=2)
    take=np.clip((wsum-0.15)/0.25,0,1)*(1-got)
    bg+=est*take[:,:,None]; got+=take
bg=np.where(got[:,:,None]>0.999, bg, bg+est*(1-got)[:,:,None])
bg=np.clip(bg,0,1)
Image.fromarray((bg*255+0.5).astype(np.uint8)).resize((192,344),Image.BICUBIC).save(OUT+'nex_bg.png')
bgs=np.asarray(Image.open(OUT+'nex_bg.png').resize((W,H),Image.BILINEAR)).astype(np.float32)/255.
ol,bl=lin(o),lin(bgs)
def piece(name,box):
    x0,y0,x1,y1=box
    d=(o[y0:y1,x0:x1]-bgs[y0:y1,x0:x1]).max(axis=2)
    w=sstep(7/255.,20/255.,d)
    r=np.clip(ol[y0:y1,x0:x1]-bl[y0:y1,x0:x1],0,1)*w[:,:,None]
    m=r.max(axis=2)
    a=np.sqrt(m)
    # feather the cut's own edge
    h,wd=a.shape; yy,xx=np.mgrid[0:h,0:wd]
    edge=np.minimum(np.minimum(xx,wd-1-xx),np.minimum(yy,h-1-yy))
    a=a*np.clip(edge/6.,0,1)
    c=np.where(a[:,:,None]>1e-3, r/np.maximum(a[:,:,None],1e-3), 0)
    gold=np.array([0.80,0.62,0.30],np.float32)
    c=np.where(a[:,:,None]>1e-3, c, lin(gold)[None,None,:])
    rgba=np.dstack([srgb(c),a])
    Image.fromarray((np.clip(rgba,0,1)*255+0.5).astype(np.uint8),'RGBA').save(OUT+'nex_'+name+'.png')
    return rgba
P={k:piece(k,b) for k,b in boxes.items()}
# where the mark is solid metal (a light runs over that part only)
x0,y0,x1,y1=boxes['mark']
lum=o[y0:y1,x0:x1].max(axis=2)
ma=sstep(70/255.,120/255.,lum)
mask=np.dstack([np.ones_like(ma)]*3+[ma])
Image.fromarray((mask*255+0.5).astype(np.uint8),'RGBA').save(OUT+'nex_markmask.png')
# check: put the pieces back on the backdrop the way the screen will (in linear light) and compare with the picture
res=bl.copy()
for k,(x0,y0,x1,y1) in boxes.items():
    rgba=np.asarray(Image.open(OUT+'nex_'+k+'.png')).astype(np.float32)/255.
    a=rgba[:,:,3:4]; res[y0:y1,x0:x1]=lin(rgba[:,:,:3])*a+res[y0:y1,x0:x1]*(1-a)
back=srgb(res)
print('nexvory: mean abs difference from the picture', float(np.abs(back-o).mean()*255), 'max', float(np.abs(back-o).max()*255))
Image.fromarray((back*255+0.5).astype(np.uint8)).save('/tmp/nex_check.png')

# ------------------------------------------------------------------ the loading page
im=Image.open('/Users/musaok/Projects/Farmland/Store/OpeningSource/loading.jpg').convert('RGB'); W,H=im.size
# the bar's inside is emptied (the game draws the filling itself)
big=Image.new('L',(W*4,H*4),0); ImageDraw.Draw(big).rounded_rectangle((119*4,1223*4,650*4,1280*4),radius=9*4,fill=255)
m=np.asarray(big.resize((W,H),Image.LANCZOS)).astype(np.float32)/255.
a=np.asarray(im).astype(np.float32)
track=np.zeros_like(a); 
for y in range(H):
    t=np.clip((y-1223)/12.,0,1); track[y,:]=np.array([119,51,26])*(1-t)+np.array([133,64,33])*t
a=a*(1-m[:,:,None])+track*m[:,:,None]
yy,xx=np.mgrid[0:H,0:W]
edge=np.minimum(np.minimum(xx,W-1-xx),np.minimum(yy,H-1-yy)).astype(np.float32)
alpha=sstep(0,34,edge)
Image.fromarray(np.dstack([a,alpha*255]).clip(0,255).astype(np.uint8),'RGBA').save(OUT+'loading.png')
# what goes round it on screens of another shape: each row carries on in the colour of the picture's own edges
src=np.asarray(im).astype(np.float32)
rows=(src[:,:10].mean(axis=1)+src[:,-10:].mean(axis=1))*0.5
rows=box(box(box(rows,30,0),30,0),30,0)
rows[:60]=rows[0:6].mean(axis=0)*0+src[0:4].reshape(-1,3).mean(axis=0); rows[-60:]=src[-4:].reshape(-1,3).mean(axis=0)
rows=box(box(rows,24,0),24,0)
Image.fromarray(np.repeat(rows[:,None,:],4,axis=1).clip(0,255).astype(np.uint8)).resize((4,344),Image.BILINEAR).save(OUT+'loading_bg.png')
Image.fromarray(a.clip(0,255).astype(np.uint8)).crop((60,1150,708,1376)).save('/tmp/bar_clean.png')
print('done')
