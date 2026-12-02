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
