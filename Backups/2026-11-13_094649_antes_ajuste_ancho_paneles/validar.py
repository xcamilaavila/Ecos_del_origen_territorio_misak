from pathlib import Path
import hashlib,json,re
root=Path.cwd(); out=root/'Temp/AjusteAnchoPaneles'
plan=json.loads((out/'Plan.json').read_text(encoding='utf-8'))
backup=root/plan['backup']; records=json.loads((out/'Montaje.json').read_text(encoding='utf-8'))
scenes={p['scene'] for p in records}; changed=[]; other=[]; transforms=0
for item in json.loads((backup/'Manifest.json').read_text(encoding='utf-8')):
    path=root/item['path']; digest=hashlib.sha256(path.read_bytes()).hexdigest()
    if digest!=item['sha256']:
        (changed if item['path'] in scenes else other).append(item['path'])
for rel in scenes:
    current=(root/rel).read_bytes().decode('utf-8'); original=(backup/'Original'/rel).read_bytes().decode('utf-8')
    for panel in [r for r in records if r['scene']==rel]:
        line='  - component: {fileID: '+panel['effectId']+'}'
        assert current.count(line)==1
        current=re.sub(re.escape(line)+r'\r?\n','',current,count=1)
        pattern=r'^--- !u!114 &'+panel['effectId']+r'\r?\n.*?(?=^--- !u!|\Z)'
        current,n=re.subn(pattern,'',current,count=1,flags=re.M|re.S);assert n==1
    assert current==original, 'Cambios adicionales en '+rel
for p in (root/'Assets/Scenes').rglob('*.unity'):
    rel=p.relative_to(root)
    new=p.read_bytes().decode('utf-8'); old=(backup/'Original'/rel).read_bytes().decode('utf-8')
    pat=r'^--- !u!(?:4|224) &-?\d+[^\n]*\n.*?(?=^--- !u!|\Z)'
    a=re.findall(pat,new,re.M|re.S);b=re.findall(pat,old,re.M|re.S)
    assert a==b,'Transform modificado '+str(rel)
    transforms+=len(a)
assert not other,other
assert set(changed)==scenes
result={'scenes':len(scenes),'images':len(records),'unchangedTransforms':transforms,'unrelatedChanges':other,'changedFiles':changed}
(out/'Integridad.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf-8')
(backup/'Integridad.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf-8')
print(json.dumps(result,indent=2,ensure_ascii=False))
