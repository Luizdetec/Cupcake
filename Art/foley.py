import numpy as np
from scipy import signal
from scipy.io import wavfile
rng=np.random.default_rng(370)
sr=44100
tau=2*np.pi
def init(seconds):
    global t
    t=np.arange(int(sr*seconds))/sr
def noise(low,high):
    s=signal.sosfilt(signal.butter(3,[low,high],btype='bandpass',fs=sr,output='sos'),rng.normal(size=t.size))
    return s/np.std(s)
def env(decay,attack=.002):
    return (1-np.exp(-t/attack))*np.exp(-t/decay)
def sin(f):
    return np.sin(tau*f*t)
def save(name,s,peak=.74,loop=False):
    if not loop: s[-800:]*=np.linspace(1,0,800)
    s*=peak/np.max(abs(s))
    wavfile.write('Assets/Resources/Clips/'+name+'.wav',sr,(s*32766).astype('int16'))
init(1.35)
def metal(freq):
    return sum(sin(freq*f)*env(d)*a for f,d,a in [(1,.21,1),(1.47,.14,.64),(2.085,.13,.37),(3.711,.055,.32),(4.60,.08,.38),(5.125,.095,.14)])
clank=metal(792)*.37+noise(3000,9200)*env(.038)*.64+noise(400,1500)*env(.017)*1.07
save('guard',clank+.21*metal(878))
save('riposte',.83*clank+env(.137)*1.16*np.sin(tau*(58*t+2.43*(1-np.exp(-t*48))))+noise(90,540)*env(.064)*1.39+.47*metal(1240)+.33*metal(931)+.2*noise(3900,7900)*env(.12))
save('plink',.72*metal(1318)+.38*metal(1976)+.44*sin(659)*env(.168),.59)
save('chain',metal(988)+.6*sin(1480)*env(.20,.018)+.63*metal(1318),.6)
save('deck',.30*noise(935,3600)*env(.016)+.65*noise(85,540)*env(.027)+env(.056)*(.62*sin(187)+.4*sin(252)+.38*sin(348))+.12*noise(1700,3400)*env(.085,.046))
save('roll',noise(70,230)*env(.131,.052)+.40*noise(630,1520)*env(.08,.022)+.29*noise(3840,5755)*env(.109,.035))
save('whirl',(.46*noise(115,850)+.22*noise(1550,5120)+.39*np.sin(tau*(240*t-127*t*t)))*(.50*env(.13,.025)+.67*np.exp(-((t-.18)/.061)**2)+np.exp(-((t-.37)/.084)**2)))
init(17)
waves=[]
for n in range(2):
    hiss=noise(580,3900)
    wash=noise(93,720)
    rumble=noise(63,192)
    cycle=(.5+.5*np.sin(t*2.05+.35*n+1.15*sin(.121)))**1.6
    s=.23*rumble+(.21+cycle*.41)*wash+(.06+.21*cycle)*hiss
    for j in range(155):
        start=rng.uniform(0,16)
        i=int(start*sr)
        u=t[:int(.18*sr)]
        s[i:i+u.size]+=.29*np.exp(-u*39)*np.sin(tau*rng.uniform(380,1040)*(u+u*u*3.9))
    for j in [2,2.43,8.5,9.14,9.49,14.26]:
        i=int(sr*(j+n*.00065))
        u=t[:int(.51*sr)]
        call=np.sin(tau*(917*u-688*u*u+188*np.sin(2.8*u))+.18*np.sin(46*u))
        s[i:i+u.size]+=call*np.sin(np.pi*u/.51)**2*.17
    fade=.5+.5*np.cos(np.arange(sr)*np.pi/sr)
    s[:sr]=s[:sr]*(1-fade)+s[-sr:]*fade
    waves.append(s[:-sr])
save('surf',np.stack(waves,axis=1),.53,True)
