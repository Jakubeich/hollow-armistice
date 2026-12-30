import numpy as np, pickle, os, sys
from PIL import Image
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
L=np.load(R+'/.cache/label.npy',mmap_mode='r'); s=pickle.load(open(R+'/.cache/map_stage.pkl','rb')); z=np.load(R+'/.cache/map_stage.npz')
reg=z['region_of']; rng=np.random.default_rng(2)
def pic(x0,x1,y0,y1,st,out):
    l=np.array(L[y0:y1:st,x0:x1:st]); rc=rng.integers(90,235,(len(s['regions'])+1,3)); sc=rng.integers(-18,18,(s['N']+1,1))
    im=np.zeros(l.shape+(3,),int); m=l>0; im[m]=(rc[reg[l[m]]]+sc[l[m]]); w=(l<0)&(l>-1000); im[w]=np.stack([(-l[w]*37)%40+20,(-l[w]*53)%50+70,(-l[w]*71)%60+130],1); im[l==-1000]=(20,30,90)
    Image.fromarray(np.clip(im,0,255).astype(np.uint8)).save(out)
pic(0,16384,0,L.shape[0],9,R+'/build/map_world.png'); pic(7000,10200,900,3000,2,R+'/build/map_europe.png')
