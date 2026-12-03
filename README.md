# Base Ledger for The Long Dark

![Base Ledger cover with a supply notebook in a lantern-lit cabin](assets/base-ledger-thumbnail.jpg)

Base Ledger is a Survival Mode mod for finding supplies you left in tracked containers. It keeps a separate record for each Survival save. You can check a recorded container from another region and see when its contents were last observed.

## Install

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) for The Long Dark.
2. Download [ModSettings](https://github.com/DigitalzombieTLD/ModSettings/releases) and [Base Ledger](https://github.com/happyloa/TldBaseLedger/releases).
3. Put `ModSettings.dll` and `TldBaseLedger.dll` in the game's `Mods` folder. Start the game and load a Survival save.

The game and loader reference versions are Windows Steam Survival 2.60, MelonLoader 0.7.3, and ModSettings 2.2.5.

The first release is a preview. Mod loading and automated checks have passed. The full container workflow still awaits an interactive game test.

## Use the ledger

- Open a searched container and press **F9** to track it. The ledger refreshes its contents on subsequent visits and after you move items while the container is open.
- Close the container and press **F8** to open the ledger. Search by item name, container label, region, scene, or item ID. A query can combine a place with an item name.
- Select a result to see the recorded item counts and the last observed time. The date and time are shown in your local time zone alongside the in-game day when available.
- Enter a custom label and click **Save label**. Save a blank label to restore the default name. Click **Stop tracking** twice to remove the observation.
- Press **Esc** or **×** to close. Use the panel and text controls to adjust the interface independently. The keybinds, language, and scale are also available under **Options → Mod Settings → Base Ledger**.

The first release covers opened containers with a stable identity. An unvisited container has no record, and a closed container's entry is its last observed snapshot. Separate save slots have separate ledgers. The mod keeps the ledger in `UserData/TldBaseLedger/` and leaves the game's save format and inventories alone.

The menu follows the game's language by default and offers all 19 game menu languages. Item names use the game's localization when available and the name recorded in the snapshot otherwise.

## 繁體中文

基地物資簿用來查詢你放在各基地的物資。每個生存存檔都有自己的紀錄，離開基地後仍可以搜尋已追蹤的容器和上次確認時間。

首版為預覽版。已確認遊戲載入模組並通過自動測試，完整容器操作仍待遊戲內實測。

1. 為《The Long Dark》安裝 [MelonLoader](https://github.com/LavaGang/MelonLoader/releases)。
2. 下載 [ModSettings](https://github.com/DigitalzombieTLD/ModSettings/releases) 與 [Base Ledger](https://github.com/happyloa/TldBaseLedger/releases)。
3. 把 `ModSettings.dll` 和 `TldBaseLedger.dll` 放進遊戲的 `Mods` 資料夾，再開啟生存存檔。

- 打開已搜尋的容器後按 **F9** 開始追蹤。再次打開或移動容器內物品時，紀錄會更新。
- 關閉容器後按 **F8** 開啟物資簿。可以搜尋品名、容器名稱、地區、場景或物品 ID，也可以把地點和品名一起輸入。
- 選取容器可查看物品數量和上次記錄時間。輸入名稱後按**儲存名稱**即可命名，留空可恢復容器的預設名稱。按兩次**停止追蹤**可移除紀錄。
- **Esc** 或右上角 **×** 可關閉。介面和文字可各自縮放，按鍵、語言及縮放都能在 Mod Settings 調整，介面支援全部 19 種遊戲語系。

第一版追蹤已開啟、具穩定識別碼的容器。畫面顯示的是上次看到的快照。物資簿資料另存於 `UserData/TldBaseLedger/`，各個生存存檔獨立保存。

## Build and validate

Use a .NET SDK with the .NET 6 targeting pack. Launch the modded game once so MelonLoader generates interop assemblies, and install ModSettings before building. Set `TLD_PATH` to the game directory.

```powershell
$env:TLD_PATH = 'D:\steam\steamapps\common\TheLongDark'
dotnet build TldBaseLedger.csproj -c Release
```

The output is `bin/Release/net6.0/TldBaseLedger.dll`. The release supplies the mod DLL. Game, loader, and dependency DLLs stay in your local installation.

The managed checks use the .NET 10 SDK and exercise save isolation, concurrent writers, malformed files, localized search, and translation coverage. They run without game files.

```text
dotnet run -c Release --project tests/BaseLedger.Tests.csproj
```
