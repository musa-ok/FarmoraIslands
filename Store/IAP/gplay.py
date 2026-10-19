# A small Google Play Developer API client. The service account key stays outside the project:
# ~/Keys/FarmoraIslands/play-service-account.json (Google Cloud project farmora-play, invited in Play Console > Users and
# permissions with "manage store presence"). Needs google-auth and requests.
import os, json, time
import requests
from google.oauth2 import service_account
from google.auth.transport.requests import Request

PACKAGE = 'com.nexusys.farmland'
BASE = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications/' + PACKAGE
_creds = service_account.Credentials.from_service_account_file(
    os.path.expanduser('~/Keys/FarmoraIslands/play-service-account.json'),
    scopes=['https://www.googleapis.com/auth/androidpublisher'])


def call(method, path, body=None, params=None, ok=(200,)):
    if not _creds.valid: _creds.refresh(Request())
    url = path if path.startswith('http') else BASE + path
    for attempt in range(5):
        r = requests.request(method, url, params=params, json=body, timeout=60,
                             headers={'Authorization': 'Bearer ' + _creds.token})
        if r.status_code == 429 or r.status_code >= 500: time.sleep(2 + attempt * 3); continue
        break
    if r.status_code not in ok:
        raise RuntimeError('%s %s -> %d %s' % (method, path, r.status_code, r.text[:900]))
    return r.json() if r.text else {}
