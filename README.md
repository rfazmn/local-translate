# Local Translate

An offline translator for Windows. Select text in any app, press Win+Alt+C, and read the translation next to it. Your text never leaves your computer.

![The popup with a translation](docs/images/popup.png)

## Install

1. Download the setup file from [Releases](../../releases/latest) and run it. It is not signed, so Windows may show a warning: choose "More info", then "Run anyway".
2. Open Local Translate and download your languages on the Models page. To listen to translations, download a voice there too.
3. Select text anywhere and press Win+Alt+C.

You need 64-bit Windows 10 (version 1809) or later, and about 300 MB of disk space for each model (English to Turkish: 1 GB). A voice needs up to 95 MB. Tested on Windows 10.

## Shortcuts

| Keys | Action |
|---|---|
| Win+Alt+C | Translate the selected text |
| Win+Alt+A | Replace the selected text with its translation |
| Win+Alt+S | Translate an area of the screen |
| Win+Alt+V | Read the selected text aloud |
| Win+Alt+O | Open the app |

You can change them in the app.

## Languages

Czech, Danish, Dutch, English, Finnish, French, German, Hungarian, Indonesian, Italian, Portuguese, Russian, Spanish, Swedish, Turkish and Ukrainian.

There are voices for Dutch, English, Finnish, French, German, Italian, Portuguese, Spanish, Swedish and Turkish.

## Build

You need the .NET 10 SDK or later.

```
dotnet run --project src/LocalTranslate.App
```

## More

- [Troubleshooting](docs/troubleshooting.md)
- [Privacy](docs/privacy.md)
- [Models and voices](docs/models.md)
- [Development](docs/development.md)

## License

[MIT](LICENSE). See also the [third-party notices](licenses/THIRD_PARTY_NOTICES.md).
