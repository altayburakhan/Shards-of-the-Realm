import zlib, struct, sys
def read_png(path):
    d=open(path,'rb').read(); pos=8; chunks=[]; idat=b''
    while pos<len(d):
        n,=struct.unpack('>I',d[pos:pos+4]); t=d[pos+4:pos+8]; c=d[pos+8:pos+8+n]; pos+=12+n
        if t==b'IHDR': w,h,bd,ct,_,_,il=struct.unpack('>IIBBBBB',c)
        elif t==b'IDAT': idat+=c
        elif t==b'PLTE': pal=[tuple(c[i:i+3]) for i in range(0,len(c),3)]
        elif t==b'tRNS': trns=list(c)
    assert bd==8 and il==0, (bd,il,ct)
    bpp={6:4,2:3,3:1,4:2,0:1}[ct]
    raw=zlib.decompress(idat); stride=w*bpp; rows=[]; prev=bytearray(stride); i=0
    for y in range(h):
        f=raw[i]; line=bytearray(raw[i+1:i+1+stride]); i+=1+stride
        for x in range(stride):
            a=line[x-bpp] if x>=bpp else 0; b=prev[x]; c=prev[x-bpp] if x>=bpp else 0
            if f==1: line[x]=(line[x]+a)&255
            elif f==2: line[x]=(line[x]+b)&255
            elif f==3: line[x]=(line[x]+(a+b)//2)&255
            elif f==4:
                p=a+b-c; pa=abs(p-a); pb=abs(p-b); pc=abs(p-c)
                pr=a if pa<=pb and pa<=pc else (b if pb<=pc else c)
                line[x]=(line[x]+pr)&255
        rows.append(line); prev=line
    px=[]
    for line in rows:
        r=[]
        for x in range(w):
            if ct==6: r.append(tuple(line[x*4:x*4+4]))
            elif ct==2: r.append(tuple(line[x*3:x*3+3])+(255,))
            elif ct==3:
                k=line[x]; r.append(pal[k]+((trns[k] if 'trns' in dir() and k<len(trns) else 255),))
        px.append(r)
    return w,h,px
def write_png(path,w,h,px):
    raw=b''.join(b'\x00'+bytes(v for p in row for v in p) for row in px)
    def ch(t,c): return struct.pack('>I',len(c))+t+c+struct.pack('>I',zlib.crc32(t+c)&0xffffffff)
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw))+ch(b'IEND',b''))
