"""Use measured real AI audio duration, not a guessed length, for all affected scene beats."""
import json,re,math
from pathlib import Path
import argparse
p=argparse.ArgumentParser()
p.add_argument('--credits',type=Path,required=True)
p.add_argument('--film-source',type=Path,required=True)
p.add_argument('--ranch-source',type=Path)
a=p.parse_args()
credits=json.loads(a.credits.read_text())
cs=a.film_source.read_text()
byline={c['line']:c for c in credits['clips']}
def lines(name):
    m=re.search(r'\b'+name+r'\s*=\s*\{([\s\S]*?)\};',cs)
    assert m, name
    return re.findall(r'"([^"\n]+)"',m.group(1))
def times(name):
    m=re.search(r'\b'+name+r'\s*=\s*\{([\s\S]*?)\};',cs)
    assert m,name
    return [float(x.rstrip('f')) for x in re.findall(r'\d+(?:\.\d+)?f?',m.group(1))]
def duration(line):
    c=byline[line]
    assert c['generator']=='AI Voice Generator',line
    return c['duration']
def fit(seq,pad=.48):
    ticks=[0.0]
    for line in seq:
        ticks.append(math.ceil((ticks[-1]+duration(line)+pad)*20)/20)
    return ticks
def fstr(seq):return ','.join(('%0.2f'%x).rstrip('0').rstrip('.')+'f' for x in seq)
def update(name,ticks):
    global cs
    cs,n=re.subn(r'(\b'+name+r'\s*=)\{[\s\S]*?\};',lambda m:m.group(1)+'{'+fstr(ticks)+'};',cs,count=1)
    assert n==1
    print(name,ticks)
update('BombelFilmTimes',fit(lines('BombelFilmLines')))
cinema=times('CinemaFilmTimes')
assert len(cinema)==5
for i,line in enumerate(lines('CinemaFilmLines')):assert cinema[i+1]-cinema[i]>=duration(line)+.25,line
cinema[-1]=max(cinema[-1],math.ceil((cinema[-2]+max(duration(line) for line in lines('CinemaEndingLines'))+.54)*20)/20)
update('CinemaFilmTimes',cinema)
witness=lines('WitnessReels')
assert len(witness)==9
blocks=[fit(witness[i:i+3]) for i in range(0,9,3)]
cs,n=re.subn(r'(\bWitnessFilmTimes\s*=)\{[\s\S]*?\};',lambda m:m.group(1)+'{'+','.join('new[]{'+fstr(t)+'}' for t in blocks)+'};',cs,count=1)
assert n==1
print('WitnessFilmTimes',blocks)
# Other garage beats have existing choreography tied to fixed timing. Only the last
# Piotr line is replaced in this batch: it can lengthen the ending, never shorten it.
garage=lines('GarageFilmLines');ticks=times('GarageFilmTimes')
assert len(ticks)==len(garage)+1
for i,line in enumerate(garage[:-1]):assert ticks[i+1]-ticks[i]>=duration(line)+.25,line
ticks[-1]=max(ticks[-1],math.ceil((ticks[-2]+duration(garage[-1])+.48)*20)/20)
update('GarageFilmTimes',ticks)
a.film_source.write_text(cs)

if a.ranch_source:
    cs=a.ranch_source.read_text()
    update('RanchFilmTimes',fit(lines('RanchLines')))
    a.ranch_source.write_text(cs)
