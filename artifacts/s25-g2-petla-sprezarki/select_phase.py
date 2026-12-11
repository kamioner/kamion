from measure import *
x=sl.compressor_loop()
for cutoff in np.arange(3,20,0.5):
    a,b=render(np.fft.irfft(np.fft.rfft(x)*(np.fft.rfftfreq(len(x),1/sl.FS)>=cutoff),n=len(x)))
    if abs(b.mean()/32768)>1.5213330586751302e-05: continue
    score=0
    for p,j in [(a,21),(b,20)]:
        y=p.astype(float)
        e=np.cumsum(np.r_[0,np.tile(y,3)**2])
        i=np.arange(len(y))+len(y)
        delta=abs(10*np.log10((e[i+2400]-e[i])/(e[i]-e[i-2400])))
        score=np.maximum(score,delta+100*(abs(y-np.roll(y,1))>j))
    for k in np.argsort(score):
        if score[k]>.6: break
        spikes=[]
        for p in (a,b):
            y=np.roll(p,24000-k)[:48000]/32768
            e=signal.sosfiltfilt(signal.butter(4,4000,'hp',fs=48000,output='sos'),y)**2
            env=np.convolve(e,np.ones(240)/240,'same')
            spikes.append(10*np.log10(env[23520:24480].max()/np.median(env)))
        if max(spikes)<6:
            print(cutoff,k,score[k],spikes)
            break
