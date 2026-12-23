"""Free art from the public FLUX.1-schnell Space (Apache 2.0 model, no key).

    python3 -I Tools/figma_ui/gen_flux.py RAW_DIR [name ...]

Writes RAW_DIR/<name>.png, one at a time; stops at the first refusal (quota), never works around it.
"""
import json, os, subprocess, sys, time, urllib.request

URL = 'https://black-forest-labs-flux-1-schnell.hf.space/gradio_api/call/infer'
TAIL = ('single mobile game icon, glossy 3D toy render, chunky rounded shapes, soft shiny plastic, '
        'studio light from top-left, bright specular highlights, thick dark navy outline, slight 3/4 view, '
        'centered, whole object in frame with wide margin, pure white background, no text, no letters, no numbers')
# name: (subject, seed)
ITEMS = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'flux_items.json')))


def make(name, out):
    subject, seed = ITEMS[name]
    body = json.dumps({'data': [f'{subject}, {TAIL}', seed, False, 1024, 1024, 4]}).encode()
    req = urllib.request.Request(URL, body, {'Content-Type': 'application/json'})
    ev = json.load(urllib.request.urlopen(req, timeout=60))['event_id']
    stream = urllib.request.urlopen(f'{URL}/{ev}', timeout=90).read().decode()
    if 'event: complete' not in stream:
        sys.exit(f'{name}: refused: {stream[:400]}')
    url = json.loads(stream.split('event: complete')[1].split('data: ', 1)[1].split('\n')[0])[0]['url']
    webp = os.path.join(out, name + '.webp')
    with open(webp, 'wb') as f:
        f.write(urllib.request.urlopen(url, timeout=60).read())
    subprocess.run(['sips', '-s', 'format', 'png', webp, '--out', webp[:-5] + '.png'], check=True, capture_output=True)
    os.remove(webp)


if __name__ == '__main__':
    out, names = sys.argv[1], sys.argv[2:] or list(ITEMS)
    for n in names:
        if os.path.exists(os.path.join(out, n + '.png')):
            continue
        t = time.time()
        make(n, out)
        print(n, round(time.time() - t, 1), 's', flush=True)
