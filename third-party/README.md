# Third-party components

The libraries Luna Player ships or compiles into its executable. The root
[LICENSE](../LICENSE) covers Luna Player under GPL-3.0-or-later. The components below
retain their own licences; [NOTICE](../NOTICE) records their copyrights and terms.
The `licenses/` folder holds their licence texts, including
[Apache-2.0](licenses/Apache-2.0.txt) for WxSharp and PrismSharp.

## Spotify protocol implementation

Luna's managed Spotify playback code follows the librespot protocol implementation.
Audio is decoded by the bundled mpv library and played through Luna's audio chain.

- Source: https://github.com/librespot-org/librespot
- Revision: `1599145bf2c98660d35b17817b3386767a7e4b42`
- Licence: MIT

The Shannon packet cipher is adapted from Paul Lietar's `shannon` 0.2.0 Rust
crate. Its MIT license is included separately in `licenses/shannon-LICENSE.txt`.

## mpv

Media decoding and playback.

- Source: https://github.com/mpv-player/mpv
- Build revision: https://github.com/diamondStar35/mpv-winbuild/tree/315e5bbe6a1b6b5911283a29aac98f08c1da080c
- Binary: https://github.com/diamondStar35/mpv-winbuild/releases/tag/2027-01-01-26d96d4092-315e5bbe6a
- Version: v0.42.0-331-g3802f33f6, shared GPL x86-64-v2 build
- Licence: GPL-3.0-or-later for this build; see the root [LICENSE](../LICENSE).

Includes DVD-Audio/DVD-Video readers and Luna's native fade, transport,
cross-fading and audio-filter preservation patches. Crossfades prepare outgoing
audio at the transition; compatible live effect changes retain the negotiated
output without discarding queued samples. Upstream mpv is GPL-2.0-or-later;
this build links against GPL-3.0-or-later FFmpeg.

Short gapless files remain loaded while paused until playback starts. WASAPI
draining follows the device clock through startup so queued real samples can
finish playing before the output resets.

Run `python scripts/download-media-components.py` from the repository root to
install the pinned release. Runtime DLLs and `ffmpeg.exe` are downloaded into
`third-party` and are not tracked in Git. The mpv library includes the PCM callback
API for applications to supply generated audio samples from memory.

## FFmpeg

Media decoding libraries used by mpv, plus the command-line tool used for conversion and export.

- Source: https://github.com/FFmpeg/FFmpeg
- Build revision: https://github.com/diamondStar35/mpv-winbuild/tree/2c62e4fb9a40875b74a03cdc41055ce7a24054e5
- Binary: https://github.com/diamondStar35/mpv-winbuild/releases/tag/2027-01-01-26d96d4092-315e5bbe6a
- Version: N-131243-gc925cd97a, shared GPL x86-64-v2 build
- Licence: GPL-3.0-or-later (`--enable-gpl --enable-version3`); see the root [LICENSE](../LICENSE).

The bundled FFmpeg includes `sofalizer` with libmysofa and Luna's runtime rotation/elevation patch. Direction changes reuse the loaded SOFA data and crossfade the responses; elevation supports both poles. An audio-history reset API lets mpv clear supported filters' buffered audio during seeks and compatible reloads while preserving their configuration and prepared data. Natural gapless boundaries preserve supported filters' signal history and restart normalization analysis for each recording. No HRTF dataset is bundled with Luna Player.

## wxWidgets


Windows, controls, and the accessibility information screen readers read.

- Source: https://github.com/wxWidgets/wxWidgets
- Binaries: built and shipped by the WxSharp submodule
- Version: 3.3.3
- Licence: wxWindows Library Licence 3.1

## WxSharp

The managed binding for wxWidgets and the native layer beneath it.

- Source: https://github.com/diamondStar35/wx_sharp
- Binaries: built from the submodule
- Licence: Apache-2.0

## Prism

Speech output, and the screen readers behind it.

- Source: https://github.com/ethindp/prism
- Version: 0.18.2
- Licence: MPL-2.0

## NAudio

Audio capture, recording, device support, MIDI parsing/sequencing and SF2
synthesis. The matching NAudio.Wasapi, NAudio.Extras, NAudio.Midi and
NAudio.Sampler NuGet packages are compiled into Luna's Native AOT executable.

- Source: https://github.com/naudio/NAudio/tree/v3.4.0
- Version: 3.4.0
- Licence: MIT

## GeneralUser GS (optional download)

Default MIDI instrument bank. No SoundFont is bundled in the application or
installer. Luna downloads GeneralUser GS 2.0.3 only when needed or requested in
Audio > MIDI preferences. A custom SF2 bank can be selected instead.

- Source: https://github.com/mrbumpy409/GeneralUser-GS/tree/684543d5e5efaef08d02be50dcda8d552478fa60
- SHA-256: `9575028c7a1f589f5770fccc8cff2734566af40cd26ed836944e9a5152688cfe`
- Licence: the author's `documentation/LICENSE.txt`, downloaded beside the bank

## PyYt

YouTube search, playlist and channel metadata. A dependency-free, Native-AOT-
compatible .NET port of youtube-search-python.

- Source: https://github.com/alexmercerind/youtube-search-python
- Version: 0.8.0
- Licence: MIT
