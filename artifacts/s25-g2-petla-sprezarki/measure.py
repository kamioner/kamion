import sys
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile
sys.path.insert(0, 'tools/audio')
import sfx_layers as sl

def pcm(x):
    return np.floor(x.astype('f4')*32768).astype('int16')

def render(x):
    x = x * (10**(-6/20)/max(abs(x)))
    y = sl.cab_filter(x, True, 'mech')
    return pcm(x), pcm(y * min(1,10**(-1/20)/max(abs(y))))

def db(x): return 20*np.log10(x)
def rms(x): return db(np.sqrt(np.mean(x*x)))

if __name__ == '__main__':
    for name,p in zip(('ext','cab'),render(sl.compressor_loop(seed=63))):
        x=p/32768
        wavfile.write(Path(__file__).parent/f'{sys.argv[1]}-{name}.wav',sl.FS,np.tile(p,4))
        print(name,len(x),'tail head delta jump DC dBTP RMS',rms(x[-2400:]),rms(x[:2400]),rms(x[:2400])-rms(x[-2400:]),abs(x[0]-x[-1]),x.mean(),db(max(abs(signal.resample_poly(x,4,1)))),rms(x))
