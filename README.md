# Simple Extended Raid Time

<img src="thumbnail.png" alt="Simple Extended Raid Time: a raid clock reading +12H" width="300">

A small client mod for SPT 5.0 that makes raids last longer, solo or in Fika co-op. It adds extra real-life hours
to each map's normal raid time. The default is 12 hours, and you can set anything from 0 to 72
in the F12 menu.

Created by **teddymanguy** and **Claude** (Anthropic's AI assistant).

## Build and install

1. Install the **.NET 10 SDK** (the SDK, not just the Runtime): https://dotnet.microsoft.com/download
2. Start SPT 5.0 once, reach the main menu, then close it. This creates files the build needs.
3. Download this repo (**Code > Download ZIP**), unzip it, open a terminal in that folder and run, with your own SPT path:

       python build.py "C:\SPT"

The script builds the mod and copies it to `BepInEx/plugins/ExtendedRaidTime`.

## Use

Press **F12** in game, open **Extended Raid Time** and change **Extra raid time (hours)**.
A change applies to the next raid you start.

## Fika

Fika support is **experimental and hasn't been tested in a real Fika raid**. It was written for
Fika 3.0.0 on SPT 5.0. If you try it, please report how it went.

- The **host** needs the mod, and the host's setting decides the raid length for everyone.
- Other players should install it too. Without it, their raid clock leaves out full days.
- On a headless host, there's no F12 menu. Start it once with the mod installed, then edit
  `BepInEx/config/com.extendedraidtime.client.cfg` and restart it.

## Check that it works

After starting a raid, open `BepInEx/LogOutput.log` and search for `Raid time changed`.
You should see, for a 40-minute map: `Raid time changed from 40 to 760 minutes.`

## Good to know

- The raid clock shows total hours, so 72 extra hours on a 40-minute map starts at `72:40:00`.
- If a new SPT build breaks the mod, run `build.py` again. If it still fails, look for
  `RaidTimePatch` in `LogOutput.log`.
- Timed events, such as trains, keep their normal schedule.

## Uninstall

Delete `BepInEx/plugins/ExtendedRaidTime`.

## License

[MIT](LICENSE)
