import re

with open('full.patch', 'r', encoding='utf-16') as f:
    lines = f.readlines()

new_patch = []
skip = False
for line in lines:
    if line.startswith('diff --git'):
        skip = False
    
    if line.startswith('@@ -2288,1353'):
        skip = True
        
    if not skip:
        new_patch.append(line)

with open('safe.patch', 'w', encoding='utf-8') as f:
    f.writelines(new_patch)
