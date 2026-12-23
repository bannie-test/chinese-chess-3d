#!/usr/bin/env python3
"""Ảnh chiếu phối cảnh thô của bàn Tam cúc 3D (người ngồi, quạt bài, tay bài nghiêng, lá giữa chiếu, bùa) từ đúng camera
của TamCucController, ở 4:3, 16:9 và 20:9, có vẽ khung thanh trên. Dùng để kiểm vùng nhìn thấy trước khi mở Unity
(nhật ký lỗi #27, #30). Số liệu phải khớp TamCucController / TableFolk.
Chạy: python3 tools/scene_perspective.py  -> docs/scene-check/tamcuc-*.png
"""
import numpy as np, math
from PIL import Image, ImageDraw
L=1.9; Wd=0.48
SeatDir=[np.array(v,float) for v in [(0,0,-1),(1,0,0),(0,0,1),(-1,0,0)]]
FolkDist=[0,4.3,3.9,4.3]
import sys, os
FS=1.7; HF,HH,LEAN,SPREAD,HS=0.52*FS,0.62*FS,15,50,0.62; TD=1.35; TILT=16
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','docs','scene-check')
def rotq_axis(axis,deg):
    a=np.radians(deg); axis=axis/np.linalg.norm(axis); x,y,z=axis; c,s=np.cos(a),np.sin(a); C=1-c
    return np.array([[c+x*x*C,x*y*C-z*s,x*z*C+y*s],[y*x*C+z*s,c+y*y*C,y*z*C-x*s],[z*x*C-y*s,z*y*C+x*s,c+z*z*C]])
def lookrot(fwd,up):  # unity LookRotation -> matrix columns right,up,forward
    f=fwd/np.linalg.norm(fwd); r=np.cross(up,f); r/=np.linalg.norm(r); u=np.cross(f,r)
    return np.column_stack([r,u,f])
polys=[]
def quad(c,R,sx,sz,col):  # card-like rectangle in local xz plane
    pts=[c+R@np.array([a*sx/2,0,b*sz/2]) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    polys.append((pts,col))
def box(c,s,col,R=np.eye(3)):
    c=np.array(c,float); sx,sy,sz=[v/2 for v in s]
    v=[c+R@np.array([a*sx,b*sy,e*sz]) for a in(-1,1) for b in(-1,1) for e in(-1,1)]
    for fc in [(0,1,3,2),(4,5,7,6),(0,1,5,4),(2,3,7,6),(0,2,6,4),(1,3,7,5)]: polys.append(([v[i] for i in fc],col))
def ell(c,s,col,R=np.eye(3),n=10):
    c=np.array(c,float)
    for i in range(n):
        for j in range(n*2):
            def P(ii,jj):
                th=math.pi*ii/n; ph=2*math.pi*jj/(2*n)
                return c+R@np.array([s[0]/2*math.sin(th)*math.cos(ph),s[1]/2*math.cos(th),s[2]/2*math.sin(th)*math.sin(ph)])
            polys.append(([P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1)],col))
box((0,-0.2,3),(40,0.02,30),(96,74,56))
box((0,-0.11,0.2),(11.2,0.02,11.2),(214,190,140))
box((0,2.4,6.9),(24,5.2,0.2),(86,62,44))
# my tray + hand tilted
box((0,-0.06,-3.1),(0.56*8+0.4,0.04,L+0.35),(150,112,72))
t=math.radians(TILT); R=rotq_axis(np.array([1.,0,0]),-TILT)
for i in range(8):
    quad(np.array([(i-3.5)*0.56,0.03+L/2*math.sin(t),-3.1]),R,Wd,L,(248,244,230) if i!=3 else (250,230,200))
# table cards
for i in range(3): quad(np.array([(i-1)*0.52,0.03,-TD]),np.eye(3),Wd,L,(240,236,220))
quad(np.array([TD,0.03,0]),rotq_axis(np.array([0,1.,0]),90),Wd,L,(240,236,220))
# bua
for i in range(5): quad(np.array([-4.9+i*0.52,0.03,-1.9]),np.eye(3),Wd,L,(230,200,120))
looks={1:((58,64,78),(222,214,196)),2:((150,118,86),(52,46,40)),3:((122,90,66),(48,40,36))}
for s in (1,2,3):
    d=SeatDir[s]; seat=d*FolkDist[s]+np.array([0,-0.08,0]); fwd=-d
    Rf=lookrot(fwd,np.array([0,1.,0]))*FS
    shirt,trou=looks[s]
    ell(seat+Rf@np.array([0,0.16,0.12]),(1.25,0.32,0.85),trou,Rf)
    torso=seat+Rf@np.array([0,0.3,-0.05])
    ell(torso+Rf@np.array([0,0.5,0]),(0.78,1.04,0.56),shirt,Rf)
    ell(torso+Rf@np.array([0,1.17,0.02]),(0.48,0.54,0.48),(226,190,156),Rf)
    ell(torso+Rf@np.array([0,1.24,0]),(0.5,0.4,0.48),(40,34,30),Rf)
    # arms
    for side in (1,-1):
        sh=torso+Rf@np.array([0.36*side,0.82,0.02])
        Ra=Rf@rotq_axis(np.array([0,1.,0]),-25*side)@rotq_axis(np.array([1.,0,0]),39)
        ell(sh+Ra@np.array([0,0,0.36]),(0.18,0.18,0.72),shirt,Ra,6)
        ell(sh+Ra@np.array([0,0,0.76]),(0.14,0.14,0.14),(226,190,156),Ra,6)
    piv=d*(FolkDist[s]-HF)+np.array([0,HH-0.08,0])
    lean=math.radians(LEAN); up=np.array([0,1.,0])*math.cos(lean)+d*math.sin(lean)
    base=lookrot(up,d)
    n=8
    for i in range(n):
        a=(i-(n-1)/2)*(SPREAD/(n-1))
        Rc=rotq_axis(d,a)@base
        pos=piv+Rc@np.array([0,0,1])*(L*HS*0.42)-d*(i*0.006)
        quad(pos,Rc,Wd*HS,L*HS,(140,56,46) if i%2==0 else (150,62,50))
    # pile
    side=np.array([-d[2],0,d[0]])
    quad(d*(FolkDist[s]-0.6)-side*1.5+np.array([0,0.05,0]),rotq_axis(np.array([0,1.,0]),math.degrees(math.atan2(d[0],d[2]))),Wd,L,(140,56,46))  # bài đã ăn
def render(W,H,out):
    cam=np.array([0,5.6,-7.0]); tgt=np.array([0,0.85,-0.5])
    f=(tgt-cam);f/=np.linalg.norm(f); r=np.cross([0,1,0],f); r/=np.linalg.norm(r); u=np.cross(f,r)
    vf=2*math.degrees(math.atan(math.tan(math.radians(42))/(W/H))); vf=max(55,min(72,vf)); fy=1/math.tan(math.radians(vf/2))
    img=Image.new('RGB',(W,H),(70,56,46)); dr=ImageDraw.Draw(img); out_p=[]
    for pts,col in polys:
        q=[];zs=[]
        for p in pts:
            dd=np.array(p)-cam; x,y,z=dd@r,dd@u,dd@f
            if z<0.1: break
            q.append((W/2+x/z*fy*H/2,H/2-y/z*fy*H/2)); zs.append(z)
        else: out_p.append((sum(zs)/len(zs),q,col))
    for z,q,col in sorted(out_p,key=lambda t:-t[0]): dr.polygon(q,fill=col)
    dr.rectangle([0,0,W,64*H/720],outline=(255,255,255),width=2)
    img.save(out)
for w,name in [(1200,'4x3'),(1600,'16x9'),(2000,'20x9')]: render(w,900,os.path.join(OUT,'tamcuc-'+name+'.png'))
