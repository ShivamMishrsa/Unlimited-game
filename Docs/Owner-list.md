# What the owner has to check and do

Work from top to bottom. Part A needs only a phone. Do not pay for anything before part A is fine.

## A. Test on a phone (free, about one hour)

Install `Slidventure.apk` over the old one. In the test version all ads are test ads and the shop takes no money.

**Riding**

- [ ] Drag left and right: easy and quick enough?
- [ ] Swipe up to jump, swipe down to duck, tap in the air for a trick: does it work every time?
- [ ] Kite: is it easy to go up, down and left and right?
- [ ] Is the start slow enough, and does the speed grow in a fair way?
- [ ] When you crash, do you see why?

**Worlds: ride through all nine**

- [ ] Snow Mountain, Desert Dunes, Volcano, Rainy Town, Jungle River, Ice Cave, Canyon Cliffs, Sky Islands, Neon City
- [ ] Each one looks good, and obstacles are easy to see
- [ ] Smooth all the time, also on the cheapest phone you can borrow
- [ ] After 20 minutes the phone is not very hot, and the battery is fine

**Sound**

- [ ] Listen with the sound on: music, coins, crash and every danger. Is anything annoying or too loud?
- [ ] Sound and vibration switches in Settings work

**Progress**

- [ ] Riders, skins, upgrades, missions, daily ride and daily gift work
- [ ] Close the game completely and open it again: coins, riders and best score are still there
- [ ] Get a phone call, or switch to another app, during a ride: the game pauses and goes on

**Ads and shop (internet on)**

- [ ] The age question comes at the first start (remove the game first to see it again)
- [ ] After a crash, "watch an ad" gives a second chance
- [ ] Double coins, free power-up and the extra gift give what they promise
- [ ] No full-screen ad in the first 5 runs, and never during a ride
- [ ] Coins page: every pack and Remove Ads work (pretend shop)
- [ ] Remove the game, install it again and choose an age under 13: no real-money shop, no full-screen ads
- [ ] Airplane mode: the game still works

**Friends**

- [ ] 5 to 10 people play without help. Do they start again by themselves? Write down where they get stuck.

## B. Decide

- [ ] The final name. Check it on both stores and for trademarks.
- [ ] The app ID, for example `com.yourstudio.yourgame`. **It can never change after the first upload.**
- [ ] A contact email that everybody may see. Better a new one than your private one.
- [ ] Prices in the shop, in `Docs/Store/google-play.md`
- [ ] The icon, pictures and videos

## C. Google Play

1. [ ] Open a Google Play developer account (US$25, once) and pass the identity check.
2. [ ] Make the GitHub repo private.
3. [ ] Finish `Docs/privacy-policy.md` (email, date, name) and put it on a public web page. A private repo cannot show it.
4. [ ] Make the signing key: right-click `Tools/make_signing_key.ps1`, *Run with PowerShell*. It makes the folder `C:\dev\slidventure-private`. **Copy that folder to a USB stick and write the password on paper. Never send or upload it.**
5. [ ] In Unity: *Slidventure > Build for Google Play*. The `.aab` file goes to `Builds`. It has the real shop, but still test ads.
6. [ ] In the Play Console, make the app and fill in every form with `Docs/Store/google-play.md`.
7. [ ] Add the products from the same file. Add yourself and all testers as **licence testers**, or their purchases cost real money.
8. [ ] Start a closed test with 15 to 20 people (`Docs/Store/testers.md`). At least 12 must stay in for 14 days in a row.
9. [ ] Open an AdMob account. Make the app, one rewarded and one interstitial ad unit, and the consent message for Europe.
10. [ ] Put the four values into `C:\dev\slidventure-private\release.json`: `admobAppId`, `rewardUnit`, `fullUnit`, `policyAddress`. Set `liveAds` to `true` only for the public version. **Never tap your own live ads: AdMob can close the account.**
11. [ ] Fix what testers found, build again, ask Google for production access and publish.

Progress in the test version cannot move to the Google Play version, because the key is different. Remove the test version first.

## D. iPhone (later)

- [ ] A Mac or a cloud Mac, an iPhone to test on, and an Apple developer account (US$99 a year)
- [ ] "iOS Build Support" in Unity Hub. The iPhone version has never been built, so expect some fixing.
- [ ] Texts and answers: `Docs/Store/app-store.md`

## E. Paid ads (only after the game is public)

- [ ] Google Ads account, with a daily limit
- [ ] Small test: `Docs/Store/ad-campaign.md`. The three videos are ready.
- [ ] Spend more only if a player earns more than a player costs

## Still to build, once the accounts are there

- Online leaderboard and cloud save (Google Play Games, later Apple)
- Sending the play numbers to Firebase
- Coin prices after real people have played
