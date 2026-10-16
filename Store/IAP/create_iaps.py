# Creates the game's in-app purchases in App Store Connect (product id = bundle id + "." + pack id, as IapStore.cs asks for):
# the product, its English and Turkish names, its price (Türkiye as the base country, the nearest Apple price point to
# the price in Balance.Packs; Apple fills the other countries), every country, and the review screenshot.
# Products that already exist are completed, not made twice.  python create_iaps.py [--dry]
import hashlib, os, sys
import requests
import asc

BUNDLE = 'com.nexvory.farmora'
SHOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'review_store.png')
NOTE = 'Sold in the in-game Store (pink stall button at the top right, or the "+" next to the emerald / coin counter). Offers also open from the pink "Deals" button on the left.'

# pack id, type, TRY price, (English name, English description), (Turkish name, Turkish description)
C, N = 'CONSUMABLE', 'NON_CONSUMABLE'
PRODUCTS = [
    ('starter', N, 99.99, ('Starter Pack', '300 emeralds, coins and a costume'), ('Başlangıç Paketi', '300 zümrüt, altın ve kostüm')),
    ('starter_offer', N, 49.99, ('Starter Pack Offer', 'The starter pack at half price'), ('Başlangıç Paketi Fırsatı', 'Başlangıç paketi yarı fiyatına')),
    ('season', C, 249.99, ('FarmPass', 'Premium rewards for this season'), ('FarmPass', 'Bu sezonun bilet ödülleri')),
    ('noads', N, 349.99, ('No Ads + Offline', 'No ads, and play without internet'), ('Reklamsız + Çevrimdışı', 'Reklam yok, internetsiz de oyna')),
    ('gems1', C, 59.99, ('100 Emeralds', 'A handful of emeralds'), ('100 Zümrüt', 'Bir avuç zümrüt')),
    ('gems2', C, 249.99, ('550 Emeralds', 'A pouch of emeralds'), ('550 Zümrüt', 'Bir kese zümrüt')),
    ('gems3', C, 499.99, ('1200 Emeralds', 'A chest of emeralds'), ('1200 Zümrüt', 'Bir sandık zümrüt')),
    ('gems4', C, 899.99, ('2500 Emeralds', 'A mountain of emeralds'), ('2500 Zümrüt', 'Bir dağ zümrüt')),
    ('coins1', C, 39.99, ('Coin Pouch', 'Coins that grow with your farm'), ('Altın Kesesi', 'Çiftliğinle büyüyen altın')),
    ('coins2', C, 179.99, ('Coin Chest', 'Lots of coins that grow with your farm'), ('Altın Sandığı', 'Çiftliğinle büyüyen bol altın')),
    ('piggy', C, 119.99, ('Piggy Bank', 'Opens the piggy bank and its emeralds'), ('Kumbara', 'Kumbarayı ve içindeki zümrütleri aç')),
    ('unicorn', N, 199.99, ('Unicorn', 'A unicorn pet that follows you'), ('Unicorn', 'Seni takip eden unicorn')),
    ('bundle1', C, 149.99, ('Farmer Pack', 'Emeralds, coins and boosts'), ('Çiftçi Paketi', 'Zümrüt, altın ve güçlendirme')),
    ('bundle2', C, 379.99, ('Harvest Pack', 'More emeralds, coins and boosts'), ('Hasat Paketi', 'Daha çok zümrüt, altın, güçlendirme')),
    ('bundle3', C, 799.99, ('Island Pack', 'The biggest bundle of all'), ('Ada Paketi', 'En büyük paket')),
    ('car', N, 249.99, ('Car', 'A car to drive around your islands'), ('Araba', 'Adalarında gezmek için araba')),
    ('ticket1', C, 19.99, ('1 Lucky Card Ticket', 'One run of the lucky cards'), ('1 Şans Kartı Bileti', 'Şans kartlarında bir tur')),
    ('ticket5', C, 79.99, ('5 Lucky Card Tickets', 'Five runs of the lucky cards'), ('5 Şans Kartı Bileti', 'Şans kartlarında beş tur')),
    ('ticket25', C, 324.99, ('25 Lucky Card Tickets', '25 runs of the lucky cards'), ('25 Şans Kartı Bileti', 'Şans kartlarında 25 tur')),
    ('ticket100', C, 999.99, ('100 Lucky Card Tickets', '100 runs of the lucky cards'), ('100 Şans Kartı Bileti', 'Şans kartlarında 100 tur')),
    ('deal_harvest', C, 94.99, ('Harvest Offer', 'Emeralds, coins, boosts and tickets'), ('Hasat Fırsatı', 'Zümrüt, altın, güçlendirme, bilet')),
    ('ladder2', C, 79.99, ('Harvest Ladder Step 2', 'Step 2 of the harvest ladder'), ('Hasat Merdiveni 2. Basamak', 'Hasat merdiveninin 2. basamağı')),
    ('ladder3', C, 149.99, ('Harvest Ladder Step 3', 'Step 3 of the harvest ladder'), ('Hasat Merdiveni 3. Basamak', 'Hasat merdiveninin 3. basamağı')),
    ('ladder5', C, 149.99, ('Harvest Ladder Step 5', 'Step 5 of the harvest ladder'), ('Hasat Merdiveni 5. Basamak', 'Hasat merdiveninin 5. basamağı')),
    ('ladder6', C, 249.99, ('Harvest Ladder Step 6', 'Step 6 of the harvest ladder'), ('Hasat Merdiveni 6. Basamak', 'Hasat merdiveninin 6. basamağı')),
    ('ladder_all', C, 529.99, ('Whole Harvest Ladder', 'All six steps of the harvest ladder'), ('Tüm Hasat Merdiveni', 'Hasat merdiveninin altı basamağı')),
    ('king', C, 47.99, ('Farm King Draw', 'One draw on the Farm King board'), ('Çiftlik Kralı Çekilişi', 'Çiftlik Kralı tahtasında bir çekiliş')),
    ('one6', C, 94.99, ('1+6 Pack', 'Rewards now and for six days'), ('1+6 Paket', 'Şimdi ve altı gün boyunca ödül')),
    ('endless0', C, 149.99, ('Endless Harvest', 'A paid card of the endless harvest'), ('Sonsuz Hasat', 'Sonsuz hasadın ücretli kartı')),
    ('endless1', C, 144.99, ('Endless Offer', 'A paid card of the endless offer'), ('Sonsuz Teklif', 'Sonsuz teklifin ücretli kartı')),
]


def main(dry):
    for p in PRODUCTS:
        assert len(p[3][0]) <= 30 and len(p[4][0]) <= 30, p[0]
        assert len(p[3][1]) <= 45 and len(p[4][1]) <= 45, p[0]
    app = asc.call('GET', '/v1/apps', params={'filter[bundleId]': BUNDLE})['data'][0]['id']
    existing = {i['attributes']['productId']: i for i in asc.get_all('/v1/apps/%s/inAppPurchasesV2' % app, {'limit': 200})}
    territories = [t['id'] for t in asc.get_all('/v1/territories', {'limit': 200})]
    print('app', app, '| existing', len(existing), '| territories', len(territories))
    if dry:
        for p in PRODUCTS: print(' ', BUNDLE + '.' + p[0], p[1], p[2], p[3][0], '/', p[4][0])
        return
    shot = open(SHOT, 'rb').read()
    for pid, kind, price, en, tr in PRODUCTS:
        product_id = BUNDLE + '.' + pid
        iap = existing.get(product_id)
        if iap is None:
            iap = asc.call('POST', '/v2/inAppPurchases', {'data': {'type': 'inAppPurchases', 'attributes': {
                'name': en[0], 'productId': product_id, 'inAppPurchaseType': kind, 'reviewNote': NOTE, 'familySharable': False},
                'relationships': {'app': {'data': {'type': 'apps', 'id': app}}}}})['data']
        iid = iap['id']
        done = []
        # names
        have = {l['attributes']['locale'] for l in asc.get_all('/v2/inAppPurchases/%s/inAppPurchaseLocalizations' % iid)}
        for locale, (name, desc) in (('en-US', en), ('tr', tr)):
            if locale in have: continue
            asc.call('POST', '/v1/inAppPurchaseLocalizations', {'data': {'type': 'inAppPurchaseLocalizations',
                'attributes': {'locale': locale, 'name': name, 'description': desc},
                'relationships': {'inAppPurchaseV2': {'data': {'type': 'inAppPurchases', 'id': iid}}}}})
            done.append(locale)
        # price: the Apple price point in Türkiye nearest to ours
        sched = asc.call('GET', '/v2/inAppPurchases/%s/iapPriceSchedule' % iid, ok=(200, 404))
        if not sched.get('data'):
            points = asc.get_all('/v2/inAppPurchases/%s/pricePoints' % iid, {'filter[territory]': 'TUR', 'limit': 200})
            best = min(points, key=lambda x: abs(float(x['attributes']['customerPrice']) - price))
            asc.call('POST', '/v1/inAppPurchasePriceSchedules', {
                'data': {'type': 'inAppPurchasePriceSchedules', 'relationships': {
                    'inAppPurchase': {'data': {'type': 'inAppPurchases', 'id': iid}},
                    'baseTerritory': {'data': {'type': 'territories', 'id': 'TUR'}},
                    'manualPrices': {'data': [{'type': 'inAppPurchasePrices', 'id': '${price}'}]}}},
                'included': [{'type': 'inAppPurchasePrices', 'id': '${price}', 'attributes': {'startDate': None},
                    'relationships': {'inAppPurchasePricePoint': {'data': {'type': 'inAppPurchasePricePoints', 'id': best['id']}}}}]})
            done.append('price ₺' + best['attributes']['customerPrice'])
        # every country
        avail = asc.call('GET', '/v2/inAppPurchases/%s/inAppPurchaseAvailability' % iid, ok=(200, 404))
        if not avail.get('data'):
            asc.call('POST', '/v1/inAppPurchaseAvailabilities', {'data': {'type': 'inAppPurchaseAvailabilities',
                'attributes': {'availableInNewTerritories': True},
                'relationships': {'inAppPurchase': {'data': {'type': 'inAppPurchases', 'id': iid}},
                    'availableTerritories': {'data': [{'type': 'territories', 'id': t} for t in territories]}}}})
            done.append('%d countries' % len(territories))
        # review screenshot
        rs = asc.call('GET', '/v2/inAppPurchases/%s/appStoreReviewScreenshot' % iid, ok=(200, 404))
        if not rs.get('data'):
            res = asc.call('POST', '/v1/inAppPurchaseAppStoreReviewScreenshots', {'data': {'type': 'inAppPurchaseAppStoreReviewScreenshots',
                'attributes': {'fileName': 'store.png', 'fileSize': len(shot)},
                'relationships': {'inAppPurchaseV2': {'data': {'type': 'inAppPurchases', 'id': iid}}}}})['data']
            for op in res['attributes']['uploadOperations']:
                part = shot[op['offset']:op['offset'] + op['length']]
                requests.request(op['method'], op['url'], data=part, headers={h['name']: h['value'] for h in op['requestHeaders']}, timeout=120).raise_for_status()
            asc.call('PATCH', '/v1/inAppPurchaseAppStoreReviewScreenshots/' + res['id'], {'data': {'type': 'inAppPurchaseAppStoreReviewScreenshots',
                'id': res['id'], 'attributes': {'uploaded': True, 'sourceFileChecksum': hashlib.md5(shot).hexdigest()}}})
            done.append('screenshot')
        print('%-36s %s' % (product_id, ', '.join(done) or 'already complete'))


if __name__ == '__main__':
    main('--dry' in sys.argv)
