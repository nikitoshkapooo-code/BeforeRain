import numpy as np, trimesh,struct
from pathlib import Path
out=Path('../Assets/Resources')
m=trimesh.load('man-in-winter-jacket.glb').to_geometry()
m.visual.material.baseColorTexture.convert('RGB').save(out/'TrailJacket.jpg',quality=96)
def smooth(a,b,t):
 u=np.clip((t-a)/(b-a),0,1);return u*u*(3-2*u)
def mix(a,b,t):return a+(b-a)*t
def bind(x,y,z):
 s=1 if x>=0 else -1
 x=abs(x); i=4 if s==1 else 0
 arm=smooth(.176,.242,x)*smooth(.665,.46,y)*smooth(-.2,-.08,y)
 if y<.16:arm=1.0 if x>.229 and y>-.229 else 0.0
 if arm>.01:
  a=smooth(.33,.16,y)
  center=np.interp(y,[-.15,.0,.27,.54],[.30,.325,.302,.216])
  depth=np.interp(y,[-.15,.0,.27,.54],[.108,.03,-.034,-.05])
  dy=z-depth
  upper=np.array([s*(.326-(y-.27)*.49+(x-center)*.93),1.074+(y-.27)*.79+.18*dy,-.024+dy*.9-(y-.27)*.14])
  lower=np.array([s*(.326+(x-center)*.86),1.074+(y-.27)*.31+.8*dy,-.024+(.27-y)*.9+dy*.31])
  p=mix(upper,lower,a)
  body=np.array([s*x*.88,.843+y*.82,z*.89-.108])
  return mix(body,p,arm), (8,i+2,i+3),(1-arm,arm*(1-a),arm*a)
 if y>.60:
  neck=smooth(.623,.715,y)
  return (s*x*.88,.843+y*.82,z*.89-.108),(8,9,0),(1-neck,neck,0)
 if y>.045:return (s*x*.88,.843+y*.82,z*.89-.108),(8,0,0),(1,0,0)
 leg=smooth(.045,-.175,y)
 bend=smooth(-.32,-.54,y)
 dz=z+np.interp(y,[-.95,-.72,-.44,-.15],[.06,.07,.045,.0])
 thigh=np.array([s*(x+.07*leg),.825+y*.51+dz*.65,-.155-y*.62+dz*.62])
 calf=np.array([s*(x+.055),.603+(y+.43)*.84-dz*.28,.11+(y+.43)*.36+dz*.88])
 if y<-.73:
  calf=mix(calf,np.array([s*(x+.045),.259+(y+.84)*.94,z+.005]),smooth(-.73,-.84,y))
 return mix(np.array([s*x*.88,.843+y*.82,z*.89-.108]),mix(thigh,calf,bend),leg),(8,i,i+1),(1-leg,leg*(1-bend),leg*bend)
data=[bind(*v) for v in m.vertices]
points=np.array([d[0] for d in data])
tri=m.faces
side=(np.abs(m.vertices[:,0])>.229)&(m.vertices[:,1]>-.229)
tri=tri[~((np.ptp(side[tri].astype(int),axis=1)>0)&(m.triangles_center[:,1]<.16))]
tri=tri[np.max(np.linalg.norm(points[tri]-points[tri[:,[1,2,0]]],axis=2),axis=1)<.20]
mask=np.array([d[1][1] in (2,6) and d[2][2]>.5 for d in data])[tri].sum(1)>=2
with open(out/'TrailRider.bytes','wb') as f:
 f.write(struct.pack('<i',len(data)))
 for (p,ids,w),uv in zip(data,m.visual.uv):f.write(struct.pack('<5f3B3f',*p,*uv,*ids,*w))
 for group in (tri[~mask],tri[mask]):
  f.write(struct.pack('<i',group.size));f.write(group.astype('<i4').tobytes())
print(len(tri),mask.sum())
