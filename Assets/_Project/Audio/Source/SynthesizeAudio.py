#!/usr/bin/env python3
"""Original ExpeditionDefenders score and SFX. Standard Python; no samples/downloads.
Run from anywhere. Unity imports the source WAV music as streaming Vorbis; source files remain reproducible.
The authored melodies, oscillator instruments, envelopes and filtered noise are reproducible.
"""
from pathlib import Path
from array import array
import math, random, wave, json
ROOT=Path(__file__).resolve().parents[1]
SR=22050
TAU=2*math.pi
stats={}

def blank(seconds):return array('f',[0])*round(seconds*SR)
def freq(midi):return 440*2**((midi-69)/12)
def tone(midi,duration,kind='lute'):
    n=round(duration*SR); hz=freq(midi); out=array('f'); phase=0
    for i in range(n):
        t=i/SR; p=TAU*hz*t
        if kind=='lute':
            env=(1-math.exp(-t*1000))*math.exp(-t*5/duration)
            value=(math.sin(p)+.32*math.sin(2*p)+.15*math.sin(3*p)+.06*math.sin(5*p))*env*.68
        elif kind=='flute':
            env=min(1,t/.07)*min(1,(duration-t)/.12)
            value=(math.sin(p+.015*math.sin(t*TAU*5))+.12*math.sin(2*p)+.035*math.sin(3*p))*env*.75
        elif kind=='strings':
            env=min(1,t/.35)*min(1,(duration-t)/.4)
            value=sum(math.sin(p*k+.004*math.sin(t*TAU*3.2))*(1/k**1.6) for k in range(1,5))*env*.6
        elif kind=='horn':
            env=min(1,t/.08)*min(1,(duration-t)/.14)
            value=(math.sin(p)+.3*math.sin(2*p)+.12*math.sin(3*p))*env*.6
        else:
            env=(1-math.exp(-t*250))*math.exp(-t*5/duration)
            value=(math.sin(p)+.35*math.sin(p*2.76)+.15*math.sin(p*4.08))*env*.6
        out.append(value)
    return out

def mix(dst,src,at,gain=1,wrap=False):
    start=round(at*SR);size=len(dst)
    for i,v in enumerate(src):
        j=start+i
        if wrap:dst[j%size]+=v*gain
        elif 0<=j<size:dst[j]+=v*gain

def write(name,samples,peak=.72):
    high=max(abs(v) for v in samples) or 1;scale=peak/high
    # Short endpoint envelopes suppress transient clicks without erasing attacks.
    pcm=array('h')
    for i,v in enumerate(samples):
        edge=min(1,i/32,(len(samples)-1-i)/32)
        pcm.append(round(max(-1,min(1,v*scale*edge))*32767))
    path=ROOT/name;path.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(path),'wb') as f:f.setnchannels(1);f.setsampwidth(2);f.setframerate(SR);f.writeframes(pcm.tobytes())
    stats[name]={'seconds':len(samples)/SR,'peak':max(abs(x) for x in pcm)/32768,'rms':math.sqrt(sum((x/32768)**2 for x in pcm)/len(pcm)),'endpoint_samples':[pcm[0],pcm[-1]],'bytes':path.stat().st_size}
    return path

def noise(seconds,flavor,seed=0):
    r=random.Random(seed+283);n=round(seconds*SR);out=array('f');low=0;prev=0
    for i in range(n):
        t=i/SR;white=r.uniform(-1,1);low+=.10*(white-low)
        if flavor=='blast':v=(low*3+.5*math.sin(TAU*(65*t+12*(1-math.exp(-t*12)))))*math.exp(-t*7/seconds)
        elif flavor=='bow':v=(white-low)*math.exp(-t*10/seconds)*.7+math.sin(TAU*(400*t+55*(1-math.exp(-t*25))))*math.exp(-t*35)*.3
        elif flavor=='zap':v=(math.sin(TAU*(900*t-260*t*t))*.5+(white-low)*.3)*math.exp(-t*7/seconds)*(1+.35*math.sin(TAU*55*t))
        elif flavor=='stone':v=(low*2+math.sin(TAU*100*t)*.4)*math.exp(-t*10/seconds)
        elif flavor=='death':v=(low*2+math.sin(TAU*(190*t-85*t*t))*.35)*min(1,t*200)*math.exp(-t*7/seconds)
        elif flavor=='wind':v=low*2*math.sin(math.pi*t/seconds)**2
        else:v=(white-low)*math.exp(-t*10/seconds)
        out.append(v)
    return out

def cue(name,notes=(),kind='bell',duration=.6,flavor=None):
    out=blank(duration)
    if flavor:mix(out,noise(duration,flavor,len(name)),0,.65)
    for midi,at,length,gain in notes:mix(out,tone(midi,length,kind),at,gain)
    write(('UI/' if name.startswith('UI') or name in ['SummonAnticipation','UnlockReveal'] else 'SFX/')+name+'.wav',out)

cue('ArcherFire',flavor='bow',duration=.2)
cue('ArcherImpact',[(70,0,.1,.25)],flavor='stone',duration=.18)
cue('CannonFire',[(38,0,.28,.5)],'horn',.48,'blast')
cue('CannonImpact',[(31,0,.55,.7),(43,.02,.25,.2)],'horn',.9,'blast')
cue('FrostFire',[(86,0,.32,.8),(93,.025,.35,.4)],duration=.4,flavor='wind')
cue('FrostImpact',[(98,0,.38,.7),(105,.01,.32,.3),(90,.04,.3,.25)],duration=.48)
cue('ArcaneFire',[(62,0,.4,.7),(69,.035,.4,.4),(74,.07,.35,.3)],duration=.6,flavor='wind')
cue('ArcaneImpact',[(81,0,.3,.7),(88,.03,.27,.35)],duration=.5)
cue('BannerActivate',[(55,0,.5,.6),(62,.1,.55,.5),(67,.2,.6,.4)],'horn',.95)
cue('StormFire',[(76,0,.17,.35)],duration=.25,flavor='zap')
cue('StormImpact',[(98,0,.14,.25)],duration=.22,flavor='zap')
cue('EnemyDeath',duration=.27,flavor='death')
cue('CastleDamage',[(40,0,.4,.6),(47,.02,.3,.2)],'lute',.5,'stone')
cue('BossArrival',[(38,0,.9,.5),(45,.12,.8,.4),(50,.4,.7,.5)],'horn',1.45,'blast')
cue('KingSummon',[(50,0,.3,.6),(57,.19,.5,.7)],'horn',.85)
cue('AlphaBurst',[(57,0,.5,.3)],'flute',.7,'wind')
cue('GolemShield',[(48,0,.45,.5),(60,.015,.6,.5)],duration=.8,flavor='stone')
cue('TitanSummon',[(33,0,.55,.4),(40,.15,.6,.5),(45,.27,.65,.45)],'horn',1.2,'wind')
cue('WaveStart',[(57,0,.25,.6),(64,.16,.45,.6)],'horn',.8)
cue('WaveComplete',[(67,0,.28,.6),(71,.16,.3,.5),(74,.32,.5,.6)],'lute',.95)
cue('Victory',[(62,0,.5,.7),(66,.25,.5,.6),(69,.5,.5,.6),(74,.85,1.2,.7),(62,1.3,.9,.25),(69,1.3,.9,.25)],'horn',2.5)
cue('Defeat',[(57,0,.8,.5),(53,.45,.8,.55),(50,.9,1.2,.6),(38,1.1,1,.3)],'strings',2.5)
cue('Build',[(48,0,.18,.3),(60,.09,.35,.4)],'lute',.5,'stone')
cue('Upgrade',[(67,0,.3,.6),(74,.12,.35,.5),(79,.24,.55,.4)],duration=.9)
cue('Sell',[(79,0,.22,.5),(74,.09,.3,.5),(67,.19,.25,.4)],'lute',.6)
cue('Invalid',[(47,0,.12,.5),(46,.11,.12,.35)],'lute',.3)
cue('InsufficientGold',[(60,0,.13,.5),(55,.12,.18,.5)],'lute',.36)
cue('UIHover',[(86,0,.07,.4)],'lute',.08)
cue('UIClick',[(76,0,.12,.5)],'lute',.14)
cue('UINavigate',[(72,0,.14,.45),(79,.045,.18,.35)],'lute',.27)
cue('UIConfirm',[(74,0,.18,.4),(81,.055,.28,.4)],duration=.4)
cue('UIFail',[(57,0,.15,.5),(53,.12,.19,.35)],'lute',.36)
cue('SummonAnticipation',[(62,0,.6,.4),(69,.13,.55,.4),(74,.26,.5,.4),(81,.39,.4,.35)],duration=.85,flavor='wind')
cue('UnlockReveal',[(74,0,.7,.5),(78,.12,.7,.45),(81,.24,.8,.45),(86,.42,.85,.5)],duration=1.4)

def score(name,bpm,bars,battle):
    beat=60/bpm;length=bars*4*beat;out=blank(length);cache={}
    def note(midi,at,dur,instrument,gain):
        key=(midi,round(dur,4),instrument)
        if key not in cache:cache[key]=tone(midi,dur,instrument)
        mix(out,cache[key],at,gain,True)
    roots=[50,53,55,57,48,55,53,50] if not battle else [40,43,45,47,38,45,43,40]
    melodies=[[0,2,4,2],[4,7,5,4],[2,4,7,9],[7,5,4,2],[0,4,2,-1],[2,5,4,2],[4,2,0,2],[4,2,0,-1]]
    scale=[0,2,3,5,7,9,10,12,14,15]
    for bar in range(bars):
        root=roots[bar%8];start=bar*4*beat;section=(bar//8)%4;voicing=[0,3,7,12] if bar%8 not in [1,4] else [0,4,7,12]
        note(root-12 if not battle else root,start,4.4*beat,'strings',.12 if not battle else .14)
        for tone_index in [1,2]:note(root+voicing[tone_index],start,4.2*beat,'strings',.045)
        for step in range(8):
            offset=voicing[[0,2,1,3,2,1,2,3][step]]
            note(root+offset+(0 if not battle else 12),start+step*.5*beat,1.35*beat,'lute',.11 if not battle else .12)
        if section!=2 or bar%2==0:
            motif=melodies[(bar+(bar//8)%2)%8]
            for step,index in enumerate(motif):
                if index<0:continue
                if (bar//8)%3==2 and step==1:index=min(9,index+1)
                note((62 if not battle else 64)+scale[index],start+step*beat,beat*(1.65 if step==3 else .85),'flute' if section!=3 else 'lute',.105 if not battle else .11)
        if battle:
            if section in [1,3]:
                for step in [0,2]:note(root+12,start+step*beat,1.5*beat,'horn',.055)
            for step in range(4):
                drum=noise(.25,'blast' if step in [0,2] else 'stone',bar%4*4+step)
                mix(out,drum,start+step*beat,.065 if step==0 else .035,True)
            for step in range(8):mix(out,noise(.07,'shaker',step),start+step*.5*beat,.012,True)
        elif bar%2==0:mix(out,noise(.3,'stone',bar),start,.017,True)
    # Circular early reflections: tails wrap into the beginning, making the exact bar loop seamless.
    dry=array('f',out)
    for delay,gain in [(int(SR*.137),.10),(int(SR*.251),.07)]:
        for i,v in enumerate(dry):out[(i+delay)%len(out)]+=v*gain
    # Short boundary crossfade only; no long silent start/end of a looping score.
    edge=int(SR*.008)
    for i in range(edge):
        w=i/edge; a=out[-edge+i]; b=out[i]; common=a*(1-w)+b*w;out[-edge+i]=common;out[i]=common
    write('Music/'+name+'.wav',out,.55)
    print(name,round(length,1),'seconds',flush=True)

score('EmeraldFrontier',85,48,False)
score('MarchOfTheDefenders',106,64,True)
(ROOT/'Source'/'AssetAnalysis.json').write_text(json.dumps(stats,indent=2))
print('Generated',len(stats),'original audio assets.',flush=True)
