"""Pair the game's Chinese Odyssey modifier texts with the English entries of the same ID in the
4.2 translation pack's travel_buffs.json, and write them as a flat Chinese -> English table the
port's translator can load. No new translation: every English string comes from the pack."""
import json, ast, re, sys
root = sys.argv[1]
L = f'{root}/Assets/StreamingAssets/Localization/English/Strings/'
pack = json.load(open(L + 'travel_buffs.json', encoding='utf-8-sig'))
def section(k):
    v = pack[k]
    return v if isinstance(v, dict) else ast.literal_eval(v)
src = open(f'{root}/Assets/Scripts/Port41_M14/TravelDictionary.cs', encoding='utf-8').read()
def cs_string(s):
    return json.loads('"' + s + '"')
def entries(dict_name, enum, tuple_form=False):
    i = src.index(dict_name + ' = new'); body = src[i:src.index('};', i)]
    if tuple_form:
        pat = r'\{\s*\(\s*' + enum + r'\s*\)\s*(\d+)\s*,\s*\(\s*"((?:[^"\\]|\\.)*)"'
    else:
        pat = r'\{\s*\(\s*' + enum + r'\s*\)\s*(\d+)\s*,\s*"((?:[^"\\]|\\.)*)"\s*\}'
    return [(m.group(1), cs_string(m.group(2))) for m in re.finditer(pat, body)]
out = {"-------Odyssey modifiers (linked by ID from travel_buffs.json)": "-------"}
stats = {}
for dict_name, enum, key, tup in [('advancedBuffsText', 'AdvBuff', 'advancedBuffs', False),
                                  ('ultimateBuffsText', 'UltiBuff', 'ultimateBuffs', False),
                                  ('unlocksText', 'TravelUnlocks', 'unlocks', False),
                                  ('debuffData', 'TravelDebuff', 'debuffs', True)]:
    en = section(key); n = 0
    for idx, zh in entries(dict_name, enum, tup):
        e = en.get(idx)
        if not e or not e.get('desc'): continue
        name, desc = e.get('name', '').strip(), e['desc'].strip()
        lines = [p.strip() for p in desc.split(' | ') if p.strip()]
        body = '\n'.join('◆' + p for p in lines) if '◆' in zh or '◇' in zh else '\n'.join(lines)
        full = (name + ':\n' + body) if name else body
        if zh not in out: out[zh] = full; n += 1
        zh_name = zh.split('：')[0].split(':')[0].strip()
        if name and zh_name and zh_name != zh and '\n' not in zh_name and zh_name not in out:
            out[zh_name] = name
    stats[key] = n
json.dump(out, open(L + 'travel_buffs_strings.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=2)
print(stats, 'total entries', len(out) - 1)
