# Microsoft Store submission

Values for the Snowverlay submission in Partner Center. The package is the
**Snowverlay-windows-x64-msix** artifact from the CI run for the release tag.

## Product identity

After you reserve the name **Snowverlay**, copy `Package/Identity/Name` and
`Package/Identity/Publisher` from **Product management > Product identity** into
`windows/package/AppxManifest.xml`. The upload fails if they differ.

## Pricing and availability

- Markets: all.
- Pricing: **Paid**. Target CA$2: pick the base price tier nearest that, then override
  the Canada market to the CAD tier nearest $2.00 (likely CA$1.99).
- Free trial: **No free trial**. Snowverlay does not check Store licences, so a trial
  would never expire.
- Discoverability: available and discoverable in the Store.

## Properties

- Category: **Personalization**.
- Privacy policy URL: <https://github.com/Punk-Science-Studios-Inc/snowverlay/blob/main/PRIVACY.md>
- Website: <https://punkscience.ca>
- Support contact: <https://github.com/Punk-Science-Studios-Inc/snowverlay/issues>
- System requirements: Windows 10 version 1809 or newer, x64.

## Age rating (IARC questionnaire)

Category: utility. Answer **No** to every content question: no violence, sex, language,
drugs, gambling, user interaction, shared location or digital purchases. Expected
rating: 3+ / Everyone.

## Submission options: restricted capability

`runFullTrust`:

> Snowverlay is a WPF desktop app. It needs full trust to draw click-through overlay
> windows on every monitor, show a notification area icon and handle display, lock and
> sleep events.

## Store listing (English)

**Product name:** Snowverlay

**Short description:**

> A little winter on your desktop. Gentle snowfall drifts across every monitor and
> lets your clicks through.

**Description:**

> Snowverlay brings a little winter to wherever you work. Snow falls across every
> connected monitor, collects along the bottom edge of each screen, and slowly melts. It
> never takes focus, never blocks a click and never appears in Alt+Tab, so you can keep
> working while it snows.
>
> Let the weather decide: enter your latitude and longitude and Snowverlay checks the
> temperature at the interval you choose. Below 5 °C, it rolls for snow. Or choose Snow
> anyway and let it snow wherever you are.
>
> Each snowfall lasts 2 to 10 minutes at one of three densities. When it ends, the last
> flakes land and the snow fades away. Preview, stop or pause snowfall from the
> notification area, and start Snowverlay with Windows if you like.
>
> Private by design: no account, no ads, no telemetry. Weather mode sends only your
> rounded coordinates to Open-Meteo. Snow anyway makes no network requests at all.
>
> A punk.science product from Punk Science Studios Inc., made in Canada.

**Product features** (one per line):

> Click-through snowfall on every monitor
> Snow collects at the bottom of each screen and melts
> Weather mode: snow only when it's below 5 °C where you are
> Snow anyway mode with no network access
> Adjustable snow chance and check frequency
> 30-second preview, stop and pause from the notification area
> Optional start with Windows
> No account, ads or telemetry

**Search terms** (up to 7): snow, snowfall, winter, desktop snow, christmas, overlay, weather

**Copyright:** © 2026 Punk Science Studios Inc.

**What's new in this version:** First Microsoft Store release.

**Screenshots:** at least one, 1366 × 768 or larger, PNG. Capture on Windows: snow
falling over a normal desktop, the settings window, and the notification area menu.

**Store logos:** optional. The package tiles are used if none are uploaded.
