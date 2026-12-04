BLUE ORBIT - ADS SYSTEM (for the company that will connect the ads account)
===========================================================================

The game already has a full ads system. Right now it shows a "TEST AD" screen
(only in the Unity Editor, and on phones while no keys are set) so you can see
exactly where ads appear. To show real ads, connect a Unity LevelPlay account:

WHERE ADS APPEAR
  1. Full-screen ad (Interstitial): after every N finished story levels,
     when the player presses Next / Retry / Menu on the results screen.
     Not shown before level "noAdsBeforeLevel". Never in online mode.
  2. Rewarded ad: when the level time runs out, the player is asked
     "Watch a short ad to get +30 seconds?" (once per level).
     If they watch the whole ad they get the extra time; otherwise the level ends.
  The game pauses (time and sound) while an ad or the question is on screen.

SETTINGS (no code needed)
  Open  Assets/KitchenRush/Resources/AdsConfig  in the Inspector:
  - adsEnabled, testAdsInEditor, testAdsOnPC, testAdsOnMobileWithoutKeys
  - Android / iOS App Key, Interstitial Ad Unit ID, Rewarded Ad Unit ID
  - interstitialEveryLevels (default 2), noAdsBeforeLevel (default 3)
  - offerContinueWhenTimeIsUp, continueExtraSeconds (default 30)
  - adsInOnlineMode (default off)

CONNECT REAL ADS (LevelPlay)
  1. In the Unity Cloud dashboard (cloud.unity.com) -> LevelPlay:
     add the app (Android package: com.noufalsharqi.blueorbit),
     create one Interstitial ad unit and one Rewarded ad unit.
  2. In Unity: Window > Package Manager > Unity Registry > "Ads Mediation"
     (com.unity.services.levelplay) > Install. Let it resolve Android dependencies.
  3. Project Settings > Player > Android (and iOS) > Other Settings >
     Scripting Define Symbols: add   BLUEORBIT_LEVELPLAY
  4. Put the App Key and the two Ad Unit IDs into AdsConfig.
  5. Build for Android. On a phone the real ads replace the test screen.
     (Use LevelPlay test devices / test mode while testing.)

CODE
  Assets/KitchenRush/Scripts/Ads.cs        - the ads system (test ads + LevelPlay)
  Assets/KitchenRush/Scripts/AdsConfig.cs  - the settings
  Hooks are in OrderManager.cs (End, Retry, Next, GoToMenu, time up).
  Note: Ads.cs uses "using Unity.Services.LevelPlay;" (Ads Mediation 9.x).
  Older 8.x packages use "using com.unity3d.mediation;" - change that line if needed.

TEST AD SCREEN (what you see before real ads are connected)
  - Full-screen ad: timer at the top-left ("Ad ends in Ns"), progress bar, X button at the top-right.
    The X shows a countdown for the first 3 seconds, then closes the ad. The ad closes by itself at the end.
  - Rewarded ad (10 s): X is there from the start. Pressing it before the end asks
    "Skip the ad? You won't get the reward" -> KEEP WATCHING (timer pauses) / SKIP (no reward).
    Watching to the end gives the reward (+30 seconds).
  - Works with mouse, keyboard (Esc = X) and gamepad (Circle/B = X).
  - Editor test keys: F12 = full-screen test ad, Shift+F12 = rewarded test ad.
