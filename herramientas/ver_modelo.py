# Vista previa de los modelos de texto: python3 ver_modelo.py modelo salida.png [cabina|auto] 
import sys,math,numpy as np
from PIL import Image,ImageDraw
D='/home/claude/chatarra-celeste/Assets/Resources/Modelos/'
def rot(x,y,z):
    x,y,z=map(math.radians,(x,y,z));cx,sx,cy,sy,cz,sz=math.cos(x),math.sin(x),math.cos(y),math.sin(y),math.cos(z),math.sin(z)
    return np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
def cil(l,top=.5):
    T=[]
    for i in range(l):
        a,b=2*math.pi*i/l,2*math.pi*(i+1)/l
        p=lambda t,y,r:np.array([r*math.cos(t),y,r*math.sin(t)])
        b0,b1,t0,t1=p(a,-.5,.5),p(b,-.5,.5),p(a,.5,top),p(b,.5,top)
        T+=[(b0,b1,t1),(b0,t1,t0),(np.array([0,.5,0.]),t0,t1),(np.array([0,-.5,0.]),b1,b0)]
    return T
def esf(s):
    T=[];P=lambda u,v:np.array([math.sin(v)*math.cos(u),math.cos(v),math.sin(v)*math.sin(u)])*.5
    n=max(3,s//2+1)
    for j in range(n):
        for i in range(s):
            u,w,v,x=2*math.pi*i/s,2*math.pi*(i+1)/s,math.pi*j/n,math.pi*(j+1)/n
            T+=[(P(u,v),P(w,v),P(w,x)),(P(u,v),P(w,x),P(u,x))]
    return T
C=[np.array(p)*.5 for p in((-1,-1,-1),(1,-1,-1),(1,-1,1),(-1,-1,1),(-1,1,-1),(1,1,-1),(1,1,1),(-1,1,1))]
CA=[(C[a],C[b],C[c]) for a,b,c,d in((0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)) for a,b,c in((a,b,c),(a,c,d))]
def lee(n):
    out=[];piv=np.zeros(3)
    if '+' in n: return [t for k in n.split('+') for t in lee(k)]
    for L in open(D+n+'.txt'):
        f=L.split()
        if not f or f[0]=='#':continue
        if f[0]=='grupo':piv=np.array(list(map(float,f[2:5])));continue
        if f[0]=='tubo':
            a,b=np.array(list(map(float,f[1:4]))),np.array(list(map(float,f[4:7])));r=float(f[7]);col=f[8];d=b-a;l=np.linalg.norm(d);d=d/l
            u=np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]);u/=np.linalg.norm(u);w=np.cross(d,u);M=np.stack([u*2*r,d*l,w*2*r],1);c=(a+b)/2;T=cil(6)
        else:
            v=list(map(float,f[1:10]));c=np.array(v[:3]);M=rot(*v[6:])@np.diag(v[3:6]);col=f[10];l=int(f[11]) if len(f)>11 else 10
            T={'caja':lambda:CA,'cil':lambda:cil(l),'cono':lambda:cil(l,0.),'esf':lambda:esf(l)}[f[0]]()
        e=col.endswith('!');rgb=np.array([int(col[i:i+2],16) for i in(1,3,5)])/255
        cen=c+piv
        for t in T:
            p=[M@q+cen for q in t];out.append((p,cen,rgb,e))
    return out
def render(n,sal,modo):
    W,H=(1100,500) if modo=='cabina' else (700,500)
    T=lee(n);A=np.array([p for t in T for p in t[0]])
    if modo=='cabina':R=np.eye(3);o=np.zeros(3);fov=62
    else:
        fov=35;c=(A.min(0)+A.max(0))/2;rad=np.linalg.norm(A.max(0)-A.min(0))/2
        yaw,pit=math.radians(float(sys.argv[4]) if len(sys.argv)>4 else 35),math.radians(14)
        f=np.array([-math.sin(yaw)*math.cos(pit),-math.sin(pit),math.cos(yaw)*math.cos(pit)]);r=np.cross([0,1,0],f);r/=np.linalg.norm(r);R=np.stack([r,np.cross(f,r),f]);o=c-f*rad*3.1
    k=H/2/math.tan(math.radians(fov/2));img=np.ones((H,W,3))*np.linspace(0.62,.95,H)[:,None,None]*np.array([.95,.78,.5]);Z=np.full((H,W),1e9)
    sol=np.array([.45,.6,-.5]);sol/=np.linalg.norm(sol)
    for p,cen,rgb,e in T:
        q=[R@(x-o) for x in p];nor=np.cross(p[1]-p[0],p[2]-p[0]);m=np.linalg.norm(nor)
        if m<1e-9 or min(x[2] for x in q)<.05:continue
        nor/=m
        if nor@((p[0]+p[1]+p[2])/3-cen)<0:nor=-nor
        if nor@(p[0]-o)>0:continue
        col=rgb*1.15 if e else rgb*(.45+.2*nor[1]+.6*max(0,nor@sol))
        s=np.array([[W/2+k*x[0]/x[2],H/2-k*x[1]/x[2]] for x in q]);iz=np.array([1/x[2] for x in q])
        x0,y0=np.maximum(np.floor(s.min(0)),0).astype(int);x1,y1=np.minimum(np.ceil(s.max(0)),[W-1,H-1]).astype(int)
        if x0>x1 or y0>y1:continue
        X,Y=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5)
        d=(s[1,1]-s[2,1])*(s[0,0]-s[2,0])+(s[2,0]-s[1,0])*(s[0,1]-s[2,1])
        if abs(d)<1e-9:continue
        a=((s[1,1]-s[2,1])*(X-s[2,0])+(s[2,0]-s[1,0])*(Y-s[2,1]))/d;b=((s[2,1]-s[0,1])*(X-s[2,0])+(s[0,0]-s[2,0])*(Y-s[2,1]))/d;c=1-a-b
        z=1/(a*iz[0]+b*iz[1]+c*iz[2]+1e-12);M=(a>=0)&(b>=0)&(c>=0)&(z<Z[y0:y1+1,x0:x1+1])
        Z[y0:y1+1,x0:x1+1][M]=z[M];img[y0:y1+1,x0:x1+1][M]=col
    Image.fromarray((np.clip(img,0,1)*255).astype('uint8')).save(sal);print(n,len(T),'triangulos')
if __name__=='__main__':render(sys.argv[1],sys.argv[2],sys.argv[3] if len(sys.argv)>3 else 'auto')
