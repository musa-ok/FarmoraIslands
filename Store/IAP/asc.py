# A small App Store Connect API client. The key stays outside the project: ~/Keys/FarmoraIslands/asc_api.txt holds
# issuer=..., key_id=..., key_file=... (the .p8 downloaded from Users and Access > Integrations). Needs pyjwt, cryptography, requests.
import os, time, json
import jwt, requests

BASE = 'https://api.appstoreconnect.apple.com'


def _config():
    cfg = {}
    for line in open(os.path.expanduser('~/Keys/FarmoraIslands/asc_api.txt')):
        if '=' in line:
            k, v = line.strip().split('=', 1)
            cfg[k] = v
    return cfg


_cfg = _config()
_key = open(_cfg['key_file']).read()
_token, _token_at = None, 0


def _auth():
    global _token, _token_at
    if not _token or time.time() - _token_at > 900:
        now = int(time.time())
        _token = jwt.encode({'iss': _cfg['issuer'], 'iat': now, 'exp': now + 1200, 'aud': 'appstoreconnect-v1'},
                            _key, algorithm='ES256', headers={'kid': _cfg['key_id'], 'typ': 'JWT'})
        _token_at = time.time()
    return {'Authorization': 'Bearer ' + _token, 'Content-Type': 'application/json'}


def call(method, path, body=None, params=None, ok=(200, 201, 204)):
    url = path if path.startswith('http') else BASE + path
    for attempt in range(5):
        r = requests.request(method, url, headers=_auth(), params=params, data=json.dumps(body) if body is not None else None, timeout=60)
        if r.status_code == 429 or r.status_code >= 500:
            time.sleep(2 + attempt * 3)
            continue
        break
    if r.status_code not in ok:
        raise RuntimeError('%s %s -> %d %s' % (method, path, r.status_code, r.text[:800]))
    return r.json() if r.text else {}


def get_all(path, params=None):
    out, url = [], path
    while url:
        d = call('GET', url, params=params)
        out += d.get('data', [])
        url = d.get('links', {}).get('next')
        params = None
    return out
