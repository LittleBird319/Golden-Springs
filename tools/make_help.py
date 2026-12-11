#!/usr/bin/env python3
"""Makes GoldenSprings/Help/help.html from the three text files in HelpSource/.
ALL-CAPS lines are headings. Run it after changing a source file, then commit the result."""
import os, re, sys, html
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from helpcore import *

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
def read(n): return open(os.path.join(root, 'HelpSource', n), encoding='utf-8').read().replace('\r', '')

def is_heading(l):
    return len(l) > 2 and l == l.upper() and re.search('[A-Z]', l) and not l.startswith('VERSION')

def split_caps(text, version_mode=False):
    """Returns (intro text, [(heading, body)])"""
    lines = text.split('\n')
    pat = (lambda l: l.startswith('VERSION ')) if version_mode else is_heading
    intro, secs, cur = [], [], None
    for l in lines:
        if l.strip() and pat(l.strip()) and (not intro or True):
            cur = [l.strip(), []]; secs.append(cur)
        elif cur: cur[1].append(l)
        else: intro.append(l)
    return '\n'.join(intro), [(h, '\n'.join(b)) for h, b in secs]

def title_case(h):
    small = {'and', 'the', 'of', 'a', 'to', 'in'}
    words = h.lower().split(' ')
    return ' '.join(w if (i and w in small) else w[:1].upper() + w[1:] for i, w in enumerate(words))

def part(prefix, text, version_mode=False):
    # the first non-empty line is the file's own title
    tl = text.split('\n')
    while tl and not tl[0].strip(): tl.pop(0)
    text = '\n'.join(tl[1:])
    intro, secs = split_caps(text, version_mode)
    lines = intro.split('\n')
    out = [blocks_to_html('\n'.join(lines))] if '\n'.join(lines).strip() else []
    subs = []
    for h, b in secs:
        t = ('Version ' + h[8:]) if version_mode else title_case(h)
        i = prefix + '-' + slug(t)
        subs.append((i, t))
        out.append('<h3 id="%s">%s</h3>\n%s' % (i, html.escape(t), blocks_to_html(b, keys=not version_mode)))
    return '\n'.join(out), subs

sections = []
body, subs = part('play', read('help.txt'))
sections.append(('how-to-play', 'How to play and keys', body, subs))
body, subs = part('readme', read('readme.txt'))
sections.append(('read-me', 'Read me', body, subs))
body, subs = part('new', read('whatsnew.txt'), True)
sections.append(('whats-new', "What's new", body, subs))

intro = '<p>Golden Springs: From Gold to the Stars is an audio game, played by ear. In a screen reader, press H to move from heading to heading. F1 opens the help menu in the game; F2, F3 and F4 open how to play, the read me and what is new.</p>'
out = page('Golden Springs help', intro, sections)
d = os.path.join(root, 'GoldenSprings', 'Help')
os.makedirs(d, exist_ok=True)
open(os.path.join(d, 'help.html'), 'w', encoding='utf-8').write(out)
print('wrote help.html', len(out), 'bytes')
