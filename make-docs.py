# CMU 200 Control - control software for the R&S CMU 200 radio communication tester
# Copyright (c) 2026 Wim Huyghe
# Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
# SPDX-License-Identifier: MIT
#
# Makes the documentation in the folder "docs" from the help file of the program, so the two always say the same:
#   docs/index.html      the help file with its style, for a web page (GitHub Pages)
#   docs/HELP.md         the chapters, to read directly on GitHub
#   docs/reference/*.md  every box, button and menu, one file for each part of the program
#   docs/img             the pictures of both
# Run after a change of the help:   dotnet build source/Cmu200Control -c Release     and then     python make-docs.py
# (the program itself writes the complete help file: Cmu200Control.exe --help-files folder). Needs Python 3 with Pillow.
import html, os, re, shutil, subprocess, sys, tempfile
from html.parser import HTMLParser
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.abspath(__file__)); DOCS = os.path.join(ROOT, 'docs')
EXE = os.path.join(ROOT, 'source', 'Cmu200Control', 'bin', sys.argv[1] if len(sys.argv) > 1 else 'Release', 'net10.0-windows', 'Cmu200Control.exe')
VOID = {'br', 'img', 'input', 'path', 'meta', 'hr'}

class Node:
    def __init__(self, tag, attrs=()): self.tag, self.a, self.kids = tag, dict(attrs), []
    def all(self, tag): return [n for k in self.kids if isinstance(k, Node) for n in (([k] if k.tag == tag else []) + k.all(tag))]
    def cls(self): return self.a.get('class', '').split()

class Tree(HTMLParser):
    def __init__(self): super().__init__(convert_charrefs=True); self.root = Node('root'); self.stack = [self.root]
    def handle_starttag(self, tag, attrs):
        n = Node(tag, attrs); self.stack[-1].kids.append(n)
        if tag not in VOID: self.stack.append(n)
    def handle_startendtag(self, tag, attrs): self.stack[-1].kids.append(Node(tag, attrs))
    def handle_endtag(self, tag):
        if tag in VOID: return
        while self.stack[-1].tag != tag: self.stack.pop()
        self.stack.pop()
    def handle_data(self, d): self.stack[-1].kids.append(d)

def parse(text): t = Tree(); t.feed(text); return t.root

class Writer:
    """One Markdown file. where: id -> file (relative to docs); here: this file."""
    def __init__(self, here, where): self.here, self.where, self.out = here, where, []; self.up = '../' * here.count('/')
    def link(self, href):
        if href == 'LICENSE.txt': return self.up + '../LICENSE'
        if href == 'THIRD-PARTY-NOTICES.txt': return self.up + '../' + href
        if not href.startswith('#'): return href
        to = self.where.get(href[1:])
        if to is None: raise SystemExit(f'{self.here}: no target for {href}')
        return href if to == self.here else os.path.relpath(to, os.path.dirname(self.here) or '.').replace('\\', '/') + href
    @staticmethod
    def esc(s): return re.sub(r'([\\`*_\[\]|~])', r'\\\1', s).replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')
    def inline(self, n):
        if isinstance(n, str): return self.esc(re.sub(r'\s+', ' ', n))
        inner = ''.join(self.inline(k) for k in n.kids)
        if n.tag in ('svg', 'input', 'path') or n.tag == 'span' and 'ic' in n.cls(): return ''
        if n.tag == 'br': return '<br>'
        if n.tag in ('b', 'strong') or n.tag == 'span' and 'num' in n.cls():
            s = inner.strip()
            return (' ' if inner[:1] == ' ' else '') + f'**{s}**' + (' ' if inner[-1:] == ' ' else '') if s else ''
        if n.tag == 'code': return '`' + ''.join(k for k in n.kids if isinstance(k, str)) + '`'
        if n.tag == 'kbd': return f'<kbd>{inner}</kbd>'
        if n.tag == 'a': return f'[{inner}]({self.link(n.a["href"])})'
        return inner
    def add(self, s): self.out.append(s)
    def head(self, level, n):
        if 'id' in n.a: self.add(f'<a id="{n.a["id"]}"></a>')
        self.add('#' * level + ' ' + ''.join(self.inline(k) for k in n.kids).strip())
    def image(self, n):
        name = NUMBERED.get(n.a['src'], n.a['src']); return f'![{self.esc(n.a.get("alt", ""))}]({self.up}{name})'
    def table(self, n):
        rows = [[k for k in r.kids if isinstance(k, Node)] for r in n.all('tr')]
        if 'parts' in n.cls(): rows = [r[1:] for r in rows]; head = ['Name', 'What it does']
        elif rows[0][0].tag == 'th': head = [self.inline(c).strip() for c in rows[0]]; rows = rows[1:]
        else: head = [' '] * len(rows[0])
        cell = lambda c: re.sub(r'(<br>)+$', '', self.inline(c).strip()) or ' '
        # a list in a cell becomes lines
        for r in rows:
            for c in r:
                for li in c.all('li'): li.kids.append(Node('br'))
        w = len(head); self.add('\n'.join(['| ' + ' | '.join(head) + ' |', '|' + '---|' * w] + ['| ' + ' | '.join([cell(c) for c in r] + [' '] * (w - len(r))) + ' |' for r in rows]))
    def block(self, n, top=2):
        if isinstance(n, str):
            if n.strip(): self.add(self.inline(n).strip())
            return
        t, c = n.tag, n.cls()
        if t in ('h1', 'h2', 'h3', 'h4'): self.head(int(t[1]) + top - 2, n)
        elif t == 'p':
            s = self.inline(n).strip()
            if s and not n.all('input'): self.add(s)
        elif t in ('ul', 'ol'):
            li = [k for k in n.kids if isinstance(k, Node)]
            self.add('\n'.join((f'{i + 1}. ' if t == 'ol' else '- ') + re.sub(r'^\*\*\d+\*\* ', '', self.inline(k).strip()) for i, k in enumerate(li)))
        elif t == 'table': self.table(n)
        elif t == 'div' and ('note' in c or 'warn' in c): self.add(f'> [!{"WARNING" if "warn" in c else "NOTE"}]\n> ' + ''.join(self.inline(k) for k in n.kids).strip().replace('<br>', '<br>\n> '))
        elif t == 'div' and 'two' in c:
            f = n.all('figure'); self.add('\n'.join(['| ' + ' | '.join(self.inline(k.all('figcaption')[0]) for k in f) + ' |', '|' + '---|' * len(f), '| ' + ' | '.join(self.image(k.all('img')[0]) for k in f) + ' |']))
        elif t == 'div' and 'callouts' in c: self.add(self.image(n.all('img')[0]))
        elif t == 'figure': self.add(self.image(n.all('img')[0])); self.add('*' + self.inline(n.all('figcaption')[0]) + '*')
        elif t == 'img': self.add(self.image(n))
        elif t == 'details':
            s = n.all('summary')[0]; s.a['id'] = n.a['id']; self.head(3, s)
            for k in n.kids:
                if k is not s: self.block(k)
        elif t == 'span' and 'mode' in c: pass
        else: raise SystemExit(f'{self.here}: <{t} class="{" ".join(c)}"> is not known')
    def save(self):
        p = os.path.join(DOCS, self.here); os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, 'w', encoding='utf-8', newline='\n') as f: f.write('\n\n'.join(self.out) + '\n')

NOTE = '<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->'
NUMBERED = {}

def number(src, marks):
    """A picture with the red numbers of the help file drawn in it."""
    im = Image.open(os.path.join(DOCS, src)).convert('RGB'); k = 3; big = im.resize((im.width * k, im.height * k), Image.LANCZOS); d = ImageDraw.Draw(big); r = 12 * k
    try: font = ImageFont.truetype('segoeuib.ttf', 13 * k)
    except OSError: font = ImageFont.load_default(13 * k)
    for m in marks:
        x, y = (float(re.search(p + r':([\d.]+)%', m.a['style']).group(1)) / 100 for p in ('left', 'top')); x, y = x * big.width, max(y * big.height, r)
        d.ellipse((x - r, y - r, x + r, y + r), fill='#ef4444', outline='white', width=2 * k); d.text((x, y), m.kids[0], fill='white', font=font, anchor='mm')
    name = src[:-4] + '_numbers.png'; big.resize(im.size, Image.LANCZOS).save(os.path.join(DOCS, name), optimize=True); return name

def main():
    if not os.path.exists(EXE): raise SystemExit(f'Build the program first: {EXE} is not there')
    tmp = tempfile.mkdtemp(); subprocess.run([EXE, '--help-files', tmp], check=True, timeout=60)
    for p in ('img', 'reference'): shutil.rmtree(os.path.join(DOCS, p), ignore_errors=True)
    os.makedirs(DOCS, exist_ok=True); shutil.copytree(os.path.join(tmp, 'img'), os.path.join(DOCS, 'img')); [shutil.copy(os.path.join(tmp, f), DOCS) for f in ('LICENSE.txt', 'THIRD-PARTY-NOTICES.txt')]; shutil.copy(os.path.join(tmp, 'Help.html'), os.path.join(DOCS, 'index.html'))
    text = open(os.path.join(tmp, 'Help.html'), encoding='utf-8').read(); shutil.rmtree(tmp); body = parse(text[text.index('<main>'):text.index('</main>') + 7]).kids[0].kids
    for b in body:
        if isinstance(b, Node) and 'callouts' in b.cls() and b.all('b'): src = b.all('img')[0].a['src']; NUMBERED[src] = number(src, b.all('b'))
    # which part goes to which file
    where, groups, plain, now = {}, [], [], None
    for b in body:
        if isinstance(b, Node) and b.tag == 'h3' and 'rg' in b.cls(): now = (b, f'reference/{b.a["id"][9:]}.md', []); groups.append(now)
        elif isinstance(b, Node) and b.tag == 'h2': now = None; plain.append(b)
        elif now is None: plain.append(b)
        else: now[2].append(b)
    ids = lambda n: ([n.a['id']] if 'id' in n.a else []) + [i for k in n.kids if isinstance(k, Node) for i in ids(k)]
    for b in plain:
        if isinstance(b, Node): where.update((i, 'HELP.md') for i in ids(b))
    for h, f, l in groups:
        for b in [h] + [x for x in l if isinstance(x, Node)]: where.update((i, f) for i in ids(b))
    w = Writer('HELP.md', where); w.add(NOTE); heads = [b for b in plain if isinstance(b, Node) and b.tag in ('h2', 'h3')]
    for b in plain:
        if isinstance(b, Node) and b.tag == 'h2' and b is heads[0]:
            w.add('## Contents'); w.add('\n'.join(('- ' if h.tag == 'h2' else '  - ') + f'[{w.inline(h).strip()}](#{h.a["id"]})' for h in heads if 'id' in h.a))
        w.block(b)
        if isinstance(b, Node) and b.a.get('id') == 'reference': w.add('\n'.join(f'- [{w.inline(h)}]({f}): ' + str(sum(isinstance(x, Node) and x.tag == 'details' for x in l)) + ' pages' for h, f, l in groups))
    w.save(); pages = 0
    i = Writer('reference/README.md', where); i.add(NOTE); i.add('# Reference: every box, button and menu'); i.add('The same pages as "What\'s this?" in the program (<kbd>Shift</kbd> + <kbd>F1</kbd>, then a click on anything). Each page tells what the part does, gives typical values, and lists its buttons, settings and the items of the right mouse button. The chapters with the examples are in [HELP.md](../HELP.md).')
    for h, f, l in groups:
        d = [x for x in l if isinstance(x, Node) and x.tag == 'details']; pages += len(d); toc = lambda q: ' · '.join(f'[{q.inline(x.all("summary")[0])}]({q.link("#" + x.a["id"])})' for x in d)
        i.add(f'## [{i.inline(h)}]({os.path.basename(f)})'); i.add(toc(i))
        w = Writer(f, where); w.add(NOTE); w.add(f'<a id="{h.a["id"]}"></a>'); w.add(f'# {w.inline(h)}'); w.add('[Reference](README.md) · [Help](../HELP.md)'); w.add(toc(w))
        for x in d: w.block(x)
        w.save()
    i.save(); open(os.path.join(DOCS, '.nojekyll'), 'w').close(); check(); print(f'docs: HELP.md, {len(groups)} files with {pages} pages of the reference, index.html and {len(os.listdir(os.path.join(DOCS, "img")))} pictures')

def check():
    """Every link and picture in the Markdown files must have a target."""
    bad = []; files = [os.path.join(d, f) for d, _, l in os.walk(DOCS) for f in l if f.endswith('.md')] + [p for p in (os.path.join(ROOT, 'README.md'), os.path.join(ROOT, 'source', 'README.md'), os.path.join(ROOT, 'drivers', 'README.md')) if os.path.exists(p)]
    for f in files:
        t = open(f, encoding='utf-8').read()
        for to in re.findall(r'\]\(([^)\s]+)\)', t) + re.findall(r'src="([^"]+)"', t):
            if re.match(r'https?:|\.\./\.\./(releases|issues)', to): continue
            path, _, frag = to.partition('#'); p = os.path.normpath(os.path.join(os.path.dirname(f), path)) if path else f
            if not os.path.exists(p): bad.append(f'{os.path.relpath(f, ROOT)}: {to}'); continue
            if frag and p.endswith('.md'):
                s = open(p, encoding='utf-8').read(); slugs = {re.sub(r'[^\w\- ]', '', re.sub(r'\]\([^)]*\)', '', h).lower()).strip().replace(' ', '-') for h in re.findall(r'^#+ (.+)$', s, re.M)}
                if f'id="{frag}"' not in s and frag not in slugs: bad.append(f'{os.path.relpath(f, ROOT)}: {to}')
    if bad: raise SystemExit('Links without a target:\n' + '\n'.join(sorted(set(bad))))

if __name__ == '__main__': main()
