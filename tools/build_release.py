#!/usr/bin/env python3
"""Builds the release ZIP of SFRLD-Access.

Usage:
    python tools/build_release.py <BepInEx-folder>

<BepInEx-folder> is an unpacked BepInEx 5.4.23.2 win_x86 package (the folder that
contains winhttp.dll, doorstop_config.ini and BepInEx/core). The result is
dist/SFRLD-Access-<version>.zip. The mod itself is compiled on the player's PC by
mod_install.bat, so no compiler is needed here.
"""
import os
import re
import shutil
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def version():
    texts = open(os.path.join(ROOT, 'src', 'Mod', 'Core', 'Texts.cs'), encoding='utf-8-sig').read()
    return re.search(r'Version = "([^"]+)"', texts).group(1)


def md_to_txt(md):
    """Plain text for screen readers: no markdown symbols, tables as 'key: value' lines."""
    out = []
    for line in md.split('\n'):
        if re.match(r'^\|[-| ]+\|$', line):
            continue
        m = re.match(r'^\|(.*)\|$', line)
        if m:
            cells = [c.strip() for c in m.group(1).split('|') if c.strip()]
            line = '  ' + (cells[0] + ': ' + ' – '.join(cells[1:]) if len(cells) > 1 else cells[0])
        # in the ZIP the readmes are plain text files
        line = line.replace('](README.de.md)', '](LIESMICH.txt)').replace('](README.md)', '](README.txt)')
        line = re.sub(r'\[([^\]]+)\]\(([^)]+)\)', r'\1 (\2)', line)
        line = line.replace('**', '').replace('`', '')
        h = re.match(r'^(#+) (.*)$', line)
        if h:
            t = h.group(2)
            out += ['', t, ('=' if len(h.group(1)) <= 2 else '-') * len(t)]
            continue
        out.append(line)
    return '\n'.join(out).strip() + '\n'


def write_crlf(path, text):
    with open(path, 'w', encoding='utf-8-sig', newline='') as f:
        f.write(text.replace('\r\n', '\n').replace('\n', '\r\n'))


def main():
    if len(sys.argv) != 2:
        print(__doc__)
        return 1
    bep = sys.argv[1]
    ver = version()
    stage = os.path.join(ROOT, 'dist', 'SFRLD-Access-' + ver)
    if os.path.exists(stage):
        shutil.rmtree(stage)
    game = os.path.join(stage, 'GameFolder')
    plug = os.path.join(game, 'BepInEx', 'plugins', 'SkyForceAccess')

    # BepInEx unchanged
    for name in ('winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt'):
        src = os.path.join(bep, name)
        if os.path.exists(src):
            os.makedirs(game, exist_ok=True)
            shutil.copy(src, game)
    shutil.copytree(os.path.join(bep, 'BepInEx', 'core'), os.path.join(game, 'BepInEx', 'core'))

    # Scripts, source, docs
    for name in os.listdir(os.path.join(ROOT, 'GameFolder')):
        shutil.copy(os.path.join(ROOT, 'GameFolder', name), game)
    shutil.copytree(os.path.join(ROOT, 'src'), os.path.join(plug, 'src'))
    readme_en = md_to_txt(open(os.path.join(ROOT, 'README.md'), encoding='utf-8').read())
    readme_de = md_to_txt(open(os.path.join(ROOT, 'README.de.md'), encoding='utf-8').read())
    hist_de = os.path.join(ROOT, 'docs', 'Versionsgeschichte.txt')
    if os.path.exists(hist_de):
        readme_de += '\n' + open(hist_de, encoding='utf-8-sig').read()
    notices = md_to_txt(open(os.path.join(ROOT, 'THIRD_PARTY_NOTICES.md'), encoding='utf-8').read())
    licence = open(os.path.join(ROOT, 'LICENSE'), encoding='utf-8').read()
    for folder in (stage, plug):
        write_crlf(os.path.join(folder, 'README.txt'), readme_en)
        write_crlf(os.path.join(folder, 'LIESMICH.txt'), readme_de)
        write_crlf(os.path.join(folder, 'THIRD_PARTY_NOTICES.txt'), notices)
        write_crlf(os.path.join(folder, 'LICENSE.txt'), licence)

    out = os.path.join(ROOT, 'dist', 'SFRLD-Access-' + ver + '.zip')
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as z:
        for d, _, files in os.walk(stage):
            for f in files:
                p = os.path.join(d, f)
                z.write(p, os.path.relpath(p, os.path.dirname(stage)))
    print(out)
    return 0


if __name__ == '__main__':
    sys.exit(main())
