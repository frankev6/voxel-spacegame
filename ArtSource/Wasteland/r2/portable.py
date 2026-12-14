"""Create an offline Volume III, including fonts and their licence notices."""
import base64
import json
from pathlib import Path
import re
import sys

from run import root, out
book = out.parent
target = root / 'Logs/wld/Drywake-III.html'


def uri(path,mime):
    raw = path.read_bytes()
    if raw.startswith(b'version https://git-lfs'):
        raise ValueError(f'Missing LFS content for {path}')
    return 'data:' + mime + ';base64,' + base64.b64encode(raw).decode('ascii')


def font(m):
    path=book/m[1]
    notices.add((path.parent/'OFL.txt').read_text())
    return 'url('+uri(path,'font/ttf')+')'


if __name__=='__main__':
    notices=set()
    css=re.sub(r'url\(([^)]+\.ttf)\)',font,(book/'field.css').read_text())
    images={p.stem:uri(p,'image/jpeg') for p in sorted(out.glob('*.jpg'))}
    page=(book/'index.html').read_text()
    page=page.replace('<link rel="stylesheet" href="field.css">','<style>'+css+'</style>')
    page=re.sub('<a class="archive".*?</a>','',page)
    page=re.sub(r' src="img/([\w-]+).jpg"',r' data-initial="\1"',page)
    required=set(re.findall(r'data-initial="([\w-]+)"',page))
    required.update(['fit','leap','base0','base2','storm-bruise','storm-fjord'])
    required.update('tray-'+k for k in ['foundry','trestle','mixed'])
    required.update('pack'+str(mask) for mask in range(16))
    required.update('part-'+str(part) for part in range(15,24))
    required.update(['arch','bore','launch','climb','summit','cut-1','cut-2','yard2','flood2'])
    assert required==images.keys(),required^images.keys()
    scripts=['const images='+json.dumps(images)+';',
             'document.querySelectorAll("[data-initial]").forEach(i=>i.src=images[i.dataset.initial]);']
    for name in ['plans.js','field.js','bench.js']:
        tag=f'<script defer src="{name}"></script>'
        assert tag in page
        page=page.replace(tag,'')
        code=(book/name).read_text().replace("'img/' + id + '.jpg'",'images[id]')
        scripts.append(code)
    script='\n'.join('<script>'+s+'</script>' for s in scripts)
    notice='\n'.join(sorted(notices))
    target.parent.mkdir(parents=True,exist_ok=True)
    target.write_text(page.replace('</body>',f'<!--\n{notice}\n-->\n{script}\n</body>'))
    if '--portable' not in sys.argv:
        sys.path.insert(0, str(root / 'tools'))
        from review_pages import publish
        publish(target)
    print(target, len(images), 'plates /',len(notices),'font notices /', target.stat().st_size,'bytes')
