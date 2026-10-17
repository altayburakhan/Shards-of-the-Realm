import sys, math; sys.path.insert(0,__import__('os').path.dirname(__file__)); from png import *
out=sys.argv[1]
O=(26,18,32,255); RIM1=(167,173,184,255); RIM2=(95,101,115,255)
W1=(201,130,72,255); W2=(160,96,52,255); W3=(118,66,38,255); B1=(110,64,40,255); B2=(84,48,32,255)
BOSS=(200,206,214,255); STRAP=(60,40,28,255)
def shield(wr, back=False, H=20):
    Wd=int(wr*2)+3; img=[[(0,0,0,0)]*Wd for _ in range(H+2)]
    cx=(Wd-1)/2; cy=H/2+0.5; ry=H/2
    for y in range(H+2):
        for x in range(Wd):
            dx=(x-cx)/max(wr,0.6); dy=(y-cy)/ry; r=math.hypot(dx,dy)
            if r<=1.0:
                if r>0.82: img[y][x]=RIM1 if (dy<0 or dx<0) else RIM2
                elif back: img[y][x]=B1 if (x%3) else B2
                else:
                    plank=int((x-cx+wr)/max(1,wr*2/4))
                    img[y][x]=[W1,W2,W1,W3][plank%4] if x%4 else W3
    if not back and wr>=6:
        for y in range(int(cy)-1,int(cy)+2):
            for x in range(int(cx)-1,int(cx)+2): img[y][x]=BOSS
    if back and wr>=6:
        for x in range(int(cx-wr*0.5),int(cx+wr*0.5)+1): img[int(cy)][x]=STRAP
    # kontur
    filled={(x,y) for y in range(H+2) for x in range(Wd) if img[y][x][3]>0}
    for (x,y) in list(filled):
        for ddx,ddy in ((1,0),(-1,0),(0,1),(0,-1)):
            q=(x+ddx,y+ddy)
            if 0<=q[0]<Wd and 0<=q[1]<H+2 and q not in filled: img[q[1]][q[0]]=O
    return Wd,H+2,img
for name,wr,back in [('south',9,False),('south-west',6.5,False),('west',2.2,False),('north-west',6.5,True),('north',9,True)]:
    w,h,img=shield(wr,back); write_png(f'{out}/shield_{name}.png',w,h,img)
print('ok')
