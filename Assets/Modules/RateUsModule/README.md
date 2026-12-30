# Rate Us Module

Asks the player for a rating. After a while of play — or, with **Show Mode** on **At Moment From Level**, at a moment
the game reports once the player has reached a level — the game's own window comes up — "Do you like this game? Rate
us please!", **Rate** and **Not now** — and Rate opens the store's review window: Google Play's in-app review, the
rating sheet over the game. With **Show Rate Us UI Offer** off in the config the game's window is skipped and the
store's window opens straight away.

Wired into the game: see [Integration](#integration).

---

## How it works

```
 RateUsConfig ──► RateUsManager (IRateUsService, project context) ◄── IRateUsLevelSource (the game's, the level)
 (show mode,         │ After Play Time: counts the play time of this launch (game time)
  after 180 s,       │ At Moment From Level: TryShowAtMoment() from the game, level ≥ Show From Level
  from level 3,      │
  offer)             │ when it is time and online: IMarketReview.Prepare ──► ready? ──► offer on?  ──► RateUsUI.Open
                     │                                                                 offer off? ──► store's window ─┐
                     │   Rate ──► window closes · online? store's window ─┐                                           │
                     │   Not now ──► window closes                        ▼                                           │
                     │                         store's window = online? IMarketReview.Launch ◄────────────────────────┘
                     │                                          opened without an error? remembered               · Rated
                     ▼
               IMarketReview ──► GooglePlayReview (Google Play In-App Review)
                             └─► NullMarketReview (platforms without a store review)
```

* **When.** By **Show Mode**:
  * **After Play Time** — the play time of this launch reaches **Show After Seconds**. Game time: it stands still while
    an ad holds `Time.timeScale` at zero and while the app is in the background.
  * **At Moment From Level** — no timer. Game code reports the moments it may ask at with `TryShowAtMoment()`, and the
    game asks at one once the player's level, read from the `IRateUsLevelSource` the game hands to
    `RateUsManager.SetLevelSource`, has reached **Show From Level**. Below it, offline, or once asked or rated the moment
    passes, and a later one asks. Without a level source this mode never asks (but for Show From Level 1) and logs
    `[RateUs] No level source set...`.
* **How.** **Show Rate Us UI Offer** on: the game's window first, the store's window behind Rate. Off: the store's
  window opens straight away, no game's window.
* **Only online.** Offline the store's window cannot load — the In-App Review flow needs Google Play's servers and
  keeps nothing for later — so once the time is up the game waits for a connection, asking once a second, and asks as
  soon as the player is online in this launch. The connection is checked again right before the store's window opens,
  and offline it is not opened. Online is `Application.internetReachability`: Wi-Fi or mobile data is on, not proof
  that the internet answers.
* **How often.** At most once a launch. **Not now** only closes the window; the next launch asks again. The player
  counts as rated once the store's window has opened without an error (`LaunchReviewFlow` completes with `NoError`):
  that is remembered (`PlayerPrefs`, key `RateUs.Rated`, or the `IRateUsStorage` handed to `SetStorage`: here the save files), and the game never asks by itself again. When the store's
  window fails to open, or the connection is lost while the game's window is up and Rate counts like Not now, the next
  launch asks again. With the offer off, a connection lost while the store's window got ready opens nothing and does
  not count as this launch's ask: the timer or a later moment asks again once online.
* **The store first.** The review window is got ready (`RequestReviewFlow`) before anything comes up, so it opens at
  once. Where it cannot be got ready — no Google Play on the device, another platform — nothing comes up at all: there
  would be nothing behind Rate.
* **Taps.** The window comes up in the middle of play, so its buttons take taps only once they are in (~1.2 s), and
  tapping the dimmed background does nothing.

### What Google decides

The sheet shows only in a build **installed from Google Play** (a test track or internal app sharing will do), and
Google limits how often a player sees it: past the quota `LaunchReviewFlow` completes and nothing shows. The API says
neither whether the sheet was on the screen nor whether the player rated — on purpose — which is why an opened sheet
counts as rated, past the quota too. In the editor the package answers at once and shows nothing; the module logs
`[RateUs] The Google Play review window opens only on a device...`.

---

## Using it

After Play Time needs nothing called: the window comes up by itself. At Moment From Level needs the game to report its
moments, and the level handed over once, as the manager is created. Game code may inject `IRateUsService` to report a
moment, to look, or to ask sooner:

```csharp
[Inject] private IRateUsService _rateUs;

_rateUs.TryShowAtMoment();   // the player has just finished something: asks if the config's mode and level say so

if (!_rateUs.IsOpen && !_rateUs.HasRated)
    _rateUs.Show();   // now, whatever the time played or the level
```

| Member | What it is |
| --- | --- |
| `IsOpen` | The game's window waits for an answer, or the store's window is opening or open. |
| `HasRated` | The store's window has opened without an error, now or in an earlier launch. |
| `Show()` | Asks now: the game's window, or with the offer off the store's window. Nothing while a window is up or offline (then the timer still asks later), nothing where the store cannot show its window. Counts as this launch's ask. |
| `TryShowAtMoment()` | A moment the game may ask at. With Show Mode on At Moment From Level asks as `Show()` does once the level is reached, and returns `true`; `false` and nothing done in the other mode, below the level, once asked in this launch, once rated, while a window is up and offline. |
| `RatePressed` | Event: the player pressed Rate in the game's window, after it closed. `true` when online, the store's window then asked for; `false` offline, where it counts like Not now. Never with the offer off. |
| `Rated` | Event: the store's window opened without an error, and `HasRated` has just become true. `true` when it came behind Rate in the game's window; `false` with the offer off, where it opened by itself. |
| `WindowShown` | Event: the player has been asked — the game's window came up, or with the offer off the store's window opened without an error (then right before `Rated` with `false`). Once an ask: the store's window behind Rate does not raise it. |

---

## The config — `Configs/RateUsConfig.asset`

| Field | What it does |
| --- | --- |
| **Show Mode** | When the game asks. **After Play Time** (the default): after Show After Seconds of play. **At Moment From Level**: at a moment the game reports, from Show From Level on. The inspector shows only the chosen mode's field (Odin `ShowIf`); the other keeps its value. |
| **Show After Seconds** | After Play Time only. Seconds of play in a launch before the game asks. 180 by default. |
| **Show From Level** | At Moment From Level only. The player's level from which a moment asks. 3 by default; 1 asks from the start. |
| **Show Rate Us UI Offer** | On: the game's window (`RateUsUI`) first, the store's window behind Rate. Off: the store's window straight away. On by default. |

---

## Another store

`RateUsManager` talks to the store only through `IMarketReview` (`Prepare`, `Launch`). For another store write another
implementation and return it from `RateUsManager.CreateMarketReview` — the one place that picks the store, per platform.

---

## The window — `Prefabs/RateUsUI.prefab`

The look of this game: the graphite plate and the yellow button of `Assets/Art/UI/Neon`, legacy `Text` in Bebas
(there is no TextMeshPro here). Its own canvas, sort order 40 — over the HUD (20) and the settings (30).

The animation is code (`RateUsUI`, `RateUsStars`; unscaled time, no tween library): the dimmed background fades in, the
card pops with an overshoot, the text rises, the stars land, then the buttons pop in. While it waits Rate breathes and
a shine runs over it; the buttons squeeze under the finger (`RateUsPressFeedback`). It leaves shrinking and fading. The
parts keep their prefab positions — move them freely, the animation plays around them. The potato, the halo, the rays
and the shine are optional: leave their fields empty and the window plays without them (the prefab has only the shine).

### The stars — `RateUsStars`

Dark stars wait in their slots, and the gold ones fall into them one by one, from the left. Each landing squashes the
star and flashes it white, throws sparks, a ring and a flash, shakes the stars already in and lights the glow behind the
row a little more. The last one sends a hop along the row and a shower of little stars. After that the stars float, the
glow breathes, a glint runs along them now and then and sparkles come and go around them.

The timing is in the constants at the top of `RateUsStars`; the look of the particles is in the `Stars/Effects` systems
of the prefab, and **Sparks Per Landing** and **Shower Count** on `Stars` say how many. Only the stars themselves are
required: leave a field empty and the row plays without that part.

The stars are only a picture and take no taps: Google forbids asking for a star rating before its own sheet.

### UIEffect and UIParticle

* **UIEffect** — on `Background` (the gradient and the rim), the buttons (the lip under them; on Rate the gradient and
  a Shiny transition, the shine) and the stars (an Additive color filter, the flash; a Shiny transition, the glint).
* **UIParticle** — on `Stars/Effects`: `Flashes`, `Rings`, `Sparks`, `Shower`, `Twinkles`, all on unscaled time.

Things to know when changing them:

* **Every set of filters is a shader variant, and the player has only the ones listed in**
  `Assets/ProjectSettings/UIEffectProjectSettings.asset`. The editor adds a new one there when it first draws it, in
  memory: after changing which filters a graphic uses, run it once and save that asset (Project Settings → UI → UI
  Effect, or File → Save Project), or the effect will be missing on the device. Keep filters on and animate their
  strength, as `RateUsStars` does: switching one off at run time is another variant.
* UIEffect needs its TextMeshPro sample for text, which is not imported: the labels have no UIEffect.
* `UIParticle.Clear` also pauses the systems, so `Play` must follow it, or what is emitted hangs in the air.
* A system's **Max Particle Size** counts against UIParticle's bake camera: at the default 0.5 big particles are clipped
  down to a small circle, so the systems here have it at 10.

`Art/` — `Star`, `Glow`, `Rays`, `Sparkle`, `Ring`: made for this window, white, tinted in the prefab; `RateUs*.mat`:
the particles' materials, `UI/Additive` from the UIParticle package but for the little stars.

---

## Integration

* `Assets/_Scripts/Boot/BootInstaller.cs` binds `IRateUsService` to `RateUsManager` from `Prefabs/RateUsManager` (field
  **Rate Us Manager** on the `ProjectContext` prefab), under the project context, so the window outlives scene loads. The
  same binding hands the manager its level (`OnInstantiated` → `SetLevelSource`):
  `Assets/_Scripts/Services/MissionRateUsLevelSource.cs`, the number of the mission being played, from 1.
* The game's moment is a **won mission**: `EnemyWaveSystem.LevelComplete` calls `TryShowAtMoment()` once the results are
  on the screen. The config (`Assets/Resources/Configs/RateUsConfig.asset`) is on **At Moment From Level**, from mission
  2, with the offer off. Missed there (offline), it asks after a later mission.
* Banners and interstitials start at mission 3 (`AdsConfig`). `GameAdsLevelSource` counts a mission opened by a
  win only from the start of the next mission played, so no ad comes up on the way out of mission 2, right after the rating.
* `Assets/_Scripts/Analytics/RateUsAnalyticsReporter.cs` (bound in the same installer) sends `RateUs:WindowShow`,
  `RateUs:Rate` (with an `online` field) and `RateUs:Rated` (not with the offer off).
* `Packages/com.google.play.core` is the registry's 1.8.6 with one change: it depends on
  `com.unity.external-dependency-manager` instead of `com.google.external-dependency-manager`. Google Mobile Ads 11.6
  brings Unity's, and the two must not be in one project. When Google moves Play Core over, delete the folder.
* `link.xml` keeps the Google Play assemblies whole: their `AndroidJavaProxy` listeners are called from Java by name,
  which the High managed stripping cannot see.
* The Java side, `com.google.android.play:review`, comes from the package's `Dependencies.xml` through the External
  Dependency Manager (Assets → External Dependency Manager → Android Resolver → Resolve).

---

## Assemblies

| Assembly | What it holds | References |
| --- | --- | --- |
| `Game.RateUs` | The service, the config, `IMarketReview` and Google Play's, `IRateUsLevelSource`, the window. No game code, no DI: the game binds it and hands it the level. | `Google.Play.Review` (and `Google.Play.Common`, where its async operation lives), `Coffee.UIEffect`, `Coffee.UIParticle`, `UnityEngine.UI` |
| `Game.RateUs.Tests` | EditMode suite: when the window comes, waiting for a connection, Rate (online and offline) and Not now, rated only once the store's window opened, `WindowShown`, `RatePressed` and `Rated`, the offer off, the store not ready, `Show`, the At Moment From Level mode (no timer, the level, once a launch, offline, rated, without a level source). | the above |
