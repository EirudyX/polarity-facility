"""Export the bundled unindexed, translation-only GLBs to rover runtime meshes."""
from pathlib import Path
from collections import defaultdict
from struct import pack,unpack_from,iter_unpack
import json
library=Path(__file__).resolve().parents[1]
out=library.parents[2]/'Assets/Art/Resources/RoverKit.bytes'
def stream(glb,doc,start,index):
    acc=doc['accessors'][index]
    view=doc['bufferViews'][acc['bufferView']]
    assert acc['type']=='VEC3' and acc['componentType']==5126 and 'byteStride' not in view
    i=start+view.get('byteOffset',0)+acc.get('byteOffset',0)
    return iter_unpack('<fff',glb[i:i+12*acc['count']])
meshes=defaultdict(bytearray)
for model in ('rover','pylon','turbine','lock'):
    data=next(library.glob('*/'+model+'.glb')).read_bytes()
    n=unpack_from('<I',data,12)[0]
    doc=json.loads(data[20:20+n])
    for node in doc['nodes']:
        assert not {'rotation','scale','matrix','children'}.intersection(node)
        part=node['name']
        offset={'turbine':(0,3.65,0),'ram':(0,.39,0)}.get(model,(0,0,0))
        key=model+('.'+part if part in ('Rotor','Head','Jaw1','Jaw-1','Timer') or part.startswith('Sleeve') else '')
        if model=='rover':key='rover.'+part
        origin=[a-b for a,b in zip(node['translation'],offset)]
        for prim in doc['meshes'][node['mesh']]['primitives']:
            assert 'indices' not in prim and prim.get('mode',4)==4
            mat=doc['materials'][prim['material']]
            rgb=[round(255*c**(1/2.2)) for c in mat['pbrMetallicRoughness']['baseColorFactor'][:3]]
            emit=255 if 'emissiveFactor' in mat else 0
            if model=='tile' and emit:rgb=[61,92,111];emit=0
            if model=='rover':emit=0
            arrays=[stream(data,doc,n+28,prim['attributes'][k]) for k in ('POSITION','NORMAL')]
            for v,norm in zip(*arrays,strict=True):
                x,y,z=[a+b for a,b in zip(origin,v)]
                # Reflect Z. Unity front faces are clockwise.
                meshes[key]+=pack('<6f4B',x,y,-z,norm[0],norm[1],-norm[2],*rgb,emit)
with out.open('wb') as f:
    f.write(pack('<I',len(meshes)))
    for key,raw in meshes.items():
        assert len(raw)%84==0
        f.write(pack('B',len(key))+key.encode()+pack('<I',len(raw)//28)+raw)
        print(key,len(raw)//84)

