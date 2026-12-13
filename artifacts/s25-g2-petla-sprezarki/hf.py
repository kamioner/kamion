from measure import *
for path in sorted(Path(__file__).parent.glob('?-*.wav')):
    fs,p=wavfile.read(path)
    assert fs==48000 and len(p)==384000 and np.array_equal(p,np.tile(p[:96000],4))
    x=p[72000:120000]/32768
    hp=signal.butter(4,4000,'hp',fs=fs,output='sos')
    e=signal.sosfiltfilt(hp,x)**2
    env=np.convolve(e,np.ones(240)/240,'same')
    print(path.name,10*np.log10(env[23520:24480].max()/(np.median(env)+1e-20)))
