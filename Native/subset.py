import re
p='build/build.ninja'
s=open(p).read()
s=re.sub(r'^build lib/libChronoEngine.a:.*$',lambda m:' '.join(w for w in m[0].split() if not re.search(r'/fea/ChElement(Shell|HexaANCF)',w)),s,flags=re.M)
open('build/soil.ninja','w').write(s)
