"""Pack the local review edition, including both OFL notices. No server required."""
import base64
import json
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[2]
book = root / 'docs/design/wasteland'
out = root / 'Logs/wld/Drywake.html'


def uri(path, mime):
    data = base64.b64encode(path.read_bytes()).decode('ascii')
    return f'data:{mime};base64,{data}'


def embed_font(match):
    path = book / match[1]
    notices.add((path.parent / 'OFL.txt').read_text())
    return 'url(' + uri(path, 'font/ttf') + ')'


if __name__ == '__main__':
    notices = set()
    css = re.sub(r'url\(([^)]+\.ttf)\)', embed_font, (book / 'book.css').read_text())
    images = {p.stem:uri(p,'image/jpeg') for p in sorted((book / 'img').glob('*.jpg'))}
    page = (book / 'index.html').read_text()
    page = page.replace('<link rel="stylesheet" href="book.css">', '<style>'+css+'</style>')
    page = page.replace('<a href="../lookbook/index.html">ship study’s</a>', 'ship study’s')
    page = re.sub(r'<a href="r2/index.html#kits".*?</a>', '', page)
    page = re.sub(r' src="img/([\w-]+).jpg"',r' data-initial="\1"',page)
    scripts = ['const images='+json.dumps(images)+';',
               'document.querySelectorAll("[data-initial]").forEach(i=>i.src=images[i.dataset.initial]);']
    for name in ['fleet.js','book.js','bench.js']:
        tag = f'<script defer src="{name}"></script>'
        assert tag in page
        page = page.replace(tag,'')
        code = (book / name).read_text().replace("'img/' + id + '.jpg'",'images[id]')
        scripts.append(code)
    scripts.append('if (Object.keys(plates).some(k=>!images[k])) throw Error("Missing plate");')
    script = '\n'.join('<script>'+s+'</script>' for s in scripts)
    notice = '\n'.join(sorted(notices))
    out.parent.mkdir(parents=True,exist_ok=True)
    out.write_text(page.replace('</body>',f'<!--\n{notice}\n-->\n{script}\n</body>'))
    if '--portable' not in sys.argv:
        sys.path.insert(0, str(root / 'tools'))
        from review_pages import publish
        publish(out)
    print(out, len(images), 'plates /',len(notices),'font notices /', out.stat().st_size,'bytes')
