# Creates the FarmPass subscription in Google Play (product id "farmpass", as Balance.Packs and IapStore.cs ask for):
# one monthly auto-renewing base plan "monthly", the Türkiye price converted by Google to every other region, then the
# base plan is activated. A subscription that exists is left as it is (only the activation is retried).
#   python create_play_sub.py [--dry]
import sys
import gplay
from create_play_iaps import money

PID, PLAN, PRICE = 'farmpass', 'monthly', 249.99


def body_and_version():
    units, frac = ('%.2f' % PRICE).split('.')
    try_price = {'currencyCode': 'TRY', 'units': units, 'nanos': int(frac) * 10000000}
    conv = gplay.call('POST', '/pricing:convertRegionPrices', {'price': try_price})
    regions = [{'regionCode': code, 'price': money(c['price']), 'newSubscriberAvailability': True}
               for code, c in conv['convertedRegionPrices'].items()]
    for r in regions:
        if r['regionCode'] == 'TR': r['price'] = try_price
    other = conv.get('convertedOtherRegionsPrice', {})
    plan = {
        'basePlanId': PLAN,
        'autoRenewingBasePlanType': {
            'billingPeriodDuration': 'P1M', 'gracePeriodDuration': 'P3D', 'legacyCompatible': True,
            'resubscribeState': 'RESUBSCRIBE_STATE_ACTIVE',
            'prorationMode': 'SUBSCRIPTION_PRORATION_MODE_CHARGE_ON_NEXT_BILLING_DATE'},
        'regionalConfigs': regions,
    }
    if other:
        plan['otherRegionsConfig'] = {'usdPrice': money(other['usdPrice']), 'eurPrice': money(other['eurPrice']), 'newSubscriberAvailability': True}
    body = {
        'packageName': gplay.PACKAGE, 'productId': PID,
        'listings': [
            {'languageCode': 'en-US', 'title': 'FarmPass',
             'benefits': ['Every FarmPass reward of each season', 'Emeralds, coins and gold chests'],
             'description': 'The FarmPass track of every season, renewed monthly'},
            {'languageCode': 'tr-TR', 'title': 'FarmPass',
             'benefits': ['Her sezonun bütün FarmPass ödülleri', 'Zümrüt, altın ve altın sandıklar'],
             'description': 'Her sezonun FarmPass ödülleri, her ay yenilenir'},
        ],
        'basePlans': [plan],
    }
    return body, conv['regionVersion']['version'], len(regions)


def main(dry):
    body, version, n = body_and_version()
    if dry: print('%s/%s ₺%s per month, %d regions (regions version %s)' % (PID, PLAN, PRICE, n, version)); return
    try:
        gplay.call('GET', '/subscriptions/' + PID)
        print(PID, 'exists')
    except RuntimeError as e:
        if '404' not in str(e): raise
        gplay.call('POST', '/subscriptions', body, params={'productId': PID, 'regionsVersion.version': version})
        print(PID, 'created,', n, 'regions')
    sub = gplay.call('GET', '/subscriptions/' + PID)
    state = [b.get('state') for b in sub.get('basePlans', []) if b['basePlanId'] == PLAN]
    if state != ['ACTIVE']:
        gplay.call('POST', '/subscriptions/%s/basePlans/%s:activate' % (PID, PLAN), {})
        sub = gplay.call('GET', '/subscriptions/' + PID)
    print(PID, [(b['basePlanId'], b.get('state')) for b in sub.get('basePlans', [])])


if __name__ == '__main__':
    main('--dry' in sys.argv[1:])
