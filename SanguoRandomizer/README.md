# 法環・新三國台詞隨機化工具

把艾爾登法環的 NPC 對話字幕（以及可選的地名）隨機換成你自己準備的台詞。
相同種子碼 ＝ 相同結果，繁中（zhoTW）與簡中（zhoCN）使用同一個對應，所以可以分享種子碼。

只改字幕文字，語音不變。

## 編譯（只要做一次）

1. 安裝 .NET 9 SDK 與 git。
2. 雙擊 `build.bat`（它會自動把 SoulsFormatsNEXT 下載到本資料夾旁邊並編譯）。
3. 成功後執行 `publish\SanguoRandomizer.exe`。

## 疑難排解

- 出現「Could not find a supported version of the Oodle compression library」：
  請確認使用的是最新版的 `build.bat`（它會自動套用 `patches\OodleCompressor.cs`，讓工具能讀取遊戲附帶的舊版 oo2core_6_win64.dll），重新編譯後再執行。

## 使用

1. 「遊戲資料夾」選含有 `eldenring.exe` 與 `msg` 資料夾的 Game 資料夾。
   工具會自動使用裡面的 `oo2core_6_win64.dll`（或 8、9 版）來讀寫壓縮檔。
2. 「台詞文檔」選你的 .txt（UTF-8，一行一句，範例見 quotes.sample.txt）。
3. 勾選語言（預設 zhoTW、zhoCN）。要換地名就勾「同時替換地名」，
   可另外給一個地名文檔，不給的話會從台詞文檔裡挑字數在上限內的句子。
4. 按「🎲 隨機化並產生」會自動產生新種子碼；也可以自己輸入種子碼再按「用此種子碼產生」。
5. 放檔案的方式二選一：
   - 輸出資料夾＋Mod Engine 2（建議）：把輸出資料夾當成 mod 資料夾，裡面會有 `msg\語言\*.msgbnd.dcx`，遊戲原檔不會被動到。
   - 勾「直接覆蓋遊戲原檔」：會先備份成 `.bak_sanguo`，「還原遊戲原檔」可一鍵還原。
6. 重新啟動遊戲後生效。要換一組就再按一次，然後重開遊戲。

## 會輸出哪些檔案

- 對話（TalkMsg，包含 DLC 與女性主角替代台詞 TalkMsg_FemalePC_Alt）在 `menu.msgbnd.dcx`、`menu_dlc01.msgbnd.dcx`、`menu_dlc02.msgbnd.dcx`。
- 地名（PlaceName）在 `item.msgbnd.dcx`、`item_dlc01.msgbnd.dcx`、`item_dlc02.msgbnd.dcx`，只有勾選「同時替換地名」才會輸出。
- 這些檔案是累加式的（dlc02 版本包含本體與 dlc01 的文字），遊戲會依你擁有的 DLC 載入其中一份，所以工具會全部輸出，並且同一個種子碼在每一份裡的結果完全一致。請把輸出的檔案整批放進去，不要只挑其中幾個。
- 其他文字（道具、選單、`ngword` 等）完全不動。
- 預設不會替換「[ERROR]」「dummy」「%null%」這類遊戲內的佔位文字。

## 注意

- 請離線遊玩，並關閉 EAC，不要連線，否則有被封鎖帳號的風險。
- 修改台詞文檔的內容或字數上限後，同一個種子碼會產生不同的結果（種子碼只在文檔不變時才可重現）。
- 台詞字數上限預設 80：過長的句子不會被拿來當對話，避免字幕框爆掉。
- 每次產生的種子碼記錄在輸出資料夾的 `sanguo_seed.txt`。

---

# English summary (for reviewers)

**Sanguo Randomizer** is a small Windows tool for Elden Ring. It reads the game's own text bundles
(`msg\<language>\menu*.msgbnd.dcx`, `item*.msgbnd.dcx`) from the user's installed copy, replaces NPC dialogue
subtitles (`TalkMsg*`) and optionally place names (`PlaceName*`) with lines from a text file supplied by the user,
using a seed code, and writes the result as new `.msgbnd.dcx` files for Mod Engine 2 (or in place, with a backup).

- It does **not** include or redistribute any game files, and does not include the Oodle DLL. It uses the
  `oo2core_*_win64.dll` that already exists in the user's own game folder.
- It does not touch the network, the game process, or memory. Offline use only (do not play online with modified files).
- Source is in this repository. Most of the code was written with the help of an AI assistant (Claude).

## Build (detailed)

Requirements: Windows 10/11 x64, [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0), git.
(The tool is a WinForms app, so it only builds on Windows.)

Expected folder layout after step 1 (the library is cloned *next to* this repository, not inside it):

```
<some folder>\SanguoRandomizer\      <- this repository
<some folder>\SoulsFormatsNEXT\      <- cloned by build.bat
```

**Option A - automatic:** double-click `build.bat`. It performs exactly the steps of option B.

**Option B - manual** (run in a command prompt inside this repository's folder):

```
git clone https://github.com/soulsmods/SoulsFormatsNEXT.git ..\SoulsFormatsNEXT
git -C ..\SoulsFormatsNEXT checkout dbdb6da
copy /Y patches\OodleCompressor.cs ..\SoulsFormatsNEXT\SoulsFormats\Utilities\Compression\Oodle\OodleCompressor.cs
dotnet publish SanguoRandomizer.csproj -c Release -r win-x64 --self-contained false -o publish
```

Notes:
- `patches\OodleCompressor.cs` is the only change made to the library. It makes `OodleCore_Plugins_SetPrintf` optional,
  because the `oo2core_6_win64.dll` that ships with Elden Ring does not export it. If the file's modification time is
  older than the library's last build, delete `..\SoulsFormatsNEXT\SoulsFormats\obj` and `bin` first (`build.bat` does this).
- Output: `publish\SanguoRandomizer.exe` plus `SoulsFormats.dll` and the usual .NET files. It is framework-dependent,
  not single-file and not self-extracting. Nothing is downloaded at run time.
- NuGet packages restored by the library project: BouncyCastle.Cryptography, DrSwizzler, ZstdNet,
  System.Text.Encoding.CodePages, System.ValueTuple (all from nuget.org).

## Where the code is

- `Core\Randomizer.cs` - reads each `*.msgbnd.dcx`, replaces `TalkMsg*` / `PlaceName*` text, writes the files.
- `Core\SeededRandom.cs` - deterministic seed -> index function (FNV-1a + SplitMix64); no external randomness.
- `MainForm.cs`, `Settings.cs`, `Program.cs` - the window and its saved settings (`settings.json` next to the exe).
- The program only reads/writes files in the folders the user selects. It makes no network connections.

## Licenses

This project uses [SoulsFormatsNEXT](https://github.com/soulsmods/SoulsFormatsNEXT), licensed under
GPL-3.0, so this project is distributed under GPL-3.0 as well (see `LICENSE`). The patch in `patches\` is a modified
copy of a file from that project and is covered by the same license.
