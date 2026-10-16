# Fills the App Store page texts of version 1.0 from Store/Listing/<lang>.txt (description, keywords, promotional text,
# support URL) for every language, sets the privacy policy link in every language, and attaches a build.
#   python fill_listing.py [build number]
import os, re, sys
import asc

APP = '6823667435'
HERE = os.path.dirname(os.path.abspath(__file__))
PRIVACY = 'https://musa-ok.github.io/farmora-legal/privacy.html'
FILES = {'en-US': 'en', 'tr': 'tr', 'de-DE': 'de', 'es-ES': 'es', 'es-MX': 'es', 'pt-BR': 'pt', 'pt-PT': 'pt'}


def listing(lang):
    t = open(os.path.join(HERE, '..', 'Listing', lang + '.txt'), encoding='utf-8').read()
    return {
        'promotionalText': re.search(r'Promotional Text:\n(.*?)\n', t).group(1).strip(),
        'description': re.search(r'Description:\n(.*?)\n\nKeywords', t, re.S).group(1).strip(),
        'keywords': re.search(r'Keywords:\n(.*?)\n', t).group(1).strip(),
        'supportUrl': re.search(r'Support URL: (\S+)', t).group(1).strip(),
    }


def main(build):
    v = asc.call('GET', '/v1/apps/%s/appStoreVersions' % APP, params={'filter[platform]': 'IOS'})['data'][0]
    for l in asc.get_all('/v1/appStoreVersions/%s/appStoreVersionLocalizations' % v['id']):
        loc = l['attributes']['locale']
        if loc not in FILES: continue
        want = listing(FILES[loc])
        change = {k: val for k, val in want.items() if not l['attributes'].get(k)}
        if change:
            asc.call('PATCH', '/v1/appStoreVersionLocalizations/' + l['id'], {'data': {'type': 'appStoreVersionLocalizations', 'id': l['id'], 'attributes': change}})
        print('text   %-6s %s' % (loc, ', '.join(change) or 'already filled'))
    for info in asc.call('GET', '/v1/apps/%s/appInfos' % APP)['data']:
        for l in asc.get_all('/v1/appInfos/%s/appInfoLocalizations' % info['id']):
            if l['attributes'].get('privacyPolicyUrl'): continue
            asc.call('PATCH', '/v1/appInfoLocalizations/' + l['id'], {'data': {'type': 'appInfoLocalizations', 'id': l['id'], 'attributes': {'privacyPolicyUrl': PRIVACY}}})
            print('privacy %-6s set' % l['attributes']['locale'])
    if build:
        b = asc.call('GET', '/v1/builds', params={'filter[app]': APP, 'filter[version]': build, 'filter[processingState]': 'VALID'})['data']
        if not b: sys.exit('build %s not found or not processed' % build)
        asc.call('PATCH', '/v1/appStoreVersions/%s/relationships/build' % v['id'], {'data': {'type': 'builds', 'id': b[0]['id']}})
        print('build  %s attached to version %s' % (build, v['attributes']['versionString']))


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else None)
