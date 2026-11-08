"""Lists GameObject names with world positions (root-level transforms) from a Unity scene YAML file."""
import re, sys
text = open(sys.argv[1]).read() + "\n--- "
objs, transforms = {}, {}
for m in re.finditer(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- )', text, re.M | re.S):
    cls, fid, body = m.groups()
    if cls == '1':
        objs[fid] = re.search(r'm_Name: (.*)', body).group(1)
    elif cls in ('4', '224'):
        go = re.search(r'm_GameObject: \{fileID: (\d+)\}', body).group(1)
        pos = re.search(r'm_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)', body)
        parent = re.search(r'm_Father: \{fileID: (\d+)\}', body).group(1)
        transforms[go] = (float(pos.group(1)), float(pos.group(2)), parent)
pat = re.compile(sys.argv[2]) if len(sys.argv) > 2 else None
for go, (x, y, parent) in sorted(transforms.items(), key=lambda kv: objs.get(kv[0], '')):
    name = objs.get(go, '?')
    if parent != '0' or (pat and not pat.search(name)):
        continue
    print(f"{name:45s} ({x:6.2f}, {y:6.2f})")
