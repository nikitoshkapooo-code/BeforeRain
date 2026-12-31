import trimesh,numpy as np,struct
from pathlib import Path
out=Path('../../Assets/Resources')
for k,name in enumerate(['59fd8','f8e5c','3363d','bff3a']):
 m=trimesh.load(name+'.glb')
 j=0
 for g in m.dump():
  tex=getattr(g.visual.material,'baseColorTexture',None)
  if tex is None:continue
  i=6+k*10+j;j+=1
  tex.convert('RGB').save(out/f'Dacha{i}.jpg',quality=92)
  v=(g.vertices-m.bounds.mean(0))/m.extents;v[:,1]+=.5
  n=np.zeros_like(v)
  for a in range(3):np.add.at(n,g.faces[:,a],g.face_normals)
  n/=np.maximum(1e-8,np.linalg.norm(n,axis=1)[:,None])
  with open(out/f'Dacha{i}.bytes','wb') as f:
   f.write(struct.pack('<ii',len(v),g.faces.size))
   f.write(np.column_stack([v,n,g.visual.uv]).astype('<f4').tobytes())
   f.write(g.faces[:,::-1].astype('<i4').tobytes())
 print(name,j)
