#!/usr/bin/env python3
"""Bundle native player proofs and the approved Blender plates into a local comparison page."""
import argparse
import csv
import json
import pathlib
import shutil
import struct
import subprocess
import sys

root = pathlib.Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
for item in ('stills','cycle','proof','out'):
    parser.add_argument(item,type=pathlib.Path)
parser.add_argument('--tour',type=pathlib.Path)
parser.add_argument('--wardens',type=pathlib.Path)
parser.add_argument('--before',type=pathlib.Path,help='Six matching captures before ambient occlusion')
parser.add_argument('--sand',type=pathlib.Path,help='Six matching captures before the sand pass')
parser.add_argument('--gravel',type=pathlib.Path,help='Six matching captures before the gravel and shadow pass')
parser.add_argument('--sprint',type=pathlib.Path)
parser.add_argument('--turn',type=pathlib.Path)
parser.add_argument('--route',type=pathlib.Path)
parser.add_argument('--freight',type=pathlib.Path)
parser.add_argument('--bowl',type=pathlib.Path)
parser.add_argument('--gorge',type=pathlib.Path)
parser.add_argument('--finds',type=pathlib.Path)
parser.add_argument('--portable',action='store_true',help='Exclude private review controls')
args = parser.parse_args()
out = args.out.resolve()
(out / 'approved').mkdir(parents=True,exist_ok=True)
approved = root / 'docs/design/wasteland/approved'
fonts = root / 'Assets/Game/UI/Theme/Fonts'
for name,dest in [('Michroma','Michroma'),('JetBrainsMono','Mono'),('Inter','Inter')]:
    shutil.copyfile(fonts / name / ('FNT_'+name+'-Regular.ttf'),out / (dest+'.ttf'))
    for license_file in (fonts / name).glob('*OFL*'):
        if license_file.suffix != '.meta':
            shutil.copyfile(license_file,out / (name+'-'+license_file.name))
if int((args.stills/'ink.txt').read_text())<48 or int((args.cycle/'ink.txt').read_text())<360:
    raise ValueError("Missing contour frames")
pairs=[(approved,out/'approved'),(args.stills,out)]
references=((args.before,'before'),(args.sand,'sand'),(args.gravel,'gravel'))
for ref,label in references:
    if ref:
        (out/label).mkdir(exist_ok=True)
        pairs.append((ref,out/label))
for mode in ('enamel','sundown','midnight'):
    for suffix in ('','-chase'):
        file=mode+suffix+'.png'
        for src,dst in pairs:
            with (src/file).open('rb') as f:
                if struct.unpack('>II',f.read(24)[16:]) != (2048,1200):
                    raise ValueError(f'{src/file} is the wrong size')
            shutil.copyfile(src/file,dst/file)
for name in ('start','yard','keel','eject','needle','arch','flight','landing','driver','tunnel','basalt-before','basalt-after'):
    shutil.copyfile(args.proof/(name+'.png'),out/(name+'.png'))
if not (args.proof/'result.txt').read_text().startswith('PASS '):
    raise ValueError('Unsuccessful drive')
for directory,stem in [(args.proof,'frame'),(args.cycle,'park'),(args.cycle,'drive')]:
    images=sorted(directory.glob(stem+'*.png'))
    indices=[int(p.stem[len(stem):]) for p in images]
    if not indices or indices != list(range(indices[0],indices[-1]+1)) or (stem!='frame' and len(indices)!=180):
        raise ValueError('Missing frames in '+stem)
    video=directory/(stem+'.mp4')
    if not video.is_file():
        subprocess.run(['swift',root/'tools/drywake-film.swift',directory,stem],check=True,timeout=155)
    shutil.copyfile(video,out/video.name)
for name in ('ticks.txt','result.txt'):
    shutil.copyfile(args.proof/name,out/name)
html=pathlib.Path(__file__).with_name('drywake-review.html').read_text()
if args.wardens:
    source=args.wardens.resolve()
    subprocess.run(['python3',root/'tools/playtest/check-wardens.py',source],check=True,timeout=45)
    # Require the movie to be at least as recent as the checked frames.
    export=source/'wardens.mp4'
    if not export.exists() or any(p.stat().st_mtime>export.stat().st_mtime for p in source.glob('wardens*.png')):
        if export.exists():
            raise ValueError('Stale wardens.mp4. Preserve the older movie elsewhere and rerun.')
        subprocess.run(['swift',root/'tools/drywake-film.swift',source,'wardens'],check=True,timeout=155)
    for name in ('wardens.tsv','wardens.mp4','wardens0390.png'):
        shutil.copyfile(source/name,out/name)
    shutil.copyfile(source/'result.txt',out/'wardens-result.txt')
    html=html.replace('id="wardens" hidden','id="wardens"').replace('hidden href="#wardens"','href="#wardens"')
else:
    html=html[:html.index('<section id="wardens"')]+html[html.index('<section id="freight"'):]
if args.sand:
    html=html.replace('hidden id="sandLink"','id="sandLink"')
if any(ref for ref,label in references):
    html=html.replace('id="source" hidden','id="source"')
for ref,label in references:
    if ref:
        html=html.replace(f'data-id="{label}" hidden',f'data-id="{label}"')
for source, name, count, poster, log, after in (
        (args.turn, 'turn', 210, 'turn0084.png', 'turn.tsv', 'sprint'),
        (args.sprint, 'sprint', 300, 'sprint0166.png', 'run.tsv', 'ink')):
    if not source:
        html=html[:html.index(f'<section id="{name}"')]+html[html.index(f'<section id="{after}"'):]
        continue
    frames=sorted(source.glob(name+'*.png'))
    if [f.stem for f in frames]!=[f'{name}{i:04d}' for i in range(count)]:
        raise ValueError('Incomplete '+name+' run')
    if not (source/'result.txt').read_text().startswith('PASS '):
        raise ValueError(name+' run failed')
    if not (source/(name+'.mp4')).is_file():
        subprocess.run(['swift',root/'tools/drywake-film.swift',source,name],check=True,timeout=155)
    shutil.copyfile(source/'result.txt',out/(name+'-result.txt'))
    for file in (name+'.mp4',log,poster):
        shutil.copyfile(source/file,out/file)
    html=html.replace(f'id="{name}" hidden',f'id="{name}"')
for label,route in (('route',args.route),('freight',args.freight),('bowl',args.bowl),('gorge',args.gorge)):
    if not route:
        html=html.replace(f'src="{label}.mp4"','').replace(f'poster="{label}-poster.png"','')
        continue
    if not (route/'result.txt').read_text().startswith('PASS '):
        raise ValueError(label+" drive failed")
    with (route/'route.tsv').open() as f:
        rows=list(csv.DictReader(f,delimiter='\t'))
    count=int(rows[-1]['frame'])+1
    frames=sorted(route.glob('route*.png'))
    if count<1 or [f.stem for f in frames]!=[f'route{i:04d}' for i in range(count)]:
        raise ValueError(label+" drive missing frames")
    if not (route/'route.mp4').is_file():
        subprocess.run(['swift',root/'tools/drywake-film.swift',route,'route'],check=True,timeout=260)
    shutil.copyfile(route/'route.mp4',out/(label+'.mp4'))
    shutil.copyfile(route/'route.tsv',out/(label+'.tsv'))
    shutil.copyfile(route/'result.txt',out/(label+'-result.txt'))
    target={'freight':'Pack','bowl':'East','route':'Brine','gorge':'Underpass'}[label]
    poster=next((int(r['frame'])+13 for r in rows if r['stage']==target),count//2)
    shutil.copyfile(frames[min(count-1,poster)],out/(label+'-poster.png'))
    if label=='route':
        markers=[]
        for row in rows:
            # Preserve the return marker in archived native drive traces.
            stage='Switchyard' if row['stage']=='Belfry' else row['stage']
            if stage in ('Deck','Sleepers','Arch','Shelf','Bore','Salt','Bore south','Swap','Viaduct','Brine','Brine south','Freight','Switchyard') and not any(m[0]==stage for m in markers):
                markers.append([stage,int(row['frame'])/30])
        html=html.replace('const stages=[]','const stages='+json.dumps(markers))
    html=html.replace(f'id="{label}" hidden',f'id="{label}"').replace(f'hidden href="#{label}"',f'href="#{label}"')
if args.finds:
    for i in range(1,4):
        filename=f'coat{i}.png'
        shutil.copyfile(args.finds/filename,out/filename)
    for site in ('ferry','hoist','receiver','ford','pier','gorge'):
        for phase in ('day','dusk','night'):
            file=site+'-'+phase+'.png'
            shutil.copyfile(args.finds/file,out/file)
    html=html.replace('id="finds" hidden','id="finds"').replace('hidden href="#finds"','href="#finds"')
else:
    for i in range(1,4):
        html=html.replace(f'src="coat{i}.png"','').replace(f'href="coat{i}.png"','')
if args.tour:
    if not (args.tour/'complete.txt').is_file():raise ValueError("Tour did not finish")
    shutil.copyfile(args.tour/'seats.tsv',out/'seats.tsv')
    for name in ('Keel','Spar','Mantle','Ballast','Kite','Splinter','Needle','Vandal','Undertow','Breakwater','rim','salt','brine','bowl'):
        shutil.copyfile(args.tour/(name+'.png'),out/('tour-'+name+'.png'))
    html=html.replace('id="tour" hidden','id="tour"')
(out/'index.html').write_text(html)
if not args.portable:
    sys.path.insert(0, str(root / 'tools'))
    from review_pages import publish
    publish(out / 'index.html', standalone=False)
print(out/'index.html')
