import trimesh,numpy as np,struct
from pathlib import Path
out=Path('../Assets/Resources')
for i,name in enumerate(['izba','old-village-house','historic-timber-log-cabin','small-wooden-house','wooden-house','wooden-fence']):
 m=trimesh.load(name+'.glb').to_geometry()
 tex=m.visual.material.baseColorTexture
 tex.convert('RGB').save(out/f'Dacha{i}.jpg',quality=95)
 v=m.vertices.copy()
 v-=m.bounds.mean(0);v[:,1]+=m.extents[1]/2
 v/=m.extents
 with open(out/f'Dacha{i}.bytes','wb') as f:
  f.write(struct.pack('<ii',len(v),m.faces.size))
  f.write(np.column_stack([v,m.vertex_normals,m.visual.uv]).astype('<f4').tobytes())
  f.write(m.faces[:,::-1].astype('<i4').tobytes())
