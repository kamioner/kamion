from measure import *
x=sl.compressor_loop()
for fraction in range(1,41):
    a,b=render(np.fft.irfft(np.fft.rfft(x)*(np.fft.rfftfreq(len(x),1/sl.FS)>=fraction/2),n=len(x)))
    print(fraction,b.mean()/32768,rms(b/32768))
    if abs(b.mean())>1.5213330586751302e-05*32768: continue
    score=0
    for p,j in [(a,21),(b,20)]:
        y=p.astype(float)
        e=np.cumsum(np.r_[0,np.tile(y,3)**2])
        i=np.arange(len(y))+len(y)
        delta=abs(10*np.log10((e[i+2400]-e[i])/(e[i]-e[i-2400])))
        score=np.maximum(score,delta+100*(abs(y-np.roll(y,1))>j))
    for k in np.argsort(score)[:5]: print(k,score[k])
    break
