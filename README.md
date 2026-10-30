# MusicPlayerAppCrossPlatform

The Music Player for iPhone, built in .NET MAUI. It has the same features as the Android app (`MusicPlayerApp`, Java, version 1.14.0) and talks to the same MusicAdmin endpoints.

## Projects

| Project | What it holds |
|---|---|
| `src/MusicPlayer.Core` | Plain .NET with no screens or iPhone APIs: the library scan (TagLib#), the MusicAdmin client, the new-music check, the cover-art store and the album playback rules |
| `src/MusicPlayer.App` | The MAUI app: its pages, plus the iPhone audio (AVAudioPlayer) and the lock-screen / Control Center controls |
| `tests/MusicPlayer.Core.Tests` | xUnit tests for `MusicPlayer.Core` |

## Building

There is no Mac, so the iPhone build runs on GitHub Actions (`.github/workflows/ios.yml`) on every push to `main`. Each run keeps an **unsigned** `.ipa` as its artifact.

## Installing on your own iPhone (free Apple ID)

1. Download the `.ipa` from the Actions run's artifacts.
2. Install [Sideloadly](https://sideloadly.io) on Windows, along with iTunes and iCloud from apple.com (not the Microsoft Store versions).
3. Connect the iPhone by USB, drag the `.ipa` into Sideloadly, sign in with your Apple ID, then click Start.
4. On the iPhone, open **Settings > General > VPN & Device Management**, then trust your Apple ID.
5. On iOS 16 or later, turn on **Settings > Privacy & Security > Developer Mode**.

An install signed with a free Apple ID **stops opening after 7 days**. Sideloadly re-signs it.

## Where the music lives on the iPhone

- **Music copied in by hand:** open the Files app and go to On My iPhone > Music Player. This takes the place of the Android app's `MusicPlayerApp` folder.
- **Music downloaded from the New Music list:** it goes to the same folder, saved as `Artist/Album/Title.mp3`.
- **File types:** `.mp3`, `.m4a` and `.mp4`. iOS can't play `.webm`.

## Differences from the Android app

- **No "Update to version …" button:** iOS doesn't let an app install its own updates. Updates come from TestFlight, which needs the paid Apple Developer account.
- **Lock screen and Control Center controls:** these replace the Android playback notification. Bluetooth and earbud buttons work the same way.
