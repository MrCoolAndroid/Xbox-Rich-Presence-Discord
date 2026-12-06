# Xbox Rich Presence

*Note: Discord already haves an integrated presence for Xbox Live, but if you want to show more information about what you are playing on Xbox Live you can use this*

***Another note: Please before doing anything read this README, many people tried to clone the repository instead of downloading the release***

## This Rich Presence contains:
1. Game/app name
2. Game/app image (not all games/apps haves an image, you can add images by [contributing](https://github.com/MrCoolAndroid/Xbox-Rich-Presence-Discord#contribute))
3. Timestamp
4. Device name (Xbox One, Xbox 360, etc) and image
5. Xbox Live Rich Presence (if game/app supports it)

## Example
![logo](https://github.com/MrCoolAndroid/Xbox-Rich-Presence-Discord/raw/main/Example2.png)


## Installation
1. Download the [latest release](https://github.com/MrCoolAndroid/Xbox-Rich-Presence-Discord/releases) and extract the .zip file to any folder you like, then just run the .exe file (I recommend creating a shortcut on the desktop for quick access). If it asks you to install .NET, you'll need to download it from [here](https://download.visualstudio.microsoft.com/download/pr/b6fe5f2a-95f4-46f1-9824-f5994f10bc69/db5ec9b47ec877b5276f83a185fdb6a0/windowsdesktop-runtime-5.0.17-win-x86.exe) (x86) or [here](https://download.visualstudio.microsoft.com/download/pr/3aa4e942-42cd-4bf5-afe7-fc23bd9c69c5/64da54c8864e473c19a7d3de15790418/windowsdesktop-runtime-5.0.17-win-x64.exe) (x64), depending on your system.

2. Go to [OpenXBL](https://xbl.io) and login with your Xbox Live account and you will get an API key, save it on a .txt file

3. Open the app and insert your Gamertag and API key

4. Press Start!


## Windows 10 and TLS 1.3

`api.xbl.io` only accepts TLS 1.3 connections. Windows 10's TLS stack (Schannel) has no TLS 1.3 at all, on every build including 22H2, so the app cannot connect directly from Windows 10. Windows 11 and Windows Server 2022 are not affected.

To keep Windows 10 working, the app carries `xbl-bridge.exe` inside itself: a small helper (Go, about 6 MB) with its own TLS implementation. When a request fails because this PC cannot offer TLS 1.3, the app unpacks the helper to `%LOCALAPPDATA%\XboxDiscordPresence\bridge` on first use (verifying it against the copy inside the app), starts it, and the helper listens on `127.0.0.1` on a free port. The app sends its Xbox API requests through it, and the helper re-encrypts them and talks to `api.xbl.io` with TLS 1.3. Nothing has to sit next to the app.

A TLS version failure means a `ProtocolVersion` alert, or the Windows results `0x80090326` (`SEC_E_ILLEGAL_MESSAGE`) and `0x80090302` (`SEC_E_UNSUPPORTED_FUNCTION`). Certificate errors, timeouts, DNS failures and refused connections never start it.

What it does and does not do:

- Only `api.xbl.io` is forwarded, only from the app on the same machine. No certificate is installed, no other traffic is touched, nothing is sent anywhere else.
- Your API key travels from the app to the helper on this PC, and from the helper to `api.xbl.io` over TLS. The helper never logs it.
- If TLS 1.2 works (for example on Windows 11), the helper is never started.
- Settings has a "Use the local bridge when this PC cannot use TLS 1.3" switch. Turn it off and the app connects directly, reporting the TLS error if there is one. `TlsBridgePath` in `settings.json` can point at a specific helper instead of the unpacked copy.

### Checking the bridge on a PC that already has TLS 1.3 (Windows 11)

Windows 11 connects directly, so the bridge never runs on its own. `XRP_BRIDGE=force` is a diagnostic switch that skips the direct attempt and sends the Xbox API calls through the helper as if the TLS version had been refused. Unset, it changes nothing.

1. Close the app. In the folder that contains it, open a command prompt, run `set XRP_BRIDGE=force`, then start the app **from that same window** with `"Xbox Discord Presence.exe"`. In PowerShell: `$env:XRP_BRIDGE="force"; .\"Xbox Discord Presence.exe"`.
2. Enter your Gamertag and API key and press Start. Expect the `Using the local bridge` dialog naming `http://127.0.0.1:<port>`, and Discord presence updating normally afterwards.
3. The helper's line is forwarded to `C:\Logs\XboxDiscordPresence_main.log`. Look for `Bridge: bridge GET /v2/presence/... tls1.3`. The `tls1.3` is the version negotiated with `api.xbl.io`, so it proves the connection did not fall back to 1.2.
4. To check the helper by itself, run `xbl-bridge.exe` (it prints `LISTENING http://127.0.0.1:<port>`), then `curl.exe -i -H "X-Authorization: dummy" http://127.0.0.1:<port>/v2/presence/1`. A `401` from xbl.io plus `bridge GET /v2/presence/1 tls1.3` on its stderr proves the transport; no real API key is needed for that.

### Checking the real failure path on Windows 10

Make sure `XRP_BRIDGE` is not set, run the app on Windows 10 and press Start. The direct attempt fails with the `ProtocolVersion` alert, the bridge starts on its own, that call is retried once through it and succeeds: same `Using the local bridge` dialog, same `tls1.3` line in the log, and no failed-lookup error.

Building the helper needs Go 1.21+ and happens automatically during `dotnet build`; without Go the app still builds and runs, just without the bridge.


## To-Do list
- [ ] Show Xbox Live party
- [ ] Multi-language Rich Presence
- [x] GUI App
- [x] Database for games
- [x] Cool animations and effects
- [x] Device selector
- [x] SteamGridDB support

## Contribute
You can contribute to the source code of the app, I've added it on the Xbox Discord Presence folder as well with its solution, feel free to make pull requests!

_I'm relatively new to GitHub and open-source, so if I'm doing something wrong don't hesitate to tell me_

Wanna contribute on adding games with pictures and backgrounds? Now you can! Just do a pull request editing the [Games List.json](https://github.com/MrCoolAndroid/Xbox-Rich-Presence-Discord/blob/main/Games%20List.json) file!
- "titlename" should have the original name of the game that shows on Xbox, remove any Copyright or Trademark symbols
- Images on "titleicon" should be 1024x1024 and the link to it should be 256 characters maximum and "titlebackground" can be any size but choose one that fits on the app correctly
- "titleimage" is a Discord parameter, give it any name or the game name, i will edit it after the pull request
- "type" (number) is the kind of game or app, Use the following numbers depending of the type of app or game:
  - (1) For games, it will show "Playing (game)"
  - (2) For video apps, it will show "Watching (app)"
  - (3) For another kind of apps, it will show "Using (app)"

## Contributors
People that helped me creating the app!
- Klaudex17 (Games pictures and design)


People who contributed adding games!:

<a href="https://github.com/MrCoolAndroid/Xbox-Rich-Presence-Discord/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=MrCoolAndroid/Xbox-Rich-Presence-Discord" />
</a>

*Made with [contrib.rocks](https://contrib.rocks).*

And many people on Discord!

If you're not seeing any image while playing your game or you need help with anything else, join to my [Discord](https://discord.gg/y22ujrB5e2) and i will gladly help you!

## Games List.json Status

| Game Title | Link | Status |
| --- | --- | --- |
| Coral Island | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202310/3018/578c25e83d7fe754a625ae6910d84e4ce12d420f9771beb1.png) | ✔ |
| Avatar: Frontiers of Pandora | [Image link](https://i.imgur.com/mV4acih.jpeg) | ✔ |
| DRAGON BALL: Sparking! ZERO | [Image link](https://media.vandal.net/m/13/136622/dragon-ball-sparking-zero-2024101110434740_1.jpg) | ✔ |
| Test Drive Unlimited | [Image link](https://assets-prd.ignimgs.com/2023/12/23/tdu1-1703350705146.jpg) | ✔ |
| Test Drive Unlimited 2 | [Image link](https://cdn2.steamgriddb.com/grid/9ed3fca2a9d9d1ddc50efedc993d14ae.jpg) | ✔ |
| Aliens vs Predator | [Image link](https://assets-prd.ignimgs.com/2022/01/20/aliens-vs-predator-2010-button-1642656901312.jpg) | ✔ |
| Blazblue: Calamity Trigger | [Image link](https://cdn2.steamgriddb.com/thumb/b0302bb8590ad20a617b8d7ceb4caf9f.png) | ✔ |
| Age Of Booty | [Image link](https://cdn2.steamgriddb.com/thumb/ebe6eaa8d941d230e93496709db638b9.jpg) | ✔ |
| Street Fighter X Tekken | [Image link](https://assets-prd.ignimgs.com/2022/01/07/street-fighter-x-tekken-button-1641591107711.jpg) | ✔ |
| PRAGMATA Sketchbook - DEMO | [Image link](https://cdn2.steamgriddb.com/grid/fbb80248b9c6f3f3dbe69b5ee2ccb187.png) | ✔ |
| PRAGMATA | [Image link](https://cdn2.steamgriddb.com/grid/fbb80248b9c6f3f3dbe69b5ee2ccb187.png) | ✔ |
| 2XKO | [Image link](https://cdn2.steamgriddb.com/grid/beafee2a621381a37675af7da2d2c065.png) | ✔ |
| HALF-MINUTE HERO -Super Mega Neo Climax- | [Image link](https://cdn2.steamgriddb.com/thumb/8948de2725f465ef6b3760f3550804b3.jpg) | ✔ |
| Marvel Ultimate Alliance 2 | [Image link](https://oyster.ignimgs.com/mediawiki/apis.ign.com/marvel-ultimate-alliance-2/7/72/Marvel_Ultimate_Alliance_2_-_BUTTON.jpg) | ✔ |
| Marvel Ultimate Alliance | [Image link](https://assets2.ignimgs.com/2016/07/25/marvel-ultimate-alliance-1-buttonjpg-a2d4d0.jpg) | ✔ |
| Marvel Rivals | [Image link](https://assets-prd.ignimgs.com/2024/03/27/marvelrivals-1711557092104.jpg) | ✔ |
| U. MARVEL VS. CAPCOM 3 | [Image link](https://cdn2.steamgriddb.com/grid/d6a8c39c569b462f6b7168ef5a470ce9.png) | ✔ |
| ULTIMATE MARVEL VS. CAPCOM 3 | [Image link](https://cdn2.steamgriddb.com/grid/d6a8c39c569b462f6b7168ef5a470ce9.png) | ✔ |
| MARVEL VS. CAPCOM 3 | [Image link](https://assets-prd.ignimgs.com/2022/07/09/marvelvcapcom3-1657386132259.jpg) | ✔ |
| MARVEL VS. CAPCOM: INFINITE | [Image link](https://cdn2.steamgriddb.com/grid/a62cc19e74a56d39bc11a79c42fb0b77.png) | ✔ |
| SOULCALIBUR II HD ONLINE | [Image link](https://cdn2.steamgriddb.com/grid/402e4532ecca189289e1290d7e2848fa.png) | ✔ |
| SOULCALIBUR V | [Image link](https://cdn2.steamgriddb.com/grid/bf2ebef98954dfa2dce40f67adfbb86a.png) | ✔ |
| Crackdown | [Image link](https://assets-prd.ignimgs.com/2022/02/26/crackdown-sq3-1645908376125.jpg) | ✔ |
| Fear the Spotlight | [Image link](https://cdn2.steamgriddb.com/grid/d2389f8143052071ad0be3167e9ab534.png) | ✔ |
| Crow Country | [Image link](https://cdn2.steamgriddb.com/grid/be3fee4b6e8d8032bc7b4268a4bc0900.png) | ✔ |
| Project Gotham Racing 4 | [Image link](https://cdn2.steamgriddb.com/thumb/7c57d0b5b9fab29ba9f3e317cc71033f.jpg) | ✔ |
| Black Myth: Wukong | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202405/2117/bd406f42e9352fdb398efcf21a4ffe575b2306ac40089d21.png) | ✔ |
| Transformers Devastation | [Image link](https://cdn2.steamgriddb.com/grid/119f6e15c52017fe153a4350ba3413ce.jpg) | ✔ |
| Eternal Sonata | [Image link](https://assets-prd.ignimgs.com/2022/03/07/eternalsonata-1646675939005.jpg) | ✔ |
| Tom Clancy's Ghost Recon Future Soldier | [Image link](https://assets-prd.ignimgs.com/2022/01/04/tom-clancys-ghost-recon-future-soldier-button-1641281459594.jpg) | ✔ |
| RezHD | [Image link](https://cdn2.steamgriddb.com/thumb/453166dfc023f0fbaca96f103a21ed26.jpg) | ✔ |
| Harms Way | [Image link](https://assets-prd.ignimgs.com/2022/03/21/harmsway-1647904582252.jpg) | ✔ |
| Persona 4 Arena Ultimax | [Image link](https://assets-prd.ignimgs.com/2022/01/21/persona-4-arena-ultimax-button-1642751292503.jpg) | ✔ |
| Comic Jumper | [Image link](https://assets-prd.ignimgs.com/2022/03/21/comicjumper-1647878725513.jpg?width=1024&crop=1%3A1%2Csmart&auto=webp) | ✔ |
| Fire Pro Wrestling | [Image link](https://assets-prd.ignimgs.com/2023/06/27/fireprox-1687895281955.jpg?width=1024) | ✔ |
| Alien Isolation | [Image link](https://assets-prd.ignimgs.com/2021/12/15/alien-isolation-button-fin-1639607046894.jpg?width=1024) | ✔ |
| Carcassonne | [Image link](https://cdn2.steamgriddb.com/grid/16c10d788ab45577d1b8dbfd8cd963f3.jpg) | ✔ |
| Midnight Club L.A | [Image link](https://assets-prd.ignimgs.com/2022/01/10/midnightclubla-sq-1641839670810.jpg?width=1024) | ✔ |
| BlazBlue Continuum Shift | [Image link](https://assets-prd.ignimgs.com/2022/03/03/blazblueextend-1646342239729.jpg?width=1024) | ✔ |
| Rock Of Ages | [Image link](https://assets-prd.ignimgs.com/2022/01/19/rock-of-ages-1-button-1642582677635.jpg?width=1024) | ✔ |
| Persona 4 Arena | [Image link](https://assets-prd.ignimgs.com/2022/01/21/persona-4-arena-button-1642751368674.jpg) | ✔ |
| SIGNALIS | [Image link](https://cdn2.steamgriddb.com/grid/25f2010ea3dc4c8287b687e1bc8f1911.png) | ✔ |
| Silent Hill Homecoming | [Image link](https://cdn2.steamgriddb.com/grid/591e4177925d047ddd7fcc018f825a56.jpg) | ✔ |
| Silent Hill: Downpour | [Image link](https://cdn2.steamgriddb.com/grid/16c2f163b036939d4178a21ade6283c4.png) | ✔ |
| Silent Hill: HD Collection | [Image link](https://cdn2.steamgriddb.com/grid/bf881d4611a2941ecbf549a41e5a8905.png) | ✔ |
| SILENT HILL 2 | [Image link](https://cdn2.steamgriddb.com/grid/14f6d3941aa04b428ad8e437b0187592.png) | ✔ |
| SILENT HILL f | [Image link](https://cdn2.steamgriddb.com/grid/c449a5f3a920a90522f2c50c660d4832.png) | ✔ |
| SILENT HILL: Townfall | [Image link](https://cdn2.steamgriddb.com/grid/c9baf4ec34c31d5f4c1b37a3abb0adec.png) | ✔ |
| RESIDENT EVIL 3 for Xbox | [Image link](https://cdn2.steamgriddb.com/grid/ee6821af402028a34f11a0d2abb57d20.png) | ✔ |
| RESIDENT EVIL 3 for Windows | [Image link](https://cdn2.steamgriddb.com/grid/ee6821af402028a34f11a0d2abb57d20.png) | ✔ |
| RESIDENT EVIL 2 | [Image link](https://cdn2.steamgriddb.com/grid/757d29aeeb3c93990200ecea3c26e7d9.png) | ✔ |
| RESIDENT EVIL 7 biohazard | [Image link](https://cdn2.steamgriddb.com/grid/9bf62b61d02032c74997b1b26bf72fe7.png) | ✔ |
| Resident Evil 7 Teaser: Beginning Hour | [Image link](https://cdn2.steamgriddb.com/grid/8e68b79faaa2f8ce6757fbcc8b7c3448.png) | ✔ |
| Resident Evil 4 | [Image link](https://cdn2.steamgriddb.com/grid/66a5f020e93349d62a24aa3afb087e08.jpg) | ✔ |
| resident evil 4 (2005) | [Image link](https://cdn2.steamgriddb.com/grid/662fc815b447f0f5901f9bba990ce021.png) | ✔ |
| RESIDENT EVIL CODE: Veronica X | [Image link](https://cdn2.steamgriddb.com/grid/99b93b9b7d5c321a93ff060edc306376.jpg) | ✔ |
| Resident Evil Veronica | [Image link](https://cdn2.steamgriddb.com/grid/d5b9c9b9800010a79f9ef3b4daccce3d.jpg) | ✔ |
| Resident Evil | [Image link](https://cdn2.steamgriddb.com/grid/6eeac247856cdf274f0bcb330259c156.jpg) | ✔ |
| Resident Evil 0 | [Image link](https://cdn2.steamgriddb.com/grid/ba8c34d3b274d8e699289f0fcd0fae1e.png) | ✔ |
| Resident Evil 5 | [Image link](https://cdn2.steamgriddb.com/grid/ddc39666e97dd0f4351387573a8e521c.jpg) | ✔ |
| Resident Evil 6 | [Image link](https://cdn2.steamgriddb.com/grid/6cffca412f787e9655972f7681dbb77d.png) | ✔ |
| Resident Evil Revelations | [Image link](https://cdn2.steamgriddb.com/grid/58eb1ca11f63894ff41eb2a5f5a00773.jpg) | ✔ |
| Resident Evil Revelations 2 | [Image link](https://cdn2.steamgriddb.com/grid/bdc3b2167c4bab75e0f1bf58faab9e22.png) | ✔ |
| Resident Evil Village | [Image link](https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcRl5IWo9q8udFWVkPxhSAvZQkoLOuUfd1I5_Oet1HOgKU43fodrcvmWkog&s=10) | ✔ |
| Resident Evil Requiem | [Image link](https://cdn2.steamgriddb.com/grid/ee44846d67dbdbddd9836eefbf62fa3c.jpg) | ✔ |
| Resident Evil Operation Raccoon City | [Image link](https://cdn2.steamgriddb.com/grid/153482a4aaa43651b5fee97435ae3445.jpg) | ✔ |
| RESIDENT EVIL RESISTANCE | [Image link](https://cdn2.steamgriddb.com/grid/9de502612561c4755182a3741902d6d0.jpg) | ✔ |
| Raskulls | [Image link](https://assets-prd.ignimgs.com/2022/04/22/raskulls-1650586617976.jpg) | ✔ |
| Street Fighter III Third Strike: Online Edition | [Image link](https://assets1.ignimgs.com/2019/01/18/stret-fighter-iii-third-strike-online---button-1547852624330.jpg) | ✔ |
| Assassin's Creed | [Image link](https://cdn2.steamgriddb.com/icon/ef56dd28c084d86aeb28f3b391e94548/32/256x256.png) | ✔ |
| Assassin's Creed Brotherhood | [Image link](https://cdn2.steamgriddb.com/grid/be1b8fbe91e027def4ace7e748e424b3.png) | ✔ |
| Assassin's Creed II | [Image link](https://cdn2.steamgriddb.com/icon/b67fb3360ae5597d85a005153451dd4e/32/256x256.png) | ✔ |
| Assassin's Creed Revelations | [Image link](https://cdn2.steamgriddb.com/icon/1ea97de85eb634d580161c603422437f/32/256x256.png) | ✔ |
| Assassin's Creed Rogue | [Image link](https://cdn2.steamgriddb.com/icon/77ec6f21c85b637cc42bb997841e11a6/32/256x256.png) | ✔ |
| Assassin's Creed III | [Image link](https://cdn2.steamgriddb.com/icon_thumb/53b79303779db833f34a053df5a6c111.png) | ✔ |
| FINAL FANTASY | [Image link](https://cdn2.steamgriddb.com/grid/e418b3b2cebc3b8d4c6d77b46307f119.jpg) | ✔ |
| FINAL FANTASY II | [Image link](https://cdn2.steamgriddb.com/grid/aeca612a1e60f846ef0687f70dc4c649.jpg) | ✔ |
| FINAL FANTASY III | [Image link](https://cdn2.steamgriddb.com/grid/062340fdb2a78022583f2bd33878feda.jpg) | ✔ |
| FINAL FANTASY IV | [Image link](https://cdn2.steamgriddb.com/grid/d4b7d849a4e65242c5a013e09e3d0c7a.jpg) | ✔ |
| FINAL FANTASY V | [Image link](https://cdn2.steamgriddb.com/grid/1ee6a82268bda84cc7eaf6987b8a1aa8.jpg) | ✔ |
| FINAL FANTASY VI | [Image link](https://cdn2.steamgriddb.com/grid/f3cb531afd268da121eb57998980d481.jpg) | ✔ |
| FINAL FANTASY VII | [Image link](https://cdn2.steamgriddb.com/grid/4fe87b0ed8a9ef17f212cf8b2e7dabaf.png) | ✔ |
| CRISIS CORE –FINAL FANTASY VII– REUNION | [Image link](https://cdn2.steamgriddb.com/grid/178461eca63aabaad08a24b967842f76.png) | ✔ |
| FINAL FANTASY VII REMAKE INTERGRADE | [Image link](https://cdn2.steamgriddb.com/grid/7f5c80efe18d0ecb35816704101bc68b.png) | ✔ |
| FINAL FANTASY VII REMAKE INTERGRADE DEMO | [Image link](https://image.api.playstation.com/vulcan/img/cfn/11307-DocfPGifza5osURPi4YT5PnCfvv5snagLGsnGAj8CYl3bVe0MNJqF488Ndhvi7qpt0HrajEwfS9TrlwBYq1-sBq7tA.png) | ✔ |
| FINAL FANTASY VII REBIRTH | [Image link](https://cdn2.steamgriddb.com/grid/653a64a4d02b19bd88a0489912455d9e.jpg) | ✔ |
| FINAL FANTASY VII REVELATION | [Image link](https://cdn2.steamgriddb.com/grid/b36f15b6a95add0eabe7d206aa858c21.jpg) | ✔ |
| FINAL FANTASY VIII Remastered | [Image link](https://cdn2.steamgriddb.com/grid/104dbc678b910022d2f9cbe561471cf1.png) | ✔ |
| FINAL FANTASY IX | [Image link](https://cdn2.steamgriddb.com/grid/ec4cec7dc0571573ef3f4112ccd54d57.png) | ✔ |
| FINAL FANTASY X/X-2 HD Remaster | [Image link](https://cdn2.steamgriddb.com/grid/7615a65da5d7a67776ba24bc52868c09.jpg) | ✔ |
| FINAL FANTASY XII THE ZODIAC AGE | [Image link](https://cdn2.steamgriddb.com/grid/4c5445d553c8b9c007154823dd767838.png) | ✔ |
| FINAL FANTASY XIII | [Image link](https://cdn2.steamgriddb.com/grid/3af4e5761f1bc171394e5d8f3e37aa79.png) | ✔ |
| FINAL FANTASY XIII-2 | [Image link](https://cdn2.steamgriddb.com/grid/c332bc901b276b504c52a91bfb1885bb.jpg) | ✔ |
| LIGHTNING RETURNS: FINAL FANTASY XIII | [Image link](https://cdn2.steamgriddb.com/grid/0564be7276ca0e5d67f114555cb55549.png) | ✔ |
| FINAL FANTASY XIV Online | [Image link](https://cdn2.steamgriddb.com/grid/2241f103cc10654a6081b8301c9bd987.jpg) | ✔ |
| FINAL FANTASY XV | [Image link](https://cdn2.steamgriddb.com/grid/f0edaabb062f55db094ada59ed0059a0.png) | ✔ |
| FINAL FANTASY XV ROYAL EDITION | [Image link](https://cdn2.steamgriddb.com/grid/dde4ea5b0383ceddb0e7a154dc68013b.jpg) | ✔ |
| FINAL FANTASY XV POCKET EDITION HD | [Image link](https://cdn2.steamgriddb.com/grid/cae37cbd6969463c0b686ef36fb94b57.png) | ✔ |
| FINAL FANTASY XV WINDOWS EDITION | [Image link](https://cdn2.steamgriddb.com/grid/611d80fd98a2d7c36d076d9015bfad6f.png) | ✔ |
| FINAL FANTASY XVI | [Image link](https://cdn2.steamgriddb.com/grid/2ef1dd514a607127533d69f2559043c4.png) | ✔ |
| FINAL FANTASY XVI DEMO | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202306/1010/dc71bed49d941561e9d8b1a53a800db122d696b6bc6e178f.png) | ✔ |
| FINAL FANTASY RESONANCE | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202604/2403/8e22140956f5980e5a33a0f6fa22ced64c3597cfdf20bc0e.png) | ✔ |
| FINAL FANTASY RESONANCE DEMO | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202604/2403/d6ab523de867166ab90184745acbbceaec711b04601d04c5.png) | ✔ |
| STRANGER OF PARADISE FINAL FANTASY ORIGIN | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202303/1609/989cf79d37b39ba924c0f3f5968816ae6e8077afe72e3e1b.png) | ✔ |
| STRANGER OF PARADISE FINAL FANTASY ORIGIN DEMO VERSION | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202203/0202/wsQ1bDHAFqsFUQRg482jbl0r.png) | ✔ |
| NieR:Automata BECOME AS GODS Edition | [Image link](https://cdn2.steamgriddb.com/grid/6451b254caec5ca57933886e61c30a3d.png) | ✔ |
| NIER | [Image link](https://cdn2.steamgriddb.com/grid/5646a63e23f4667a11de6134120c5060.png) | ✔ |
| NieR Replicant ver.1.22474487139... | [Image link](https://cdn2.steamgriddb.com/grid/e98116e8bdf418f44cf7492e3a765768.png) | ✔ |
| No More Heroes 3 | [Image link](https://cdn2.steamgriddb.com/grid/fa4c76a1b029c0b48082787bdc2bcff8.png) | ✔ |
| Just Dance Free Experience | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202509/1518/b261aecaf55267fbba4c3fff32865284c7bd3ce1809219b2.png) | ✔ |
| Just Dance | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202509/1518/b261aecaf55267fbba4c3fff32865284c7bd3ce1809219b2.png) | ✔ |
| DJMAX RESPECT V | [Image link](https://cdn2.steamgriddb.com/grid/3abad52adffb24bc7df8a5d79d076184.png) | ✔ |
| UNBEATABLE | [Image link](https://cdn2.steamgriddb.com/grid/40fc375557d24cdc994771fdcea4774c.png) | ✔ |
| Castlevania: SOTN | [Image link](https://cdn2.steamgriddb.com/icon_thumb/c23497bd62a8f8a0981fdc9cbd3c30d9.png) | ✔ |
| Sonic Generations | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/icon/7d822b455dfe04415f0798e0d2105a13/32/256x256.png) | ✔ |
| SONIC X SHADOW GENERATIONS | [Image link](https://cdn2.steamgriddb.com/grid/5cf3903f2f82b49fc603774ce43d6f57.png) | ✔ |
| Bayonetta | [Image link](https://cdn2.steamgriddb.com/grid/baf6f3d5fa8ec43ae06f7498b41e02d7.jpg) | ✔ |
| BAYONETTA | [Image link](https://cdn2.steamgriddb.com/grid/bba08d79e25596c72ca3de90e3d576a6.jpg) | ✔ |
| Vanquish | [Image link](https://cdn2.steamgriddb.com/grid/66bc488f92ab3ae5b3293136d48572e4.jpg) | ✔ |
| VANQUISH | [Image link](https://cdn2.steamgriddb.com/grid/497a852eb89c112d5279463e92e391ac.png) | ✔ |
| ぷよぷよテトリス2 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202010/1302/ZGFxG5ChTMDDBckd6UdRLzvm.png) | ✔ |
| Puyo Puyo Tetris 2 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202010/0718/AUtNlbgma7fjJwmet5jwwv6R.png) | ✔ |
| ぷよぷよテトリス | [Image link](https://image.api.playstation.com/cdn/JP0177/CUSA01005_00/DsB0VEi0mMS2H1mHJskPnALUGzq9RAeb.png) | ✔ |
| Puyo Puyo Champions | [Image link](https://assets1.ignimgs.com/2019/05/08/puyo-puyo-champions---button-fin-1557346889660.jpg) | ✔ |
| Yakuza 0 | [Image link](https://cdn2.steamgriddb.com/grid/35f0a44eaa1c53f8dac1ed54a587eee6.png) | ✔ |
| Yakuza 0 Director's Cut | [Image link](https://cdn2.steamgriddb.com/grid/a6bc4816f2e37ee701b1f3e175c09932.jpg) | ✔ |
| Yakuza Kiwami | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202508/0800/b180750941d664ac7410bf79b65f4acecbae2ebe02f95807.png) | ✔ |
| Yakuza Kiwami 2 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202511/1905/bf0f377e2aa4f4f349b29e98a0dd87ba1d95fb7fa698c9f3.png) | ✔ |
| Yakuza Kiwami 3 & Dark Ties | [Image link](https://cdn2.steamgriddb.com/grid/fc0da20d3de95e0cdfbc0c89a06c4427.png) | ✔ |
| Yakuza Kiwami 3 & Dark Ties Demo | [Image link](https://cdn2.steamgriddb.com/grid/fc0da20d3de95e0cdfbc0c89a06c4427.png) | ✔ |
| Yakuza 3 Remastered | [Image link](https://cdn2.steamgriddb.com/grid/cc5099363260ba2873896b9577ffe9b1.png) | ✔ |
| Yakuza 4 Remastered | [Image link](https://assets1.ignimgs.com/2019/01/17/yakuza-4---button-fin-1547745887034.jpg) | ✔ |
| Yakuza 5 Remastered | [Image link](https://image.api.playstation.com/vulcan/img/cfn/11307cOudGhg-K4ksDCUANED2jRY2nW6m-uh-dzEtCtpKHO8-kht8msCZC_WfCSphXhQWcUHb-h0mSOXNxMAhfHf0-gyhd8g.png) | ✔ |
| Yakuza 6: The Song of Life | [Image link](https://image.api.playstation.com/cdn/UP0177/CUSA09032_00/7D2jL7YYY0Rp7V9L7UCWH9LEPrWwJARcMxERbrcZxhjGuzqlXsqrkY6N0ybvJxYW.png) | ✔ |
| Yakuza: Like a Dragon | [Image link](https://cdn2.steamgriddb.com/grid/33f75e4fc010c114d63756a5763f7221.png) | ✔ |
| Like a Dragon Gaiden: The Man Who Erased His Name | [Image link](https://cdn2.steamgriddb.com/grid/2552c8ffa6c8e68359ed8e53973df6d8.jpg) | ✔ |
| Like a Dragon: Infinite Wealth | [Image link](https://assets-prd.ignimgs.com/2024/01/04/likedragon-1704407363968.jpg) | ✔ |
| Like a Dragon: Pirate Yakuza in Hawaii | [Image link](https://cdn2.steamgriddb.com/grid/f56d62b3158538d4001788f9d01e240b.png) | ✔ |
| Like a Dragon: Pirate Yakuza in Hawaii Demo | [Image link](https://cdn2.steamgriddb.com/grid/f56d62b3158538d4001788f9d01e240b.png) | ✔ |
| Like a Dragon: Ishin! | [Image link](https://cdn2.steamgriddb.com/grid/1c0aaa1f6a636c0cc81ff26b821acbc7.jpg) | ✔ |
| Like a Dragon: Ishin! Combat Demo | [Image link](https://cdn2.steamgriddb.com/grid/1c0aaa1f6a636c0cc81ff26b821acbc7.jpg) | ✔ |
| Judgment | [Image link](https://cdn2.steamgriddb.com/grid/ee5c8fdd90f1d960bcb2fa94d83fe461.png) | ✔ |
| Lost Judgment | [Image link](https://cdn2.steamgriddb.com/grid/2385c6e3460963b4656737f8cd4b43cd.png) | ✔ |
| Minecraft | [Image link](https://cdn2.steamgriddb.com/grid/9713fc04477ccf52eb7e03f626985ec2.png) | ✔ |
| DayZ | [Image link](https://media.vandal.net/m/20846/dayz-201953013153533_11.jpg) | ✔ |
| eFootball PES 2021 Season Update | [Image link](https://image.api.playstation.com/vulcan/img/rnd/202011/0201/DCT1LwEUb8fXfS2PZfkzXV59.png) | ✔ |
| Halo: Reach | [Image link](https://cdn2.steamgriddb.com/grid/0f70a9878da6d47c03f63c3f87966da0.png) | ✔ |
| FAR CRY6 | [Image link](https://cdn2.steamgriddb.com/icon/712775bacd00b61567ca8eeb605853c8/32/256x256.png) | ✔ |
| Far Cry 4 | [Image link](https://cdn2.steamgriddb.com/grid/ecc1590d3048696e95539450bd231df1.jpg) | ✔ |
| Far Cry 3 | [Image link](https://cdn2.steamgriddb.com/grid/3754eedc3c390ad0f0fc9a5d9f1495d8.jpg) | ✔ |
| Severed Steel | [Image link](https://cdn2.steamgriddb.com/grid/6ee2932dcc38491002435edbde875246.jpg) | ✔ |
| Call of Duty: Modern Warfare | [Image link](https://sm.ign.com/t/ign_latam/cover/c/call-of-du/call-of-duty-modern-warfare_6sub.1024.jpg) | ✔ |
| Fortnite | [Image link](https://cdn2.steamgriddb.com/grid/73541b5f932206b698207da5ff37dd9d.png) | ✔ |
| Call of Duty: Black Ops Cold War | [Image link](https://sm.ign.com/t/ign_es/game/c/call-of-du/call-of-duty-black-ops-cold-war_tsew.1024.jpg) | ✔ |
| Call of Duty: Black Ops Cold War - Xbox Series X\|S | [Image link](https://sm.ign.com/t/ign_es/game/c/call-of-du/call-of-duty-black-ops-cold-war_tsew.1024.jpg) | ✔ |
| Call of Duty: Black Ops 6 | [Image link](https://cdn2.steamgriddb.com/grid/e1bd4152444518ef93749ccebaf9af79.png) | ✔ |
| Call of Duty: Black Ops 7 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202508/2119/8c163e488e9e46b842889e773a8d6807b52f9d0e00b05652.png) | ✔ |
| Battlefield Hardline | [Image link](https://image.api.playstation.com/cdn/UP0006/CUSA00625_00/2I1fQbmQZ0ZYbOVHKcHzxDjrI192JuEQ.png) | ✔ |
| Halo: The Master Chief Collection | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/29b378b88c3798599f78f774efa6c521.jpg) | ✔ |
| Back 4 Blood | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202011/1900/sSZEg1DFAUrfWsA7ltLwpCdu.png) | ✔ |
| Minecraft: Story Mode - Season Two | [Image link](https://assets1.ignimgs.com/2017/08/03/minecraft-story-mode-season-2---button-1501797034951.jpg?width=1024) | ✔ |
| Grand Theft Auto V | [Image link](https://image.api.playstation.com/cdn/UP1004/CUSA00419_00/bTNSe7ok8eFVGeQByA5qSzBQoKAAY32R.png) | ✔ |
| Grand Theft Auto Online | [Image link](https://cdn2.steamgriddb.com/grid/73f62377a5ca54fe993400cd922f7d61.jpg) | ✔ |
| Grand Theft Auto V (Xbox One) | [Image link](https://image.api.playstation.com/cdn/UP1004/CUSA00419_00/bTNSe7ok8eFVGeQByA5qSzBQoKAAY32R.png) | ✔ |
| Grand Theft Auto VI | [Image link](https://cdn2.steamgriddb.com/grid/3319bd862662e4c69e43ad5cacefb9a6.png) | ✔ |
| GTA V | [Image link](https://image.api.playstation.com/cdn/UP1004/CUSA00419_00/bTNSe7ok8eFVGeQByA5qSzBQoKAAY32R.png) | ✔ |
| GTA IV | [Image link](https://www.fayerwayer.com/resizer/4gdSuTwZXtyIze2E34gKL8g45x8=/1024x1024/filters:format(jpg):quality(70)/cloudfront-us-east-1.images.arcpublishing.com/metroworldnews/OXERM3AVUBDQDLUGS7HLPGD3QM.jpg) | ✔ |
| Grand Theft Auto IV | [Image link](https://www.fayerwayer.com/resizer/4gdSuTwZXtyIze2E34gKL8g45x8=/1024x1024/filters:format(jpg):quality(70)/cloudfront-us-east-1.images.arcpublishing.com/metroworldnews/OXERM3AVUBDQDLUGS7HLPGD3QM.jpg) | ✔ |
| Grand Theft Auto: Vice City – The Definitive Edition | [Image link](https://cdn2.steamgriddb.com/grid/cca762db962546b8d218490caa867e93.png) | ✔ |
| Grand Theft Auto: San Andreas – The Definitive Edition | [Image link](https://cdn2.steamgriddb.com/grid/7c91a1a18f90c3c0c1f5d080f8a95a78.png) | ✔ |
| Grand Theft Auto III – The Definitive Edition | [Image link](https://cdn2.steamgriddb.com/grid/cd5bbf03eebfe45f78ec41324738ef05.png) | ✔ |
| Forza Horizon 5 | [Image link](https://cdn2.steamgriddb.com/icon/981ee11c08e460dc540242ee105b5ced/32/512x512.png) | ✔ |
| Halo Infinite | [Image link](https://cdn2.steamgriddb.com/grid/ad3613baccebc39f8d17615c108b34f2.png) | ✔ |
| Borderlands | [Image link](https://media.vandal.net/m/71969/borderlands-edicion-juego-del-ano-201943163663_9.jpg) | ✔ |
| Borderlands: The Pre-Sequel | [Image link](https://cdn2.steamgriddb.com/grid/46bf7091ade9f83f47d621afcae33914.jpg) | ✔ |
| Borderlands 2 | [Image link](https://s01.riotpixels.net/data/60/5c/605c09ad-01eb-4324-a2c9-82013d1f90c9.jpg/cover.borderlands-2.1024x1024.2014-04-24.24.jpg) | ✔ |
| Borderlands 3 | [Image link](https://cdn2.steamgriddb.com/grid/1ecce3079169f13f52ca1e8e698c2ef5.jpg) | ✔ |
| Borderlands 4 | [Image link](https://cdn2.steamgriddb.com/grid/f1f07a94e13f1ddf9f98aecab0b7949a.jpg) | ✔ |
| Tales from the Borderlands | [Image link](https://cdn2.steamgriddb.com/grid/ca5711c3b44536e2de534bf86d742fba.jpg) | ✔ |
| New Tales from the Borderlands | [Image link](https://cdn2.steamgriddb.com/grid/390a7ce4f46c428ad14544fc2a4196fc.png) | ✔ |
| Tiny Tina's Wonderlands | [Image link](https://cdn2.steamgriddb.com/grid/c37cea4a7c8928a9a72f7288e56ced9a.png) | ✔ |
| COD: Advanced Warfare | [Image link](https://wepcgamer.com/wp-content/uploads/2021/10/Call-of-Duty-Ghosts-PC-Version-Full-Game-Setup-Free-Download.jpeg-1-1024x1024.webp) | ✔ |
| Call of Duty: WaW | [Image link](https://assets-prd.ignimgs.com/2022/03/28/codwaw-1648511549298.jpg) | ✔ |
| Call of Duty: World at War | [Image link](https://assets-prd.ignimgs.com/2022/03/28/codwaw-1648511549298.jpg) | ✔ |
| Call of Duty: Black Ops 4 | [Image link](https://assets1.ignimgs.com/2018/10/10/call-of-duty-black-ops-4---button-fin-1539211957163.jpg) | ✔ |
| Superliminal | [Image link](https://cdn2.steamgriddb.com/grid/ba4c9d41e1d28a6d43143de56c2074f7.png) | ✔ |
| YouTube | [Image link](https://upload.anarchyisland.gg/raw/Youtube%20Icon.png?compress=false) | ✔ |
| Max | [Image link](https://assets-prd.ignimgs.com/2022/09/22/service-hbo-max-1663819764492.jpg) | ✔ |
| Blu-ray Player | [Image link](https://movies-b26f.kxcdn.com/wp-content/uploads/2023/03/blur-ray-disc-logo-large-bbb-5893a7b43df78caebcea02a0-1024x1024.jpg) | ✔ |
| Spectrum TV | [Image link](https://pbs.twimg.com/media/FSghKvmXIAEjDMN.jpg) | ✔ |
| Apple Music \| Xbox | [Image link](https://cdn2.steamgriddb.com/grid/1e626d57ebcaa72d38390d09c1c1d1f2.png) | ✔ |
| Apple Music | [Image link](https://cdn2.steamgriddb.com/grid/1e626d57ebcaa72d38390d09c1c1d1f2.png) | ✔ |
| Apple TV \| Xbox | [Image link](https://cdn2.steamgriddb.com/grid/38b1e6cbbdb6524a5f2da3199f194347.png) | ✔ |
| Apple TV | [Image link](https://cdn2.steamgriddb.com/grid/38b1e6cbbdb6524a5f2da3199f194347.png) | ✔ |
| Crunchyroll | [Image link](https://assets-prd.ignimgs.com/2022/09/22/service-crunchyroll-1663819467267.jpg) | ✔ |
| Twitch | [Image link](https://is1-ssl.mzstatic.com/image/thumb/Purple116/v4/bc/bd/0b/bcbd0b7f-393a-e861-1540-c69794ad981a/TwitchAppIcon-0-1x_U007emarketing-0-7-0-0-85-220-0.png/1024x1024.jpg) | ✔ |
| Hulu | [Image link](https://assets-prd.ignimgs.com/2022/09/22/service-hulu-1663828348772.jpg) | ✔ |
| Spotify Xbox - Music and Podcasts | [Image link](https://is1-ssl.mzstatic.com/image/thumb/Purple126/v4/1f/85/04/1f85048c-e420-06fb-ec42-a1048fd3506b/AppIcon-0-0-1x_U007emarketing-0-6-0-0-85-220.png/1024x1024.jpg) | ✔ |
| VLC UWP | [Image link](https://images-eds-ssl.xboxlive.com/image?url=4rt9.lXDC4H_93laV1_eHHFT949fUipzkiFOBH3fAiZZUCdYojwUyX2aTonS1aIwMrx6NUIsHfUHSLzjGJFxxiJK_HEPrjdesdyeQIKBd8CoiFrgY4r.ZkWqv.BA5Ada9hOspX.JXdTZc317jZzDuPJwizLoQfyhPuJ4J9LdU9k-&format=source) | ✔ |
| Microsoft Edge | [Image link](https://cdn2.steamgriddb.com/grid/a3103498620c4e279cdbed83fb95b728.png) | ✔ |
| VALORANT | [Image link](https://cdn2.steamgriddb.com/grid/772d0b9b41697908538a83496f2925e7.png) | ✔ |
| Genshin Impact | [Image link](https://cdn2.steamgriddb.com/grid/42de707e3e52a0b8345bbc985af0060b.png) | ✔ |
| Zenless Zone Zero | [Image link](https://cdn2.steamgriddb.com/grid/9a312e8ee540ea13780981af9ee65646.png) | ✔ |
| COD: Black Ops II | [Image link](http://s01.riotpixels.net/data/fd/25/fd25444d-d9a1-43b7-9a20-04644ee26432.jpg/cover.call-of-duty-black-ops-2.1024x1024.2014-04-24.133.jpg) | ✔ |
| Call of Duty: Black Ops | [Image link](https://assets-prd.ignimgs.com/2021/12/30/call-of-duty-black-ops-1-button-1640898530662.jpg) | ✔ |
| Battlefield 4 | [Image link](https://image.api.playstation.com/cdn/UP0006/CUSA00110_00/VaulrBDwbGorU7Ykfjg5sNrJ5X9resKm.png) | ✔ |
| Battlefield V | [Image link](https://cdn2.steamgriddb.com/grid/8efda667f3acb87f8d123b7776554c07.jpg) | ✔ |
| Battlefield 6 | [Image link](https://cdn2.steamgriddb.com/grid/d84b48a9b46983c717306735294a3e4d.png) | ✔ |
| Battlefield REDSEC | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202510/2716/5599acd4df8baec242c78b32db34c9cedd4e9580a55da089.png) | ✔ |
| Portal: Still Alive | [Image link](https://static.pepper.pl/threads/raw/ob93V/664436_1/re/1024x1024/qt/60/664436_1.jpg) | ✔ |
| Portal 2 | [Image link](http://s01.riotpixels.net/data/b5/cf/b5cfe10d-7290-4bcb-a89d-e5d0e07b89f4.jpg/cover.portal-2.1024x1024.2014-04-24.1116.jpg) | ✔ |
| Xbox 360 Dashboard | [Image link](https://i.ibb.co/T8d9YQC/IMG-20210506-154930.png) | ✔ |
| Microsoft Store | [Image link](https://images-wixmp-ed30a86b8c4ca887773594c2.wixmp.com/i/bce61c2d-f08e-4cff-ab33-6360bdffd6e8/dekbb3k-48b3ab56-b50e-4752-99ee-5e5f849d605f.png) | ✔ |
| PDP Control Hub | [Image link](https://m.media-amazon.com/images/I/61Eg5ytuoBL._AC_UF1000,1000_QL80_.jpg) | ✔ |
| COD: Black Ops III | [Image link](https://www.fayerwayer.com/resizer/c8Gerb7mPyaUHbRuaoQGp8MmBas=/1024x1024/filters:format(jpg):quality(70)/cloudfront-us-east-1.images.arcpublishing.com/metroworldnews/UEIX54ZOIRFL3KXN7LCM5TDRN4.jpg) | ✔ |
| Halo 5: Guardians | [Image link](https://cdn2.steamgriddb.com/grid/b3db884cef9edfad43681cc20d3d884d.png) | ✔ |
| PUBG: BATTLEGROUNDS | [Image link](https://cdn2.steamgriddb.com/grid/ce373f7039cec2f340c3cc79424f1fca.png) | ✔ |
| Mass Effect | [Image link](https://cdn2.steamgriddb.com/grid/d5c237592a187a55a62436db1e1b1e61.png) | ✔ |
| Mass Effect 2 | [Image link](https://cdn2.steamgriddb.com/grid/08c795b843a9fdcadb684139ad586622.jpg) | ✔ |
| Mass Effect 3 | [Image link](https://cdn2.steamgriddb.com/grid/0d6d2c18339affad5ff919de35734236.png) | ✔ |
| Mass Effect: Andromeda | [Image link](https://cdn2.steamgriddb.com/grid/5b2d40deb3f6e982cd1f5d53790ea7ec.jpg) | ✔ |
| Mass Effect Legendary Edition | [Image link](https://cdn2.steamgriddb.com/grid/2ace71f2144ce59faec739e08603d4d3.jpg) | ✔ |
| LIMBO | [Image link](https://cdn2.steamgriddb.com/grid/91ae50d539e53a0c72eccd6ec1a55b66.jpg) | ✔ |
| INSIDE | [Image link](https://cdn2.steamgriddb.com/grid/51eac99551f4fa89da93f217a521f007.jpg) | ✔ |
| Firewatch | [Image link](https://cdn2.steamgriddb.com/grid/f3e34b1ad8a9a285039d400e6dfc86cc.jpg) | ✔ |
| Dying Light | [Image link](https://cdn2.steamgriddb.com/grid/fc7fc726ca255b6d2e10b76071e51972.png) | ✔ |
| Minecraft: Xbox 360 Edition | [Image link](https://cdn2.steamgriddb.com/grid/fa0ab781087a90e49e44b3814fb701ea.png) | ✔ |
| Marvel's Guardians of the Galaxy | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202106/0215/Pw9cWnyqkix3EoCOGqrN1cgN.png) | ✔ |
| Assassin's Creed Valhalla | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202008/1318/8XGEPtD1xoasK0FYkYNcCn1z.png) | ✔ |
| Dante's Inferno | [Image link](https://ovallcorners.files.wordpress.com/2011/04/18-dantes-inferno.jpg) | ✔ |
| Call Of Duty: Modern Warfare 2 | [Image link](https://cdn2.steamgriddb.com/grid/0cee28d807acc0fa495ac258fcb2109e.png) | ✔ |
| World War Z | [Image link](https://image.api.playstation.com/cdn/EP2609/CUSA13930_00/J9XHymEJeB00qNdIsGHO4PgizJJ7Gabi8VsmlJSYaUT3srBYDyH88Hulr7NkX4Vt.png?w=1024&thumb=false) | ✔ |
| Hellblade: Senua's Sacrifice | [Image link](https://media.vandal.net/m/25566/hellblade-senuas-sacrifice-201787132929_6.jpg) | ✔ |
| FIFA 22 [XB1] | [Image link](https://image.api.playstation.com/vulcan/img/rnd/202111/0822/YiFF5Xkljek03HhUJa4gic1Y.png) | ✔ |
| Fall Guys | [Image link](https://cdn2.steamgriddb.com/grid/1d6c749ed54c336af7ffc21659122d6a.png) | ✔ |
| Fall Guys: Ultimate Knockout | [Image link](https://cdn2.steamgriddb.com/grid/1d6c749ed54c336af7ffc21659122d6a.png) | ✔ |
| Stumble Guys | [Image link](https://cdn2.steamgriddb.com/grid/eae7e6b10447faa61ded3859297594d5.png) | ✔ |
| Battlefield: Bad Company | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/thumb/a1323f274f0b46c069ea4ddd4fa56a76.jpg) | ✔ |
| Battlefield Bad Company 2 | [Image link](https://cdn2.steamgriddb.com/grid/535930dfb6b351001869d2cf9ee07833.jpg) | ✔ |
| Skyrim | [Image link](https://freesvg.org/img/skyrim.png) | ✔ |
| Conker: Live and Reloaded | [Image link](https://cdn2.steamgriddb.com/grid/596f6e834f2569ec81adc2fb6798f453.png) | ✔ |
| Forza Horizon | [Image link](https://static.wikia.nocookie.net/forzamotorsport/images/3/3d/FH1_Boxart.jpg/revision/latest/top-crop/width/1024/height/1024) | ✔ |
| Forza Motorsport 3 | [Image link](https://vectorseek.com/wp-content/uploads/2023/07/Forza-Motorsport-3-Logo-Vector.jpg) | ✔ |
| Forza Motorsport 4 | [Image link](https://cdn2.steamgriddb.com/icon_thumb/bc060de03aa94c7edf5e6b4f1755c1f0.png) | ✔ |
| Far Cry 5 | [Image link](https://image.api.playstation.com/cdn/UP0001/CUSA05904_00/IKYAgcRh0k3IOklJSDoNBTk5t5MSm7KE.png) | ✔ |
| Netflix | [Image link](https://upload.wikimedia.org/wikipedia/commons/f/ff/Netflix-new-icon.png) | ✔ |
| Assassin's Creed Origins | [Image link](https://image.api.playstation.com/cdn/EP0001/CUSA05625_00/6OhEbwPSI4Vy8AtS8PgP1jVxQLVvTmX7.png) | ✔ |
| Watch Dogs: Legion | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202007/0217/OX5mEmwgRPeSQrhGFU3n4moZ.png) | ✔ |
| Call of Duty: Vanguard | [Image link](https://media.vandal.net/m/105263/call-of-duty-vanguard-202111821165339_1.jpg) | ✔ |
| Call of Duty: Vanguard - Xbox Series X\|S | [Image link](https://media.vandal.net/m/105263/call-of-duty-vanguard-202111821165339_1.jpg) | ✔ |
| Cyberpunk 2077 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202111/3013/cKZ4tKNFj9C00giTzYtH8PF1.png) | ✔ |
| Gears of War | [Image link](http://lmk.tdgalea.co.uk/share/Photography/Gaming/Box%20Art/Gears%20of%20War/Gears1.png) | ✔ |
| Gears of War 2 | [Image link](http://lmk.tdgalea.co.uk/share/Photography/Gaming/Box%20Art/Gears%20of%20War/Gears2.png) | ✔ |
| Gears of War 3 | [Image link](https://cdn2.steamgriddb.com/grid/91deaef164356d6d62478eceb9afaa6b.png) | ✔ |
| Gears of War: Judgment | [Image link](http://lmk.tdgalea.co.uk/share/Photography/Gaming/Box%20Art/Gears%20of%20War/Judgment.png) | ✔ |
| Gears of War: Ultimate Edition | [Image link](http://lmk.tdgalea.co.uk/share/Photography/Gaming/Box%20Art/Gears%20of%20War/Ultimate%20Edition.png) | ✔ |
| Gears of War 4 | [Image link](http://lmk.tdgalea.co.uk/share/Photography/Gaming/Box%20Art/Gears%20of%20War/Gears4.png) | ✔ |
| Gears 5 | [Image link](https://cdn2.steamgriddb.com/grid/dbbfa43eef839542428b19391b87eb74.png) | ✔ |
| Gears of War: Reloaded | [Image link](https://cdn2.steamgriddb.com/grid/327ad38c367ff613e62653f9ccce322e.jpg) | ✔ |
| Gears of War: E-Day | [Image link](https://assets-prd.ignimgs.com/2026/06/07/eday-1780856237669.jpg) | ✔ |
| Gears of War: E-Day Multiplayer Beta | [Image link](https://assets-prd.ignimgs.com/2026/06/07/eday-1780856237669.jpg) | ✔ |
| OMORI | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202206/1601/1agbi2hbB4vbYexXSqWm94jx.png) | ✔ |
| Warframe | [Image link](https://cdn2.steamgriddb.com/grid/b49abed4deacc76ce59f5ce9173acece.jpg) | ✔ |
| Modern Warfare | [Image link](https://assets-prd.ignimgs.com/2022/03/28/cod4-1648511386228.jpg) | ✔ |
| Call of Duty 4 | [Image link](https://assets-prd.ignimgs.com/2022/03/28/cod4-1648511386228.jpg) | ✔ |
| Modern Warfare 2 | [Image link](https://cdn2.steamgriddb.com/grid/0cee28d807acc0fa495ac258fcb2109e.png) | ✔ |
| Modern Warfare 3 | [Image link](https://cdn2.steamgriddb.com/grid/5e6d342c2d5e35f55898cd03ba902c25.jpg) | ✔ |
| DanceDanceRevolution | [Image link](https://cdn2.steamgriddb.com/grid/1f53ae4e0c9d5632959175b27e50cf56.jpg) | ✔ |
| DDR Universe | [Image link](https://cdn2.steamgriddb.com/grid/8b6624e3f25e84cd1fe8c3a5b4e13459.png) | ✔ |
| DDR Universe 2 | [Image link](https://cdn2.steamgriddb.com/grid/ee18b02f6636099fe2476e6771236e64.png) | ✔ |
| DDR Universe 3 | [Image link](https://www.giantbomb.com/a/uploads/square_small/8/87790/2280571-box_ddru3.png) | ✔ |
| DanceMasters/Evolution | [Image link](https://assets-prd.ignimgs.com/2022/03/16/dancemasters-1647405437944.jpg) | ✔ |
| Alan Wake | [Image link](https://www.fayerwayer.com/resizer/Yt2iJrPyX_DDbKee1DLMx6xd4gI=/1024x1024/filters:format(jpg):quality(70)/cloudfront-us-east-1.images.arcpublishing.com/metroworldnews/CK52GYCGURFHPP6FL2MURVNQNU.jpg) | ✔ |
| Kinect Adventures! | [Image link](https://assets-prd.ignimgs.com/2022/02/07/kinectadventures-sq1-1644265943035.jpg) | ✔ |
| Kinect Sports | [Image link](https://assets-prd.ignimgs.com/2022/02/07/kinectsports-sq-1644266059534.jpg) | ✔ |
| Kinect Sports: Season Two | [Image link](https://assets-prd.ignimgs.com/2022/03/14/kinectsports-1647287133102.jpg) | ✔ |
| NEED FOR SPEED MOST WANTED | [Image link](https://cdn2.steamgriddb.com/grid/eaa34279de6b20cc33e12bb150f0f32e.jpg) | ✔ |
| Terraria - Xbox 360 Edition | [Image link](https://cdn2.steamgriddb.com/grid/bbbcc91f3c7288fd9233caf509fc4189.jpg) | ✔ |
| Terraria | [Image link](https://cdn2.steamgriddb.com/grid/bbbcc91f3c7288fd9233caf509fc4189.jpg) | ✔ |
| Call of Duty: Ghosts | [Image link](https://image.api.playstation.com/cdn/EP0002/CUSA00025_00/IUeXkREOFg6l0BCgYUe4DxCSlryK8iPT.png) | ✔ |
| Dead Space 3 | [Image link](https://i.gadgets360cdn.com/products/large/460509-dead-space-3-ultimate-edition-playstation-3-front-cover-1000x1000-1656405233.jpeg) | ✔ |
| Dead Space 2 | [Image link](https://cdn2.steamgriddb.com/grid/db9479550af49e4214af583bf0816551.png) | ✔ |
| Dead Space (2008) | [Image link](https://cdn2.steamgriddb.com/grid/eeb96dcdd636b95cd52a322e7c9f48fa.png) | ✔ |
| Dead Space | [Image link](https://cdn2.steamgriddb.com/grid/f01c34449487c0bd1ea4a8625fffa09c.jpg) | ✔ |
| South of Midnight | [Image link](https://cdn2.steamgriddb.com/grid/1e443cc2708fc151dbf3763a8157336b.jpg) | ✔ |
| Diablo III | [Image link](https://cdn2.steamgriddb.com/grid/9a3837e40220349d37b9825786cc92dc.png) | ✔ |
| Peggle 2 | [Image link](https://assets-prd.ignimgs.com/2022/03/18/peggle2-1647580639839.jpg) | ✔ |
| Trials Fusion | [Image link](https://assets-prd.ignimgs.com/2022/03/13/trialsfusion-1647197679497.jpg) | ✔ |
| A Plague Tale: Requiem | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202106/1717/xIQOO3Mo5YMnIm81qkH3y5kJ.png) | ✔ |
| Persona 5 Royal | [Image link](https://assets1.ignimgs.com/2020/02/14/persona-5-royal---button-fin-1581716582492.jpg) | ✔ |
| Persona 5 Tactica | [Image link](https://cdn2.steamgriddb.com/grid/47ce171bd402ba62107de9e9007b193d.png) | ✔ |
| Tom Clancy's Rainbow Six Siege | [Image link](https://sm.ign.com/t/ign_es/game/r/rainbow-si/rainbow-six-siege_d2b2.1024.jpg) | ✔ |
| Tom Clancy's Rainbow Six Siege X | [Image link](https://cdn2.steamgriddb.com/grid/751e6221ef6d33dfe30b89e52ca12fb4.png) | ✔ |
| Tom Clancy's Rainbow Six Extraction | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202110/2613/dAX4bUiYtNYZRkK3TcOphTeO.png) | ✔ |
| ROBLOX | [Image link](https://assets-prd.ignimgs.com/2022/03/01/roblox-sq-1646155371025.jpg) | ✔ |
| TEKKEN TAG 2 | [Image link](https://assets-prd.ignimgs.com/2022/03/08/tekkentag2-1646766836349.jpg) | ✔ |
| TEKKEN TAG TOURNAMENT 2 | [Image link](https://assets-prd.ignimgs.com/2022/03/08/tekkentag2-1646766836349.jpg) | ✔ |
| TEKKEN 6 | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/0cbcc379a81888055b068e7cd194d786.png) | ✔ |
| Tekken 7 | [Image link](https://image.api.playstation.com/cdn/UP0700/CUSA05972_00/4yfeeKKfJdD5WzDQsoiM3xrcqPlpDLm7.png) | ✔ |
| TEKKEN 8 | [Image link](https://cdn2.steamgriddb.com/grid/0d2f3ecb750f115e8660110f09d63ce4.png) | ✔ |
| Hydro Thunder | [Image link](https://assets-prd.ignimgs.com/2022/06/18/hydrothunder-1655580743040.jpg) | ✔ |
| NINJA GAIDEN | [Image link](https://cdn2.steamgriddb.com/grid/15647da261a82b53d8e4919d9b4b110b.png) | ✔ |
| Ninja Gaiden Black | [Image link](https://cdn2.steamgriddb.com/grid/1cc7ea47a20322422b32cd3194eccd2e.png) | ✔ |
| NINJA GAIDEN Σ | [Image link](https://cdn2.steamgriddb.com/grid/5b0f6f593bc178ecd4dca2367909ce6d.jpg) | ✔ |
| NINJA GAIDEN II | [Image link](https://cdn2.steamgriddb.com/grid/9a1b7d042a1476ae65145a7e9536b350.png) | ✔ |
| NINJA GAIDEN 2 Black | [Image link](https://cdn2.steamgriddb.com/grid/d3b366f8e76c756ca5272549fd19ab01.png) | ✔ |
| NINJA GAIDEN Σ2 | [Image link](https://cdn2.steamgriddb.com/grid/5b1dba012d4bd95c54a07fa63445eceb.jpg) | ✔ |
| Ninja Gaiden III | [Image link](https://cdn2.steamgriddb.com/grid/b64bae5500d62e73b669cd3ad863ee2d.png) | ✔ |
| NINA GAIDEN 3: RE | [Image link](https://cdn2.steamgriddb.com/grid/63ff8c6cbeef23aa9927ca4c08f63f56.jpg) | ✔ |
| NINA GAIDEN 3: Razor's Edge | [Image link](https://cdn2.steamgriddb.com/grid/f396731d83040949f8033cd9c40d56ea.jpg) | ✔ |
| NINJA GAIDEN 4 | [Image link](https://cdn2.steamgriddb.com/grid/8b0cb989487fb88dea63d7697b4f9d28.jpg) | ✔ |
| NINJA GAIDEN: Raebound | [Image link](https://assets-prd.ignimgs.com/2024/12/13/ragebound-1734068080498.jpg) | ✔ |
| Call of Duty: Modern Warfare II | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202205/2800/W5uSEsW7yefCNTHatS03v5q7.png) | ✔ |
| ZOE HD | [Image link](https://cdn2.steamgriddb.com/icon/8d297a658bd8918ca2428789005950df/32/256x256.png) | ✔ |
| Lost Odyssey | [Image link](https://assets-prd.ignimgs.com/2022/01/07/lost-odyssey-button-crop-1641596251636.jpg) | ✔ |
| Blue Dragon | [Image link](https://rhythmverse.co/assets/album_art/e/eternity-19191.png) | ✔ |
| Hi-Fi RUSH | [Image link](https://sm.ign.com/ign_latam/cover/h/hi-fi-rush/hi-fi-rush_43et.jpg) | ✔ |
| Persona 3 Portable | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/icon/f2e84d98d6dc0c7acd56b40509355666/32/256x256.png) | ✔ |
| Persona 4 Golden | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/icon_thumb/ecb565cd82de68494c294dc8d4b419a0.png) | ✔ |
| Mortal Shell: Enhanced Edition | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/icon/17b65afe58c49edc1bdd812c554ee3bb/32/256x256.png) | ✔ |
| Monster Hunter Rise | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/icon/faa453efde4ac6a36849ba381feb9e87/32/256x256.png) | ✔ |
| MONSTER HUNTER: WORLD | [Image link](https://cdn2.steamgriddb.com/grid/ad0c17a89c56731630582f6a2b95c044.png) | ✔ |
| Monster Hunter Wilds | [Image link](https://cdn2.steamgriddb.com/grid/b3b029333d503e2239efc9dfe164de78.png) | ✔ |
| Monster Hunter Wilds Beta test | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202410/1506/b0a0c6242eac82f717e7bfb36b225e747112f19dfc187f00.png) | ✔ |
| Doom Eternal | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202010/0114/ERNPc4gFqeRDG1tYQIfOKQtM.png) | ✔ |
| Atomic Hearth | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202209/2815/SSru3b0CYWviMXfW6bYgaWlX.png) | ✔ |
| FIFA 23 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202301/0312/TwxvAAWgqCrFC3y73VPZUS7m.png) | ✔ |
| Destiny 2 | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/thumb/dbd70841dd7997b1af1fa9ac1f4cf969.jpg) | ✔ |
| Call of Duty: Infinite Warfare | [Image link](https://image.api.playstation.com/cdn/EP0002/CUSA05282_00/JhIXa8se54KKNhggEahiO0Oz78IITOGF.png) | ✔ |
| DEAD OR ALIVE 1 Ultimate | [Image link](https://i.imgur.com/WA3VPTS.png) | ✔ |
| DEAD OR ALIVE 2 Ultimate | [Image link](https://i.imgur.com/CJKFobH.png) | ✔ |
| Dead or Alive 3 | [Image link](https://assets-prd.ignimgs.com/2022/05/04/doa3-1651685752417.jpg) | ✔ |
| DEAD OR ALIVE 4 | [Image link](https://assets-prd.ignimgs.com/2022/11/25/doa4-1669406347926.jpg) | ✔ |
| Dead or Alive 5 | [Image link](https://cdn2.steamgriddb.com/grid/9bf4282eb2d98c22bed8683ee6e591d0.jpg) | ✔ |
| DOA5 Ultimate | [Image link](https://cdn2.steamgriddb.com/grid/f07d6785a6930875460c64a46ff41ced.jpg) | ✔ |
| DOA5 Last Round | [Image link](https://cdn2.steamgriddb.com/grid/8c133ffc5b43bd169de84a85e0b551ee.png) | ✔ |
| DEAD OR ALIVE 5 Last Round: Core Fighters | [Image link](https://image.api.playstation.com/cdn/UP4108/CUSA01627_00/8b3eVINuTJf6y47a98THfkEtiuB1zs0u.png) | ✔ |
| DEAD OR ALIVE 6: Core Fighters | [Image link](https://image.api.playstation.com/cdn/UP4108/CUSA12152_00/suTiUywgfKg7QS6lnU497q1W98KWbIae.png) | ✔ |
| DEAD OR ALIVE 6 | [Image link](https://cdn2.steamgriddb.com/grid/8f722a6f8129944c85904130611bd1f4.jpg) | ✔ |
| DEAD OR ALIVE 6 Last Round | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202601/2618/885e371b422fb13d08411637c450864789fb42d9243bc760.png) | ✔ |
| DEAD OR ALIVE 6 Last Round: Core Fighters | [Image link](https://cdn2.steamgriddb.com/grid/311d49a40545086c9c4f02782e5e84da.png) | ✔ |
| Left 4 Dead | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/c97223bc53a281ac2baafc64908e824b.png) | ✔ |
| Left 4 Dead 2 | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/5ec59bc90d6605a2c1c6af6d997ea344.png) | ✔ |
| The Orange Box | [Image link](https://static-pepper.dealabs.com/threads/raw/CsIXi/2525718_1/re/1024x1024/qt/60/2525718_1.jpg) | ✔ |
| Saints Row | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/e22e151b3e1b1e5693bac710f9ad81b8.png) | ✔ |
| Saints Row 2 | [Image link](https://assets-prd.ignimgs.com/2022/01/07/saints-row-2-button-1641597906385.jpg) | ✔ |
| Saints Row: The Third | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/3ff73960b627328f420342541cf4fa68.png) | ✔ |
| Saints Row: The Third Remastered | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202105/1110/OwxZcWTSQshQNCS8n3M1dm25.png) | ✔ |
| Saints Row IV | [Image link](https://i.ebayimg.com/images/g/EW4AAOSwj51jNWUe/s-l1600.jpg) | ✔ |
| Saints Row IV: Re-Elected | [Image link](https://image.api.playstation.com/cdn/UP2047/CUSA01164_00/nhM6vndQ0hzEwA6FKh99Kjq9ILNaQ8tm.png) | ✔ |
| Saints Row: Gat out of Hell | [Image link](https://assets-prd.ignimgs.com/2022/01/07/saints-row-iv-gat-out-of-hell-button-1641598025730.jpg) | ✔ |
| METRO 2033 Redux (XBOX One) | [Image link](https://cdn2.steamgriddb.com/grid/7402ff161b0a02dac38cf6bd80a93f4a.jpg) | ✔ |
| METRO 2033 Redux | [Image link](https://cdn2.steamgriddb.com/grid/7402ff161b0a02dac38cf6bd80a93f4a.jpg) | ✔ |
| Metro 2033 | [Image link](https://cdn2.steamgriddb.com/grid/fd6c410fe151ccb2800af508f8057a36.jpg) | ✔ |
| METRO Last Light Redux (XBOX One) | [Image link](https://cdn2.steamgriddb.com/grid/98409650a61cb015aff8e4e7abae140a.jpg) | ✔ |
| Metro Last Light Redux | [Image link](https://cdn2.steamgriddb.com/grid/98409650a61cb015aff8e4e7abae140a.jpg) | ✔ |
| Metro: Last Light | [Image link](https://cdn2.steamgriddb.com/grid/f60356af2e52e8399641513fdb6c08c0.png) | ✔ |
| METRO Exodus | [Image link](https://cdn2.steamgriddb.com/grid/dcc6eb2145ef8a8f576cb97b62e79359.png) | ✔ |
| METRO 2039 | [Image link](https://cdn2.steamgriddb.com/grid/9eb818a4051bc5388c7d4a315cedd8a4.png) | ✔ |
| ULTRA STREETFIGHTER IV | [Image link](https://image.api.playstation.com/cdn/UP9012/CUSA01846_00/bfVn55KvgbaZp7GKHm6VkNoq6EiHqFjF.png) | ✔ |
| SUPER STREETFIGHTER IV ARCADE EDITION | [Image link](https://images.stopgame.ru/games/logos/12365/super_street_fighter_4_arcade_edition-square.jpg) | ✔ |
| STREET FIGHTER IV | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/dd32d86c8120238307307260fe0d81bd.png) | ✔ |
| STREETFIGHTER X TEKKEN | [Image link](https://cdn2.steamgriddb.com/grid/68149192ab2ce5cd375a6e0e0c06f2dc.png) | ✔ |
| Street Fighter 6 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202211/1407/XFU0aPBvtm3W2od1ZvhByAOv.png) | ✔ |
| SF3: Online Edition | [Image link](https://assets1.ignimgs.com/2019/01/18/stret-fighter-iii-third-strike-online---button-1547852624330.jpg) | ✔ |
| Darkstalkers Ressurection | [Image link](https://cdn2.steamgriddb.com/grid/ff9966923417df057cc0cbcdda667d71.png) | ✔ |
| Catherine | [Image link](https://assets1.ignimgs.com/2019/01/10/catherine---button-1547161850707.jpg) | ✔ |
| Call of Duty: Modern Warfare Remastered | [Image link](https://image.api.playstation.com/cdn/UP0002/CUSA03522_00/t7SHaSjuUXFZ3VHl6U4FuSFrDMtkOIyP.png) | ✔ |
| Cuphead | [Image link](https://miro.medium.com/v2/resize:fit:1400/0*H9w4geSiKvbM3GM2.png) | ✔ |
| Killer Instinct | [Image link](https://games-b26f.kxcdn.com/wp-content/uploads/2016/12/killer-instinct-1024x1024.jpg) | ✔ |
| Rare Replay | [Image link](https://assets-prd.ignimgs.com/2022/03/14/rarereplay-1647222210920.jpg) | ✔ |
| SONIC UNLEASHED | [Image link](https://assets-prd.ignimgs.com/2022/01/21/image-sonic-1-1642735809327.jpg) | ✔ |
| SONIC THE HEDGEHOG | [Image link](https://cdn2.steamgriddb.com/grid/b685a99bc37fc3461bff5d878f8a1fe2.png) | ✔ |
| SONIC FREE RIDERS | [Image link](https://cdn2.steamgriddb.com/grid/9225fcf7648e0bc72c9fbc499e09938b.png) | ✔ |
| SEGA Superstars Tennis | [Image link](https://cdn2.steamgriddb.com/grid/59336df88e79656b6003bdbe2da2bf1e.png) | ✔ |
| KOF98UM | [Image link](https://cdn2.steamgriddb.com/grid/f0f3c0a2e88baabec7eee2ac431aa682.png) | ✔ |
| KOF2002UM | [Image link](https://cdn2.steamgriddb.com/grid/6d9dc06779a789a78ff9f44168213313.jpg) | ✔ |
| Counter-Strike: GO | [Image link](https://assets-prd.ignimgs.com/2021/12/30/counter-strike-global-offensive-button-1640896165989.jpg) | ✔ |
| Shadows of the Damned | [Image link](https://assets-prd.ignimgs.com/2022/04/17/sotd51-1650159532451.jpg) | ✔ |
| LOLLIPOP CHAINSAW | [Image link](https://assets-prd.ignimgs.com/2022/04/22/lollipopchainsaw-1650671944003.jpg) | ✔ |
| Disney+ | [Image link](https://assets-prd.ignimgs.com/2022/09/22/service-disney-plus-1663831239344.jpg) | ✔ |
| Prime Video | [Image link](https://play-lh.googleusercontent.com/VojafVZNddI6JvdDGWFrRmxc-prrcInL2AuBymsqGoeXjT4f9sv7KnetB-v3iLxk_Koi) | ✔ |
| Amazon Instant Video | [Image link](https://play-lh.googleusercontent.com/VojafVZNddI6JvdDGWFrRmxc-prrcInL2AuBymsqGoeXjT4f9sv7KnetB-v3iLxk_Koi) | ✔ |
| Xbox Avatar Editor | [Image link](https://store-images.s-microsoft.com/image/apps.16141.13510798887611042.610ae026-cc3d-4b4e-9044-1b8721988d93.c281cd26-66dc-4ed3-a811-c0fe1217ed11) | ✔ |
| Xbox Original Avatars | [Image link](https://static.wikia.nocookie.net/xbox/images/e/e4/Xbox_Original_Avatars_App_Icon.png/revision/latest?cb=20220603100736) | ✔ |
| Ubisoft Club | [Image link](https://cdn2.steamgriddb.com/icon/bf31cf91a25a954107b264332a7ca548/32/512x512.png) | ✔ |
| Ubisoft Connect | [Image link](https://cdn2.steamgriddb.com/icon/bf31cf91a25a954107b264332a7ca548/32/512x512.png) | ✔ |
| Rocket League | [Image link](https://upload.wikimedia.org/wikipedia/commons/e/e0/Rocket_League_coverart.jpg) | ✔ |
| Skate 3 | [Image link](https://cdn2.steamgriddb.com/grid/200c1f6ed0eb22bf43a5a7de97f185ac.jpg) | ✔ |
| Minecraft Dungeons | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/a9f2861cf82efebf18f83d9ce721a576.png) | ✔ |
| Minecraft Legends | [Image link](https://cdn2.steamgriddb.com/grid/0576bce3ca971dfd913c582a14945d96.png) | ✔ |
| Tetris Effect: Connected | [Image link](https://image.api.playstation.com/vulcan/img/rnd/202108/0922/btyvYPfAuS53lkGbeK8ZaWzN.png) | ✔ |
| Stardew Valley | [Image link](https://image.api.playstation.com/cdn/UP2456/CUSA06840_00/0WuZecPtRr7aEsQPv2nJqiPa2ZvDOpYm.png) | ✔ |
| Rust | [Image link](https://upload.anarchyisland.gg/raw/Rust%20Icon.png?compress=false) | ✔ |
| Rust Console Edition - Public Test Branch | [Image link](https://upload.anarchyisland.gg/raw/Rust%20PTB%20Icon.png?compress=false) | ✔ |
| Among Us | [Image link](https://image.api.playstation.com/vulcan/img/rnd/202107/0115/D5IIJwm65MLMPENwWzzO7rjd.png) | ✔ |
| Dead by Daylight: Special Edition | [Image link](https://upload.anarchyisland.gg/raw/DBD%20Icon.png?compress=false) | ✔ |
| Battlefield 2042 Xbox Series X\|S | [Image link](https://upload.anarchyisland.gg/raw/Battlefield%202042%20Icon.png?compress=false) | ✔ |
| Battlefield 2042 Xbox One | [Image link](https://upload.anarchyisland.gg/raw/Battlefield%202042%20Icon.png?compress=false) | ✔ |
| FragPunk | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202605/2107/c54719eec49a322d8d9caa932aead91b8aa6020efb130fed.png) | ✔ |
| Delta Force | [Image link](https://cdn2.steamgriddb.com/grid/43b1df85016011821950e2826b082fa9.png) | ✔ |
| Overwatch 2 | [Image link](https://upload.anarchyisland.gg/raw/Overwatch%202%20Icon.png?compress=false) | ✔ |
| Sea of Thieves 2023 Edition | [Image link](https://upload.anarchyisland.gg/raw/SoT%20Icon.jpeg?compress=false) | ✔ |
| Redfall | [Image link](https://upload.anarchyisland.gg/raw/Redfall%20Icon.jpg?compress=false) | ✔ |
| Red Dead Redemption 2 | [Image link](https://upload.anarchyisland.gg/raw/RDR%202%20Icon.jpeg?compress=false) | ✔ |
| Insurgency: Sandstorm | [Image link](https://upload.anarchyisland.gg/raw/Insurgency%20Sandstorm%20Icon.png?compress=false) | ✔ |
| Atomic Heart | [Image link](https://upload.anarchyisland.gg/raw/Atomic%20Heart%20Icon.png?compress=false) | ✔ |
| Rock Band 4 | [Image link](https://image.api.playstation.com/cdn/UP8802/CUSA02084_00/FmVyycG5ukypLJz9iUYdBVtkI9H8axtx.png) | ✔ |
| SUPERBEAT: XONiC | [Image link](https://assets-prd.ignimgs.com/2022/07/09/xionic-1657391403495.jpg) | ✔ |
| ŌKAMI HD | [Image link](https://image.api.playstation.com/cdn/UP0102/CUSA08418_00/bKaklXPelfDeAe4ODKN25A63ZqOMMlhi.png) | ✔ |
| Friday the 13th: The Game | [Image link](https://upload.anarchyisland.gg/raw/Friday%20the%2013th%20The%20Game%20Icon.png?compress=false) | ✔ |
| Call of Duty: Modern Warfare II | [Image link](https://cdn.kulturegeek.fr/wp-content/uploads/2022/05/Call-of-Duty-Modern-Warfare-2-2022-1-1024x1024.jpg) | ✔ |
| Call of Duty: Modern Warfare III | [Image link](https://cdn2.steamgriddb.com/grid/f4d00a10a3b2a52d7ea6610567f1f1b8.png) | ✔ |
| Call of Duty: Modern Warfare 4 | [Image link](https://assets-prd.ignimgs.com/2026/05/28/codmw4-1779985350988.jpg) | ✔ |
| Call of Duty: Modern Warfare 4 - Beta | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202608/0722/e322fa98025858ca9551a71dcedf0140e85c01a4d3764d05.png) | ✔ |
| Call of Duty | [Image link](https://cdn2.steamgriddb.com/grid/bfe91964d69828e6c0e95113b5b8f927.png) | ✔ |
| EA SPORTS FIFA 23 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202301/0312/TwxvAAWgqCrFC3y73VPZUS7m.png) | ✔ |
| EA SPORTS FIFA 16 | [Image link](https://cdn2.steamgriddb.com/grid/bb6048a1b768bedccf39254d563864f3.jpg) | ✔ |
| XDefiant Open Session | [Image link](https://cdn2.steamgriddb.com/grid/d153407a197a930109d7f1e2a5331a8d.png) | ✔ |
| XDefiant | [Image link](https://cdn2.steamgriddb.com/grid/e4747bdca65a1d649eaa39d52ed201ba.png) | ✔ |
| Pure | [Image link](http://store-images.s-microsoft.com/image/apps.56982.71138214337886029.cf245fbf-37ba-4659-949b-e9f708980113.0d650d85-7dd6-4f17-8b23-3a68b57ecce3) | ✔ |
| Saints Row: The Third | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/3ff73960b627328f420342541cf4fa68.png) | ✔ |
| Battlefield 3 | [Image link](https://assets-prd.ignimgs.com/2021/12/21/battlefield-3-button-fin-1640126554216.jpg) | ✔ |
| LEGO Indiana Jones | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/38358bac3cc2848d2dfb10d268e7e252.png) | ✔ |
| LEGO Batman | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/1117aae5998932ffa2f9fdda31dbcd2d.png) | ✔ |
| DAYTONA USA | [Image link](https://media.vgm.io/releases/44/11744/11744-1596288334.jpg) | ✔ |
| The Texas Chain Saw Massacre | [Image link](https://upload.anarchyisland.gg/raw/TCM%20Icon.png) | ✔ |
| The Texas Chain Saw Massacre - PC Edition | [Image link](https://upload.anarchyisland.gg/raw/TCM%20Icon.png) | ✔ |
| Crackdown 2 | [Image link](https://assets-prd.ignimgs.com/2022/02/26/crackdown2-sq-1645908598382.jpg) | ✔ |
| Home | [Image link](one_dashboard) | ✔ |
| FIFA 23 [XB1] | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202301/0312/TwxvAAWgqCrFC3y73VPZUS7m.png) | ✔ |
| Red Dead Redemption | [Image link](https://cdn2.steamgriddb.com/file/sgdb-cdn/grid/38c0cbe22bf9f9a5627b511f107d0300.png) | ✔ |
| Starfield | [Image link](https://upload.anarchyisland.gg/raw/Starfield%20Icon.jpg?compress=false) | ✔ |
| Payday 3 | [Image link](https://upload.anarchyisland.gg/raw/Payday3%20Icon.jpg?compress=false) | ✔ |
| Plants vs. Zombies Garden Warfare | [Image link](https://i.ibb.co/9Y8ZQsv/icon.png) | ✔ |
| Need for Speed Hot Pursuit Remastered | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202210/3122/AooxHg4WoMdhe8oPQYn3XdrG.png) | ✔ |
| Batman: Arkham Knight | [Image link](https://image.api.playstation.com/cdn/UP1018/CUSA00133_00/due3Vp0T2VSGfBtGsWjVnrL4o882iYVk.png) | ✔ |
| DOOM | [Image link](https://acdn.mitiendanube.com/stores/002/602/523/products/whatsapp-image-2022-10-16-at-20-08-08-11-d909d35abb06f618f116709515330366-1024-1024.jpeg) | ✔ |
| DOOM: The Dark Ages | [Image link](https://cdn2.steamgriddb.com/grid/e2fc8e236c46593be72c66ef8112bbc0.png) | ✔ |
| DOOM II | [Image link](https://cdn2.steamgriddb.com/grid/b6857486cf71710a307c74f888b37ab6.png) | ✔ |
| DOOM 3 | [Image link](https://cdn2.steamgriddb.com/grid/e917c582a4c4b196c43e80feb52c05ac.png) | ✔ |
| DOOM 3 BFG Edition | [Image link](https://cdn2.steamgriddb.com/grid/0d185edda159e971fac84cbc8ff26cc7.png) | ✔ |
| DOOM + DOOM II | [Image link](https://cdn2.steamgriddb.com/grid/ea25dc16884c274e677a006c93b13994.jpg) | ✔ |
| Devil May Cry HD Collection | [Image link](https://cdn2.steamgriddb.com/grid/54142cb001780325387591434b57f185.png) | ✔ |
| Devil May Cry 4 | [Image link](https://cdn2.steamgriddb.com/grid/bf7de597c2f7fb917200635c3ffae2fa.png) | ✔ |
| Devil May Cry 4 Special Edition | [Image link](https://cdn2.steamgriddb.com/grid/3f71986844e0d69dd7b205cae2cb3fb1.png) | ✔ |
| Devil May Cry 5 | [Image link](https://assets1.ignimgs.com/2019/03/04/devil-may-cry-5---button-fin-1551739966394.jpg) | ✔ |
| Devil May Cry 5 Special Edition | [Image link](https://cdn2.steamgriddb.com/grid/60a5157727e6afc41dc7740797faf205.png) | ✔ |
| Dark Souls | [Image link](https://cdn2.steamgriddb.com/grid/b7f0cb39efd013878b363866c7f9f7d3.png) | ✔ |
| DARK SOULS: REMASTERED | [Image link](https://cdn2.steamgriddb.com/grid/1e1caab15bbcf11f9dca3b928fcd76f0.png) | ✔ |
| Dark Souls II | [Image link](https://cdn2.steamgriddb.com/grid/321b6c3178ed303721f43f6ed6cd27a3.png) | ✔ |
| DARK SOULS II: Scholar of the First Sin | [Image link](https://cdn2.steamgriddb.com/grid/8f8299102e705503451db8ba953873b8.png) | ✔ |
| DARK SOULS III | [Image link](https://cdn2.steamgriddb.com/grid/a46bb8dfc4117327157c182d283e9c58.jpg) | ✔ |
| ELDEN RING | [Image link](https://cdn2.steamgriddb.com/grid/b677845905ccd63299c86ae6bfcff423.jpg) | ✔ |
| ELDEN RING NIGHTREIGN | [Image link](https://cdn2.steamgriddb.com/grid/55dc83cf6cdd815f97842c9d8cad4434.png) | ✔ |
| ARMORED CORE VI FIRES OF RUBICON | [Image link](https://cdn2.steamgriddb.com/grid/691127ec5143749d054f9ba8b2098877.png) | ✔ |
| Sekiro: Shadows Die Twice | [Image link](https://image.api.playstation.com/vulcan/img/rnd/202010/2702/UyuYShCSlbt2LBZgN9TUtkMz.png?$100px$) | ✔ |
| Sekiro: Shadows Die Twice - GOTY Edition | [Image link](https://image.api.playstation.com/vulcan/img/rnd/202010/2723/knxU5uU5aKvQChKX5OvWtSGC.png) | ✔ |
| DRAGON BALL XENOVERSE | [Image link](https://cdn2.steamgriddb.com/grid/ed645df163c420c0f2ae8b51a29dab6b.png) | ✔ |
| Mirror's Edge Catalyst | [Image link](https://image.api.playstation.com/cdn/EP0006/CUSA01499_00/BlmZA1q0foctr8IIDE6LcSXiuYnWtSGS.png) | ✔ |
| eFootball 2024 | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202311/0206/64c52a51a6c017c6d8600d1cc5e52d6780dedc905b1ee5ab.png) | ✔ |
| WATCH\_DOGS | [Image link](https://assets-prd.ignimgs.com/2022/01/05/watch-dogs-1-button-1641369103832.jpg) | ✔ |
| War Thunder | [Image link](https://upload.anarchyisland.gg/raw/War%20Thunder%20Icon.jpg?compress=false) | ✔ |
| Persona 3 Reload | [Image link](https://cdn2.steamgriddb.com/icon/d0017ee0d9e6a1f9f9bb7e7fb649fe18.png) | ✔ |
| Persona 4 Revival | [Image link](https://cdn2.steamgriddb.com/grid/de20105faa14fe2ba82398b2cd2220bd.png) | ✔ |
| Metaphor: ReFantazio | [Image link](https://cdn2.steamgriddb.com/grid/48c69b6699d6ab73c14cbfb3b695d427.png) | ✔ |
| Shin Megami Tensei V: Vengeance | [Image link](https://cdn2.steamgriddb.com/grid/e31fe8378af2be87b38a723ab3555988.png) | ✔ |
| Soul Hackers 2 | [Image link](https://cdn2.steamgriddb.com/grid/cf599ef59f3c8c23cecc4808fca15ad1.jpg) | ✔ |
| Virtua Fighter 2 | [Image link](https://cdn2.steamgriddb.com/grid/7a596bf1f5d8a668ebd3c6487b37b33a.png) | ✔ |
| Virtua Fighter 5 Final Showdown | [Image link](https://cdn2.steamgriddb.com/grid/d1451f682ba0beddf389626379ee45ff.jpg) | ✔ |
| Virtua Fighter 5 R.E.V.O. World Stage | [Image link](https://gamefaqs.gamespot.com/a/box/1/4/8/1121148_front.jpg) | ✔ |
| Virtua Fighter 5 R.E.V.O. World Stage - Demo | [Image link](https://image.api.playstation.com/vulcan/ap/rnd/202602/1903/2de1dde593d6af50c87e554d5871671d60726ec227b85e53.png) | ✔ |
| Train Sim World 4 | [Image link](https://upload.anarchyisland.gg/raw/TSW4%20Icon.jpg?compress=false) | ✔ |
| Dead Island 2 | [Image link](https://upload.anarchyisland.gg/raw/Dead%20Island%202%20Icon.jpg?compress=false) | ✔ |
| Palworld (Game Preview) | [Image link](https://upload.anarchyisland.gg/raw/Palworld%20Icon.jpg?compress=false) | ✔ |
| Dead by Daylight | [Image link](https://upload.anarchyisland.gg/raw/DBD%20Icon.png?compress=false) | ✔ |
| Sonic Adventure | [Image link](https://cdn2.steamgriddb.com/thumb/b1e8b65a8309ebb007855ebae88284d4.jpg) | ✔ |
| Sonic Adventure 2 | [Image link](https://cdn2.steamgriddb.com/thumb/43f085b7948168187f72e7cd0b89289a.jpg) | ✔ |
| L.A. Noire | [Image link](https://image.api.playstation.com/cdn/UP1004/CUSA09084_00/Y6dRYaJHlOw6c2dMvrNY36eakbFsR8JI.png) | ✔ |
| Need for Speed Hot Pursuit | [Image link](https://cdn2.steamgriddb.com/grid/7984e391f2529b3790a3801c0591897f.png) | ✔ |
| Need for Speed Rivals | [Image link](https://cdn2.steamgriddb.com/grid/2231c93437ad10b18353e3c70e895cd4.jpg) | ✔ |
| NFS Most Wanted | [Image link](https://cdn2.steamgriddb.com/grid/2b56ecffc94803423f5dfc399101a180.png) | ✔ |
| Need for Speed Carbon | [Image link](https://images.stopgame.ru/games/logos/8065/need_for_speed_carbon-square_1.jpg) | ✔ |
| NFS ProStreet | [Image link](https://images.stopgame.ru/games/logos/8833/need_for_speed_prostreet-square.jpg) | ✔ |
| NEED FOR SPEED THE RUN | [Image link](https://cdn2.steamgriddb.com/grid/c62db977c9ae8c8bad323bc56353a3ed.png) | ✔ |
| Burnout Paradise | [Image link](https://cdn2.steamgriddb.com/grid/09eae287126137014865d462cb820d98.jpg) | ✔ |
| Burnout Paradise Remastered | [Image link](https://cdn2.steamgriddb.com/grid/e67a6a7b616b3c33870615f30f097beb.png) | ✔ |
| Celeste | [Image link](https://image.api.playstation.com/cdn/UP2120/CUSA11302_00/qHx7zoFGNn6BUHUOk2jSfBck2Zzbjulw.png) | ✔ |
| American Wasteland | [Image link](https://cdn2.steamgriddb.com/grid/c15cef593fc97feff93d2a031d2a9ad4.jpg) | ✔ |
| Tony Hawk's PS HD | [Image link](https://cdn2.steamgriddb.com/grid/a61c36dfa0efd6df3a443c25d1f5927f.png) | ✔ |
| Tony Hawk's Pro Skater 5 | [Image link](https://cdn2.steamgriddb.com/icon/2b5d9ed398db1dee1d00214aa5a41ef0.png) | ✔ |
| TH Proving Ground | [Image link](https://cdn2.steamgriddb.com/icon/0d124848a0ea943f34d3a85bf3599943/24/1024x1024.png) | ✔ |
| Shaun White Skateboarding | [Image link](https://cdn2.steamgriddb.com/grid/c7b9d4c31eb9c2bed48346335c307187.jpg) | ✔ |
| SSX | [Image link](https://cdn2.steamgriddb.com/grid/8bfdf48ecf1a8f511d6446165b15451b.jpg) | ✔ |
| South Park | [Image link](https://cdn2.steamgriddb.com/grid/e65e26a9a28ef7478d953cbec82be1b0.png) | ✔ |
| South Park: Tenorman's Revenge | [Image link](https://cdn2.steamgriddb.com/grid/a22997b93b15692ee45f7a9fb6778c8d.jpg) | ✔ |
| Who Wants To Be A Millionaire? Special Editions | [Image link](https://cdn2.steamgriddb.com/grid/eef1c1ad3d1c737b3c2a89ecd5d22916.png) | ✔ |
| Jeopardy! | [Image link](https://cdn2.steamgriddb.com/grid/a3492e47e126baedfeaf61c07f7503f7.jpg) | ✔ |
| Skate 2 | [Image link](https://assets-prd.ignimgs.com/2022/01/07/skate-2-button-1641599740122.jpg) | ✔ |
| skate. | [Image link](https://assets-prd.ignimgs.com/2022/01/07/skate-1-button-1641599735622.jpg) | ✔ |
| Minecraft for Nintendo Switch | [Image link](https://cdn2.steamgriddb.com/grid/9713fc04477ccf52eb7e03f626985ec2.png) | ✔ |

### Symbols:
✔: Icon is working.

❓: Icon is either low-res or not a square.

❌: Icon is not working.
