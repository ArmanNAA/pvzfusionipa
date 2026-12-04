"""Update numbers in the English almanac from the game's own 4.2 Chinese data.

Only numbers are changed. A value is updated only when its stat label maps
confidently between Chinese and English and both values contain the same
count of numbers. Everything else is left exactly as translated.
"""
import json, re, sys, collections
root = sys.argv[1]
def ld(p): return json.load(open(p, encoding='utf-8-sig'))
main = {x['seedType']: x for x in ld(f'{root}/Assets/Resources/LawnStrings.json')['plants']}
p41 = {x['seedType']: x for x in ld(f'{root}/Assets/Resources/Port41Data/LawnStrings_Port41.json')['plants']}
en_path = f'{root}/Assets/StreamingAssets/Localization/English/Almanac/LawnStringsTranslate.json'
raw = open(en_path, encoding='utf-8-sig').read()
en = json.loads(raw)

NUM = re.compile(r'\d+(?:\.\d+)?')
ZP = re.compile(r'(<color=[^>]*>\s*)([^<]+?)(\s*[：:]\s*</color>\s*<color=[^>]*>)([^<]*)(</color>)')
EP = re.compile(r'(<color=[^>]*>\s*)([^<]+?)(\s*:\s*</color>\s*<color=[^>]*>)([^<]*)(</color>)')

def zh_entry(k):
    return p41.get(k) or main.get(k)

def nums(s):
    return NUM.findall(re.sub(r'<[^>]*>', '', s or ''))

def skeleton(v):
    # symbols between numbers, ignoring words/units: "20/1.5秒" and "20/1.5s" -> "#/#"
    v = re.sub(r'<[^>]*>', '', v or '')
    v = NUM.sub('#', v)
    return re.sub(r'[^#/×*+\-^()~%]', '', v)

def compatible(zv_text, ev_text):
    if re.search(r'\d\s*[kK]\b', ev_text) or re.search(r'\d\s*[kK]\b', zv_text):
        return False
    return skeleton(zv_text) == skeleton(ev_text)

def swap_numbers(text, new_nums):
    it = iter(new_nums)
    return NUM.sub(lambda m: next(it), text)

# Plain numeric stats only; free-text notes (Special, Ultimate...) are never touched.
SAFE_LABELS = {'Damage', 'Toughness', 'Sun Output', 'Detection Range', 'Digestion Time', 'Arming Time', 'Range', 'Recharge', 'Cost'}

# 1. learn label map from pairs whose numbers already agree
co = collections.Counter()
for p in en['plants']:
    z = zh_entry(p['seedType'])
    if not z: continue
    zp = [(m.group(2), nums(m.group(4))) for m in ZP.finditer(z.get('info', ''))]
    ep = [(m.group(2), nums(m.group(4))) for m in EP.finditer(p.get('info', ''))]
    for zl, zn in zp:
        for el, enn in ep:
            if zn and zn == enn:
                co[(zl, el)] += 1
best = {}
for (zl, el), c in co.most_common():
    if c >= 3 and zl not in best and el in SAFE_LABELS:
        best[zl] = el
inv = collections.defaultdict(list)
for zl, el in best.items(): inv[el].append(zl)

changed_info = changed_cost = 0
samples = []
for p in en['plants']:
    k = p['seedType']; z = zh_entry(k)
    if not z: continue
    # cost / recharge
    zn, enn = nums(z.get('cost')), nums(p.get('cost'))
    if zn and len(zn) == len(enn) and sorted(zn) != sorted(enn):
        old = p['cost']
        # only touch the visible text, not the color hex codes
        p['cost'] = re.sub(r'>([^<]*)<', lambda m: '>' + swap_numbers(m.group(1), [zn.pop(0) for _ in NUM.findall(m.group(1))]) + '<', '<x>' + old + '<x>')[3:-3]
        changed_cost += 1
        if len(samples) < 6: samples.append((p['name'], 'cost', nums(old), nums(p['cost'])))
    # labelled stats
    zmap = {}
    for m in ZP.finditer(z.get('info', '')):
        zmap.setdefault(m.group(2), (nums(m.group(4)), m.group(4)))
    def fix(m):
        global changed_info
        el, val = m.group(2), m.group(4)
        for zl in inv.get(el, []):
            if zl in zmap:
                (zv, ztext), ev = zmap[zl], nums(val)
                if zv and len(zv) == len(ev) and sorted(zv) != sorted(ev) and compatible(ztext, val):
                    changed_info += 1
                    if len(samples) < 12: samples.append((p['name'], el, ev, zv))
                    return m.group(1) + el + m.group(3) + swap_numbers(val, zv) + m.group(5)
                break
        return m.group(0)
    p['info'] = EP.sub(fix, p.get('info', ''))

json.dump(en, open(en_path, 'w', encoding='utf-8'), ensure_ascii=False, indent=4)
print('label map:', best)
print('cost fields updated:', changed_cost, ' stat values updated:', changed_info)
for s in samples: print('  ', s)
