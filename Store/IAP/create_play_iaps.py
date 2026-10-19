# Creates the game's in-app products in Google Play (one-time products API; product id = the pack id, as IapStore.cs
# asks for on Android): English and Turkish names, the Türkiye price from create_iaps.PRODUCTS converted by Google to
# every other region, then the purchase option is activated. Products that exist are updated, not made twice.
#   python create_play_iaps.py [--dry] [only_id ...]
import sys
import gplay
from create_iaps import PRODUCTS

PO = 'default'


def money(m):
    return {'currencyCode': m['currencyCode'], 'units': str(m.get('units', '0')), 'nanos': int(m.get('nanos', 0))}


def build(pid, price, en, tr):
    units, frac = ('%.2f' % price).split('.')
    conv = gplay.call('POST', '/pricing:convertRegionPrices', {'price': {'currencyCode': 'TRY', 'units': units, 'nanos': int(frac) * 10000000}})
    regions = [{'regionCode': code, 'price': money(c['price']), 'availability': 'AVAILABLE'} for code, c in conv['convertedRegionPrices'].items()]
    # Türkiye exactly as written (the conversion may round it)
    for r in regions:
        if r['regionCode'] == 'TR': r['price'] = {'currencyCode': 'TRY', 'units': units, 'nanos': int(frac) * 10000000}
    other = conv.get('convertedOtherRegionsPrice', {})
    body = {
        'packageName': gplay.PACKAGE, 'productId': pid,
        'listings': [{'languageCode': 'en-US', 'title': en[0], 'description': en[1]},
                     {'languageCode': 'tr-TR', 'title': tr[0], 'description': tr[1]}],
        'purchaseOptions': [{
            'purchaseOptionId': PO,
            'buyOption': {'legacyCompatible': True, 'multiQuantityEnabled': False},
            'regionalPricingAndAvailabilityConfigs': regions,
            'newRegionsConfig': {'usdPrice': money(other['usdPrice']), 'eurPrice': money(other['eurPrice']), 'availability': 'AVAILABLE'} if other else None,
        }],
    }
    if body['purchaseOptions'][0]['newRegionsConfig'] is None: del body['purchaseOptions'][0]['newRegionsConfig']
    return body, conv['regionVersion']['version'], len(regions)


def main(dry, only):
    for pid, kind, price, en, tr in PRODUCTS:
        if only and pid not in only: continue
        body, version, n = build(pid, price, en, tr)
        if dry: print('%-14s ₺%-7s %d regions (regions version %s)' % (pid, price, n, version)); continue
        gplay.call('PATCH', '/onetimeproducts/' + pid, body, params={
            'allowMissing': 'true', 'regionsVersion.version': version, 'updateMask': 'listings,purchaseOptions'})
        state = 'created'
        try:
            gplay.call('POST', '/oneTimeProducts/%s/purchaseOptions:batchUpdateStates' % pid, {'requests': [{'activatePurchaseOptionRequest': {
                'packageName': gplay.PACKAGE, 'productId': pid, 'purchaseOptionId': PO}}]})
            state += ', active'
        except Exception as e:
            state += ', NOT active: ' + str(e)[:300]
        print('%-14s ₺%-7s %d regions  %s' % (pid, price, n, state))


if __name__ == '__main__':
    args = sys.argv[1:]
    main('--dry' in args, [a for a in args if not a.startswith('--')])
