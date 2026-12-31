p='Assets/Resources/Enduro.shader'
s=open(p).read().replace('sampler2D _MainTex,_Photo;', 'sampler2D _MainTex,_Photo,_Splatter;')
a=s.index('float grit=');b=s.index('tex*=lerp',a)
s=s[:a]+'''float3 clay=tex2D(_Splatter,i.uv*4).rgb;
float flecks=tex2D(_Splatter,i.uv*10).g;
float stain=smoothstep(.15,.55,(_Grime*.81-height+.27)+.6*(.31-clay.r)+.34*(.31-flecks))*saturate(_Grime*4);
tex=lerp(tex,clay*float3(.64,.53,.44),stain*.84);
''' + s[b:]
open(p,'w').write(s)
p='Assets/Walk.cs'
s=open(p).read().replace('  MudBed.Bind();','  Shader.SetGlobalTexture("_Splatter",Tex("Mud"));\n  MudBed.Bind();')
open(p,'w').write(s)
p='Assets/SoftEarth.cs'
s=open(p).read().replace(' readonly Material ground;', ''' readonly Material ground;
 readonly Texture2D trackMap=new Texture2D(256,256,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
 readonly byte[] pixels=new byte[256*256];
 float tick;
 void Flatten(int x,int y){
  if(Time.time<tick)return;
  tick=Time.time+.085f;
  for(int j=0;j<256;j++)for(int i=0;i<256;i++)
   pixels[j*256+i]=(byte)Clamp(Abs(D(x+2*i-256,y+2*j-256))*5800,0,255);
  trackMap.LoadRawTextureData(pixels);trackMap.Apply();
  Shader.SetGlobalVector("_TrackCenter",new Vector4(x*.05f,y*.05f,0,0));
  Shader.SetGlobalTexture("_TrackMap",trackMap);
 }''').replace('  if(ix==cx','  if(touched.Count>0)Flatten(ix,iz);\n  if(ix==cx')
open(p,'w').write(s)
p='Assets/Resources/Field.shader'
s=open(p).read().replace(' sampler2D _RutTiles;', ' sampler2D _TrackMap;float4 _TrackCenter;\n sampler2D _RutTiles;').replace('  float flex=', '''  float2 lookup=(w.xz-_TrackCenter.xy)/25.6+.501953;
  float flattened=tex2Dlod(_TrackMap,float4(lookup,0,0)).r*saturate(30*(.5-max(abs(lookup.x-.5),abs(lookup.y-.5))));
  w.y-=flattened*(.14+v.uv.y*.73);
  float flex=''')
open(p,'w').write(s)
