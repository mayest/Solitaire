"""Turn the shared Solitaire topics into an offline, indexed Apple Help book."""
import json
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile
from html import escape
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TITLE = 'Solitaire Help'
REVIEW_URL = 'https://apps.apple.com/app/id6851447066?action=write-review'
GAMES = ['freecell', 'klondike', 'spider', 'pyramid', 'tripeaks', 'yukon', 'fortythieves', 'golf']
GROUPS = [
    ('Learn to play', ['start', 'library', 'tutorials', 'strategy']),
    ('Game rules and strategies', GAMES),
    ('Using Solitaire', ['designs', 'statistics', 'shortcuts', 'faq']),
]
KEYS = [
    ('Game Library', '⌘L'), ('Switch games in library order', '⌘1 – ⌘8'),
    ('New Deal', '⌘N'), ('Choose Deal', '⌘D'), ('Restart Deal', '⌘R'),
    ('Undo', '⌘Z'), ('Redo', '⇧⌘Z'), ('Cycle through hints', '⇧⌘H'),
    ('Pause or resume', '⌘P'), ('Statistics', '⌘I'), ('Card Designs', '⇧⌘,'),
    ('Show Me How to Play', '⇧⌘T'), ('Solitaire Help', '⌘?'),
    ('Cancel a selection or exit a tutorial', 'Escape'), ('Quit and save', '⌘Q'),
]
GESTURES = dict(Select='Click', select='click', Double='Double-click', double='double-click')


def render(locale):
    data = json.loads((ROOT / 'Shared/Help/topics.json').read_text())
    topics = {t['id']: t for t in data}
    topics['shortcuts'] = dict(title='Keyboard shortcuts', sections=[])
    if len(topics) != len(data) + 1 or set(topics) != {i for _, ids in GROUPS for i in ids}:
        raise ValueError('Missing, duplicate or unexpected Help topics')

    def link(key):
        return f'<a href="{key}.html">{escape(topics[key]["title"])}</a>'

    def page(key, title, body, summary):
        html = f"""<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="AppleTitle" content="{TITLE}">
<meta name="robots" content="index,anchors"><meta name="description" content="{escape(summary)}">
<title>{escape(title)}</title><link rel="stylesheet" href="help.css"></head>
<body><main>{body}</main></body></html>"""
        (locale / (key + '.html')).write_text(html, encoding='utf-8')

    intro = 'Choose a game to learn its rules, try a numbered deal or find a strategy for your next move.'
    home = f'<h1>{TITLE}</h1><p>{intro}</p>'
    for heading, ids in GROUPS:
        home += f'<h2>{heading}</h2><ul>' + ''.join(f'<li>{link(i)}</li>' for i in ids) + '</ul>'
    page('index', TITLE, home, intro)
    contents = '<a href="index.html">All Help topics</a>'
    for key, topic in topics.items():
        title = topic['title']
        body = contents + '<h1>' + escape(title) + '</h1>'
        if key in GAMES or key == 'tutorials':
            body += '<aside>For a step-by-step walkthrough, return to Solitaire and choose <b>Help → Show Me How to Play</b> (⇧⌘T) for the current game. To choose another game, open <b>Game Library → Show Me How to Play</b>.</aside>'
        if key == 'shortcuts':
            body += '<table>' + ''.join(f'<tr><th scope="row">{a}</th><td>{b}</td></tr>' for a,b in KEYS) + '</table>'
        for n, section in enumerate(topic['sections']):
            text = section['text'].format(**GESTURES)
            body += f'<h2><a name="{key}-{n}"></a>{escape(section["heading"])}</h2><p>{escape(text)}</p>'
            if 'items' in section:
                body += '<ul>' + ''.join(f'<li>{escape(item)}</li>' for item in section['items']) + '</ul>'
        if key == 'start':
            body += f'<p><a href="{REVIEW_URL}">Rate or review Tim’s Royal Solitaire on the Mac App Store</a></p>'
        if key == 'statistics':
            body += '<p>Statistics opens separately. The clock can run while you view it. Switching to Help Viewer takes Solitaire out of the foreground and stops its clock.</p>'
        related = ['tutorials', 'strategy', 'shortcuts'] if key in GAMES else GAMES
        body += '<footer>' + contents + ' · ' + ' · '.join(link(i) for i in related) + '</footer>'
        summary = topic['sections'][0]['text'].format(**GESTURES) if topic['sections'] else title
        page(key, title, body, summary)
    shutil.copyfile(ROOT / 'macOS/scripts/help.css', locale / 'help.css')
    for file in locale.glob('*.html'):
        for target in re.findall(r'href="([^"]+)"', file.read_text()):
            if target != REVIEW_URL and not (locale / target).is_file():
                raise ValueError(f'{file} links to missing {target}')


def build(app):
    info = plistlib.loads((app / 'Info.plist').read_bytes())
    target = app / 'Resources' / info['CFBundleHelpBookFolder']
    with tempfile.TemporaryDirectory() as tmp:
        book = Path(tmp) / 'Contents'
        locale = book / 'Resources/en.lproj'
        locale.mkdir(parents=True)
        render(locale)
        metadata = dict(CFBundleDevelopmentRegion='en', CFBundleIdentifier=info['CFBundleHelpBookName'],
                        CFBundleName=TITLE, CFBundleInfoDictionaryVersion='6.0', CFBundlePackageType='BNDL',
                        CFBundleSignature='hbwr', CFBundleShortVersionString=info['CFBundleShortVersionString'],
                        CFBundleVersion=info['CFBundleVersion'], HPDBookAccessPath='index.html',
                        HPDBookTitle=TITLE, HPDBookType='3', HPDBookIndexPath='search.helpindex',
                        HPDBookCSIndexPath='search.cshelpindex')
        (book / 'Info.plist').write_bytes(plistlib.dumps(metadata))
        (locale / 'InfoPlist.strings').write_text(f'"HPDBookTitle" = "{TITLE}";\n')
        for engine, suffix in [('lsm','helpindex'), ('corespotlight','cshelpindex')]:
            index = locale / ('search.' + suffix)
            subprocess.run(['/usr/bin/hiutil','-I',engine,'-C','-a','-g','-l','en','-f',str(index),str(locale)],check=True)
            if not index.stat().st_size:
                raise ValueError('Help search index is empty')
        if target.exists():
            shutil.rmtree(target)
        shutil.copytree(tmp, target)
        print('Indexed', len(list(locale.glob('*.html'))), 'Solitaire Help pages')


if __name__ == '__main__':
    build(Path(sys.argv[1]).resolve())
