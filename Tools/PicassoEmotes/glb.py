import json,struct,numpy as np,sys
def load(p):
    b=open(p,'rb').read(); n=struct.unpack_from('<I',b,12)[0]
    j=json.loads(b[20:20+n]); off=20+n; bl=struct.unpack_from('<I',b,off)[0]; bin_=b[off+8:off+8+bl]
    return j,bin_
def acc(j,bin_,i):
    a=j['accessors'][i]; bv=j['bufferViews'][a['bufferView']]
    nc={'SCALAR':1,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
    dt={5126:np.float32,5123:np.uint16,5125:np.uint32}[a['componentType']]
    o=bv.get('byteOffset',0)+a.get('byteOffset',0)
    return np.frombuffer(bin_,dtype=dt,count=a['count']*nc,offset=o).reshape(a['count'],nc)
if __name__=='__main__':
    j,b=load(sys.argv[1])
    print(j.get('asset'),len(j['nodes']),[ (k,len(v)) for k,v in j.items() if isinstance(v,list)])
    for an in j['animations']: print(an.get('name'),len(an['channels']), set(c['target']['path'] for c in an['channels']))
    print([n.get('name') for n in j['nodes']][:120])
    sk=j['skins'][0]; print('joints',len(sk['joints']))
    for i,n in enumerate(j['nodes'][:12]): print(i,n.get('name'),n.get('translation'),n.get('rotation'),n.get('scale'),n.get('children'))
