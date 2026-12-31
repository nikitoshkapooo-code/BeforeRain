import numpy as np,trimesh,struct
from pathlib import Path
out=Path('../Assets/Resources')
m=trimesh.load('Mother.glb').to_geometry()
m.visual.material.baseColorTexture.convert('RGB').save(out/'Mother.jpg',quality=95)
def smooth(a,b,t):
 u=np.clip((t-a)/(b-a),0,1);return u*u*(3-2*u)
def arm(x,y):
 return abs(x) > np.interp(y,[-.19,-.12,.14,.29],[.231,.219,.205,.172]) and y>-.214
mask=np.array([arm(x,y) for x,y,z in m.vertices])
faces=m.faces[~((np.ptp(mask[m.faces].astype(int),axis=1)>0)&(m.triangles_center[:,1]<.29))]
with open(out/'Mother.bytes','wb') as f:
 f.write(struct.pack('<i',len(m.vertices)))
 for (x,y,z),uv in zip(m.vertices,m.visual.uv):
  i=0 if x<0 else 4
  a=smooth(.163,.221,abs(x))*smooth(.64,.47,y)*smooth(-.244,-.145,y)
  if y<.29:a=1.0 if arm(x,y) else 0.0
  if a>.001:
   b=smooth(.31,.18,y)
   ids=(8,i+2,i+3);w=(1-a,a*(1-b),a*b)
  elif y<0:
   a=smooth(.0,-.21,y)*smooth(.0,.046,abs(x));b=smooth(-.37,-.54,y)
   ids=(8,i,i+1);w=(1-a,a*(1-b),a*b)
  else:
   a=smooth(.585,.715,y);ids=(8,9,0);w=(1-a,a,0)
  f.write(struct.pack('<5f3B3f',x,y,z,*uv,*ids,*w))
 f.write(struct.pack('<i',faces.size));f.write(faces.astype('<i4').tobytes());f.write(struct.pack('<i',0))
