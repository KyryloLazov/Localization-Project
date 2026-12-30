# Unity Remote Localization System

A lightweight localization system for Unity 6 that updates texts **without a new game build**. Translators edit a Google Sheet, and players get the new texts the next time they launch the game.

## Features
- **Live text updates.** The game starts instantly with local strings and applies newer ones in the background.
- **Downloads only what changed.** A small manifest holds a content hash per language. Unchanged languages are not downloaded again.
- **Works offline.** Downloaded strings are cached on the device, and every build ships with bundled strings as a fallback.
- **One language in memory.** Strings and fonts of the other languages are not loaded.
- **Validated before release.** CI blocks the deploy if a translation is missing, a placeholder is broken or a language code is wrong.
- **Fonts on demand.** Each language has its own text and header fonts, loaded through Addressables. Heavy fonts, such as Japanese, are not in the build and download when the player picks the language.
- **Edit Mode preview** of any language.
- **No missing glyphs on screen.** The language switches only after its font is loaded. If the download fails, the current language stays.
- **No DI framework or async library required.** `LocalizationService` is a plain class that fits any container.

## How it works

```
Google Sheet -> GitHub -> GitHub Actions (validate, split, hash) -> Firebase Hosting (CDN) -> game
```

CI turns `public/localization/localization.config.json` into:

```
localization/manifest.json                    { "uk": "7f45e11141f18f05", "en": "..." }
localization/strings/uk.7f45e11141f18f05.json { "UIMenu/Play": "..." }
```

The manifest is always revalidated. Strings files are immutable, because any change gives them a new name, so the CDN and clients can cache them forever.

Firebase is used as a static CDN. Any static host works: change the URLs and the deploy step.

At launch the game:
1. Loads the bundled strings of the active language and applies the cached update over them.
2. Shows the first frame without waiting for the network.
3. Requests the manifest and downloads the strings file only if its hash is new.
4. Caches the file and refreshes the texts on screen.

If any network step fails, the game keeps the strings it already has. The cache belongs to one build, so an old cache never overrides the strings of a newer build.

### Why texts and fonts are delivered differently

| | Texts | Fonts |
|---|---|---|
| Size | A few KB | Several MB for CJK languages |
| Changes | Often, by translators | Rarely, by developers |
| Delivery | JSON, no Unity build needed | Addressables bundles built by Unity |

Fonts of common languages are in the `Fonts Local` group and ship with the build. Large fonts are in the `Fonts Remote` group. If the saved language needs a font that is not on the device, the game starts in the default language and switches when the font is ready.

## Dependencies
- Unity 6
- Addressables
- TextMeshPro (`com.unity.ugui`)
- `com.unity.nuget.newtonsoft-json`

## Setup

1. Create the settings with `Create -> Localization -> Settings` and save them as `Assets/Resources/Localization/LocalizationSettings.asset`.
2. Set **Remote Url** to the folder that contains `manifest.json`, for example `https://your-project.web.app/localization`. Turn off **Use Remote** to use bundled strings only.
3. Set `RemoteUrl` in `Assets/Editor/LocalizationImporter.cs` to your source JSON and run `Tools -> Localization -> Update From Remote`. This creates the bundled strings and a fonts asset for each language.
4. Mark each TMP font as Addressable, in `Fonts Local` or `Fonts Remote`, and assign it in `Assets/Resources/Localization/Fonts/<language>.asset`. Fonts of the default language must be local. Set the atlas population mode to **Dynamic** and make sure the atlas texture is readable, otherwise a build cannot add new characters.
5. Set the remote load path in the Addressables profile to your hosting.

### Publishing fonts
A player build also builds the bundles into `public/fonts/<platform>`. Commit new bundles together with the release. Keep the old ones while older builds are in use, because each build requests its own bundle by hash. Bundles are platform-specific, so build once for each platform.

`LanguageNames.asset` is a tiny static font with the characters of `日本語`, set as a TMP fallback. It keeps the language list readable before the Japanese font is downloaded.

Run the import before each release so that the bundled strings are up to date.

### Source format
Languages use ISO 639-1 codes, so Ukrainian is `uk`.

```json
{
  "en": { "Menu": { "Play": "Play" }, "Player": { "Info": "Name {0} age {1}" } },
  "uk": { "Menu": { "Play": "Грати" }, "Player": { "Info": "Ім'я {0} вік {1}" } }
}
```

Nested groups become keys such as `Menu/Play`. Keys are case-insensitive.

Adding a new language requires a new build, because the language list and fonts are part of the build.

## Usage

Add `LocalizedTextUI` to a text object and set its key and font type. Add `LanguageDropdown` to a `TMP_Dropdown` to get a language selector.

```csharp
string title = LocalizationManager.Get("Menu/Play");
string info = LocalizationManager.Get("Player/Info", "Ivan", 25);

await LocalizationManager.SetLanguageAsync("uk");

LocalizationManager.OnLocalizationChanged += Refresh;
```

`OnLocalizationChanged` is raised when the language changes and when a remote update arrives. The first language is ready before any `Awake`, so read the initial values in `OnEnable`.

### With a DI container
```csharp
var remote = new RemoteStrings(settings.RemoteUrl, cacheRoot, Application.buildGUID);
var service = new LocalizationService(settings, remote);
service.Initialize("uk");
```

## Checking translations locally
```
node --test tools/build-localization.test.mjs
node tools/build-localization.mjs public/localization/localization.config.json public/localization
```

## Code structure

| File | Description |
|------|-------------|
| `LocalizationService.cs` | Holds the active language and applies updates |
| `LocalizationManager.cs` | Static access point for components |
| `LocalizationSettings.cs` | Languages, default language and remote URL |
| `Remote/RemoteStrings.cs` | Manifest, downloads and the on-device cache |
| `Fonts/LanguageFonts.cs` | References to the fonts of one language |
| `Fonts/LoadedFonts.cs` | Loads and releases fonts through Addressables |
| `Text/LocalizedTextUI.cs` | Keeps a text component up to date |
| `Editor/LocalizationImporter.cs` | Imports the bundled strings |
| `tools/build-localization.mjs` | Validates and splits the strings in CI |

## Licenses
Noto Sans JP and Open Sans are used under the SIL Open Font License 1.1.
