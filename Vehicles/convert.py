import trimesh,numpy as np,struct
from pathlib import Path
out=Path('../Assets/Resources')
for model,name,length,width,height,wheel in [
 ('silver-sedan-car','sedan',4.65,1.88,1.47,(-.54,.576)),
 ('black-suv','suv',4.8,1.98,1.86,(-.54,.57)),
 ('blue-hatchback-car','hatch',4.04,1.81,1.49,(-.63,.56)),
 ('1990s-family-sedan','classic',4.48,1.78,1.41,(-.54,.55))]:
 m=trimesh.load(model+'.glb').to_geometry()
 mn,mx=m.bounds
 v=(m.vertices-[(mx[0]+mn[0])/2,mn[1],(mx[2]+mn[2])/2])*np.array([width,height,length])/(mx-mn)
 tex=m.visual.material.baseColorTexture.convert('RGB')
 tex.save(out/(name+'Paint.jpg'),quality=94)
 m.vertices=v
 center=m.triangles_center
 with open(out/(name+'.bytes'),'wb') as f:
  def part(origin,faces,shift=0):
   ids,indices=np.unique(faces.ravel(),return_inverse=True)
   f.write(struct.pack('<3fii',*origin,len(ids),len(indices)))
   points=v[ids]-origin;points[:,0]+=shift
   for a in (points,m.vertex_normals[ids],m.visual.uv[ids]):f.write(a.astype('<f4').tobytes())
   f.write(indices.astype('<i4').tobytes())
  part(np.zeros(3),m.faces)
  for sign in (-1,1):
   for j,w in enumerate(wheel):
    z=w*length/1.9
    radius=.38 if name=='suv' else .30
    low=v[(v[:,1]<.04)&(v[:,0]*sign>0)&(abs(v[:,2]-z)<.33)]
    if len(low):z=(low[:,2].max()+low[:,2].min())*.5
    mask=(center[:,0]*sign>width*.41)&((center[:,1]-radius)**2+(center[:,2]-z)**2<(.83*radius)**2)
    part([0,radius,z],m.faces[mask],sign*.016)
