import re

with open('full.patch', 'r', encoding='utf-16') as f:
    lines = f.readlines()

new_patch = []
in_app_js = False
skip = False
for line in lines:
    if line.startswith('diff --git'):
        if 'app.js' in line:
            in_app_js = True
        else:
            in_app_js = False
    
    if in_app_js:
        if line.startswith('@@ -2288,1353'):
            skip = True
        if line.startswith('diff --git') and skip:
            skip = False
        
        if not skip:
            new_patch.append(line)

with open('app_safe.patch', 'w', encoding='utf-8') as f:
    f.writelines(new_patch)
