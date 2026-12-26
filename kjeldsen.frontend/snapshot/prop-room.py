"""Writes content/prop-room.json: a page with every new block on it, made of things that are in the posts.
Run from snapshot/. Only the local copy knows this page; it is not in Umbraco."""
import json, uuid
from pathlib import Path

HERE = Path(__file__).parent
read = lambda n: json.loads((HERE / 'content' / f'{n}.json').read_text(encoding='utf8'))
home, base, headless = read('home'), read('umbraco-packages'), read('blog__headless-not-hovedloest')

def first(items, kind):
    return next(i['content'] for i in items if i['content']['contentType'] == kind)

portrait = first(home['properties']['grid']['items'], 'imageBlock')['properties']
photo = next(v for v in portrait.values() if isinstance(v, list) and v and isinstance(v[0], dict) and v[0].get('url'))
scarf = headless['properties']['seoListImage']

items = []
def add(alias, span=12, **p):
    for k in ('text', 'leftText', 'rightText', 'richText'):
        if k in p and alias != "actBlock": p[k] = {'markup': p[k], 'blocks': []}
    items.append({'rowSpan': 1, 'columnSpan': span, 'areaGridColumns': 12, 'areas': [], 'settings': None,
                  'content': {"contentType": alias, 'id': str(uuid.uuid5(uuid.NAMESPACE_URL, f"{alias}{len(items)}")), 'properties': p}})
h = lambda t, l='h2': add('headerBlock', headerTitle=t, headerLevel=l)
rte = lambda t: add('rteBlock', richText=t)
link = lambda title, path=None, url=None: [{'url': url, 'title': title, 'target': None, 'destinationId': None, 'destinationType': None,
                                            'route': {'path': path, 'startItem': {'id': str(uuid.uuid4()), 'path': 'home'}} if path else None, 'linkType': 'External' if url else 'Content'}]

h('The **prop room**', 'h1')
rte('<p>Every new block, once. The words are borrowed from posts that are already here, so nothing on this page is news.</p>')

add('lineBlock', look='epigraph', text='<p>The art of asking twenty-two models to build the same hotel for houseplants.</p>', who='Line, as an epigraph')

add('actBlock', title='The --Grand Hotel-- opens', text='Act. Opens a section, with a figure on the boards. The number counts itself.', figure='hotel')
rte('<p>Under an act the text runs on as it always did. A post can have acts, ordinary headings or both, and the contents beside it list them all.</p>')
add('castBlock', title='The cast', rows='Vibeke Grønlund | runs the hotel\nTwenty-two models | build the website\nSir Leafalot | a bird of paradise, room 104\nBirthe | a plant, would like to be forgotten\nThe cat | declined', note='Cast. One line each: a name, a bar, a role')
add('figuresBlock', rows='22 | models\n93 | runs\n51 hours | of agent time\n1.24 billion | tokens', note='Figures. The same, with a number first')

add('actBlock', title='Somebody **speaks**', figure='cat')
add('lineBlock', look='spoken', figure='robot', text="<p>I'm now drawing the hotel for the homepage.</p>", who='GPT-6.3 Astra, six minutes in. Line, as spoken')
add('lineBlock', look='letter', text='<p>So, as you know, we are a hotel for houseplants. People go on holiday, the plant comes to us, everyone survives. We have 15 rooms, five caretakers and one cat.</p>', who='Vibeke')
add('asideBlock', tone='direction', text='<p>Aside, as a direction. The cat enters, looks at the letter, and lies down on it.</p>')
add('asideBlock', tone='note', title='A note', text='<p>Aside, as a note. For the thing you would have put in a footnote, if anybody read those.</p>')
add('asideBlock', tone='warning', text="<p>Aside, as a warning. Don't do this at home, or on a site somebody pays you for.</p>")

add('actBlock', title='For those who leave **early**', figure='theatre')
add('programmeBlock', title='The short version', text="<p><strong>Opus 5.6</strong> won the season planner, twice. <strong>GPT-6.3 Astra</strong> won every single vote on looks. And <strong>DeepSeek V4.1 Flash</strong> built a complete hotel for <em>20 cents</em>.</p>")
add('entryBlock', word='Hovedløst', sound='ˈhoːðlœˀst', kind='Danish, adverb', text='<p>Without a head. Also: without thinking, which is how a headless project gets started and why this block exists.</p>')
add('comparisonBlock', leftTitle='With a head', leftFigure='guest', leftText='<p>Umbraco renders the page. One thing to run, one thing to deploy.</p>',
    rightTitle='Without', rightFigure='mannequin', rightText='<p>Umbraco hands over the content and something else renders it. Two things to run, and somebody has to want them.</p>', note='Comparison. Two things on the same boards')

add('actBlock', title='Scissors, **please**', figure='scissors')
for t, f, x in (('Umbraco, headless', 'cutout', 'Cut-out. A figure, a title and a few words, side by side in the grid.'), ('Nuxt in front', 'door', "It deals out its own paper colours, unless you pick one.")):
    add('cutOutBlock', 6, title=t, figure=f, text=f'<p>{x}</p>')
add('ticketBlock', title='Headless, not hovedløst', text='<p>Ticket. If you only read one thing, make it this one.</p>', link=link('Read the post', '/blog/headless-not-hovedloest/'), image=scarf)
add('ticketBlock', title='kjeldsen.dev', text='<p>The same with a figure on the stub, and out of the house.</p>', link=link('Go to GitHub', url='https://github.com/kasparboelkjeldsen/kjeldsen.dev'), figure='chest')
add('portraitBlock', image=photo, who='Kaspar Boel Kjeldsen', labels='Danish\nHead of Umbraco at Kraftvaerk A/S\nUmbraco MVP', text='<p>Portrait. Somebody glued to a lath, with labels.</p>')

page = {**base, 'id': str(uuid.uuid5(uuid.NAMESPACE_URL, 'prop-room')), 'name': 'The prop room', 'route': {**base['route'], 'path': '/prop-room/'}}
page['properties'] = {**base['properties'], 'grid': {'gridColumns': 12, 'items': items}}
for k in list(page['properties']):
    if k == 'seoTitle': page['properties'][k] = 'The prop room'
    if k == 'seoDescription': page['properties'][k] = 'Every new block of the paper theatre, on one page.'
(HERE / 'content' / 'prop-room.json').write_text(json.dumps(page, ensure_ascii=False, indent=2), encoding='utf8', newline='\n')
print(len(items), 'blocks')
