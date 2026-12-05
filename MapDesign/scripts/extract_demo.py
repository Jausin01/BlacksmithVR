"""Reads the pack Demo_01 scene (read only) and writes a JSON layout for Blender."""
import os,re,sys,json
root,scene,out=sys.argv[1:]
G={}
for d,_,fs in os.walk(root):
    for f in fs:
        if f.endswith('.meta'):
            m=re.search(r'guid: (\w+)',open(os.path.join(d,f),errors='ignore').read())
            if m:G[m[1]]=os.path.join(d,f[:-5])
def mul(a,b):return [[sum(a[i][k]*b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]
I=[[float(i==j) for j in range(4)] for i in range(4)]
def trs(p,q,s):
    x,y,z,w=q
    R=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
    return [[R[i][0]*s[0],R[i][1]*s[1],R[i][2]*s[2],p[i]] for i in range(3)]+[[0,0,0,1]]
def vec(body,key,keys,df):
    m=re.search(key+r': \{(.*?)\}',body)
    if not m:return df
    d=dict(kv.split(': ') for kv in m[1].split(', '))
    return [float(d[k]) for k in keys]
cache={}
def load(path):
    """-> (list of [mesh, matrix], root pos, rot, scale)"""
    if path in cache:return cache[path]
    if path.lower().endswith('.fbx'):
        r=([[os.path.basename(path),I]],[0,0,0],[0,0,0,1],[1,1,1]);cache[path]=r;return r
    parts=re.split(r'^--- !u!(\d+) &(-?\d+)(.*)$',open(path,errors='ignore').read(),flags=re.M)
    B={parts[i+1]:(parts[i],parts[i+3],'stripped' in parts[i+2]) for i in range(1,len(parts),4)}
    T={};PI={};mesh={};off=set()
    ref=lambda b,k:(re.search(k+r': \{fileID: (-?\d+)',b) or [0,'0'])[1]
    for i,(t,b,st) in B.items():
        if t=='1' and 'm_IsActive: 0' in b:off.add(i)
    for i,(t,b,st) in B.items():
        if t=='33':
            m=re.search(r'm_Mesh: \{fileID: -?\d+, guid: (\w+)',b)
            if m and m[1] in G:mesh[ref(b,'m_GameObject')]=os.path.basename(G[m[1]])
        if t in('4','224'):
            if st:T[i]=('inst',ref(b,'m_PrefabInstance'))
            else:T[i]=('t',ref(b,'m_GameObject'),vec(b,'m_LocalPosition','xyz',[0,0,0]),vec(b,'m_LocalRotation','xyzw',[0,0,0,1]),vec(b,'m_LocalScale','xyz',[1,1,1]),ref(b,'m_Father'))
        if t=='1001':PI[i]=b
    W={};inst={}
    def world(tid):
        if tid=='0' or tid not in T:return I,True
        if tid not in W:
            n=T[tid]
            if n[0]=='inst':W[tid]=instance(n[1])[:2]
            else:
                P,a=world(n[5]);W[tid]=(mul(P,trs(n[2],n[3],n[4])),a and n[1] not in off)
        return W[tid]
    def instance(i):
        if i not in inst:
            b=PI.get(i)
            if b is None:return I,True,[]
            P,a=world(ref(b,'m_TransformParent'))
            m=re.search(r'm_SourcePrefab: \{fileID: -?\d+, guid: (\w+)',b)
            src=G.get(m[1]) if m else None
            items,p,q,s=load(src)[0:4] if src and src.lower().endswith(('.prefab','.fbx')) else ([],[0,0,0],[0,0,0,1],[1,1,1])
            p,q,s=list(p),list(q),list(s)
            mods=re.findall(r'target: \{fileID: (-?\d+)[^}]*\}\s*propertyPath: (\S+)\s*value: ([^\n]*)',b)
            rt={t for t,k,v in mods if k.startswith('m_LocalPosition')}
            for t,k,v in mods:
                if k=='m_IsActive' and v=='0':a=False
                if t in rt and '.' in k:
                    base,c=k.split('.');arr={'m_LocalPosition':p,'m_LocalRotation':q,'m_LocalScale':s}.get(base)
                    if arr is not None:arr['xyzw'.index(c)]=float(v)
            inst[i]=(mul(P,trs(p,q,s)),a,items)
        return inst[i]
    res=[];rp,rq,rs=[0,0,0],[0,0,0,1],[1,1,1]
    for tid,n in T.items():
        if n[0]!='t':continue
        isroot=n[5]=='0' and path.endswith('.prefab')
        if isroot:rp,rq,rs=n[2],n[3],n[4]
        if n[1] in mesh:
            M,a=world(tid)
            if isroot:M=I
            if a:res.append([mesh[n[1]],M])
    for i in PI:
        M,a,items=instance(i)
        if path.endswith('.prefab') and ref(PI[i],'m_TransformParent')=='0':
            M=I;src=G.get(re.search(r'm_SourcePrefab: \{fileID: -?\d+, guid: (\w+)',PI[i])[1]);rp,rq,rs=load(src)[1:4]
        if a:res+=[[n,mul(M,m)] for n,m in items]
    lights=[]
    if path.endswith('.unity'):
        for i,(t,b,st) in B.items():
            if t=='108':
                go=ref(b,'m_GameObject')
                for tid,n in T.items():
                    if n[0]=='t' and n[1]==go:
                        M,a=world(tid);lights.append([int(ref0(b,'m_Type')),[M[0][3],M[1][3],M[2][3]],vec(b,'m_Color','rgba',[1,1,1,1])[:3]])
    r=(res,rp,rq,rs,lights) if path.endswith('.unity') else (res,rp,rq,rs)
    cache[path]=r;return r
def ref0(b,k):return re.search(k+r': (-?\d+)',b)[1]
res=load(scene)
json.dump({'items':[[n,[round(v,5) for row in m[:3] for v in row]] for n,m in res[0]],'lights':res[4]},open(out,'w'))
import collections
xs=[m[0][3] for n,m in res[0]];ys=[m[1][3] for n,m in res[0]];zs=[m[2][3] for n,m in res[0]]
print(len(res[0]),'objetos',len(res[4]),'luzes','x',min(xs),max(xs),'y',min(ys),max(ys),'z',min(zs),max(zs))
