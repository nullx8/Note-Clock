# Note-Clock

A tiny, always-on-top desktop widget for Windows: an analog clock with a small note pad next to it.
It stays on top of all other windows, has no frame or title bar, and keeps out of the taskbar and Alt+Tab,
so it is as unobtrusive as possible.

some more [BLAH-BLAH about it on my website](https://0x8.in.th/18658)
and about the math in 1.4: [NoteClock 1.4 (does math now)](https://0x8.in.th/19253)

**It's not pretty, but it does exactly one job and stays out of the way. That's all I want from a desktop tool.**

![Note-Clock at 85% opacity, sitting on top of a busy game window](docs/noteclock-in-use.png)

*Note-Clock in the lower right corner, semi-transparent on top of a crowded window: a quick note on the left,
the clock on the right.*

Layout:

```
+------------------------------------+----------+
|  note area (300 x 100)             |  analog  |
|  type anything here                |  clock   |
|                                    |  13:27   |
+------------------------------------+----------+
```

## Features

- **Analog clock** (100 x 100 px) with a 7-segment style digital time in the lower part of the face, drawn on top
  of the hands with a thin outline so it stays readable. Shows `HH:mm`, or `HH:mm:ss` while the window is focused.
- **Note pad** (300 x 100 px) on the left; just click and type.
- **Alert**: start the note with a time like `23:59` and at that minute you get a sound and a popup
  (see [Alerts](#alerts)).
- **Timer**: start the note with a duration like `10m` or `1h30m` and it becomes an alert that many minutes/hours
  from now (see [Timers](#timers)).
- **Math**: start the note with a sum like `1+1` and type a space; it becomes a blue `1+1=2`
  (see [Math](#math)).
- **Move** the window by dragging it with the **right** mouse button (works anywhere, including the note area).
- **Poor man's click-through**: double-click the clock face and the window disappears for 10 seconds, so you can
  click whatever is behind it. It comes back without stealing keyboard focus.
- **Transparency** from 100% down to 20%, set from the tray icon menu.
- **Tray icon** menu: Transparency, Reset position, Exit. Double-click the tray icon to bring the window back
  immediately and focus the note.
- **Persistence**: position, transparency and note text are saved to `NoteClock.json` next to the exe and restored
  on start. If the saved position is off every screen (e.g. a monitor was unplugged), it falls back to a default spot.

## Usage

Download the Release file, put it anywhere you want, Run `NoteClock.exe`.
To start it with Windows, put a shortcut to it in the folder that opens with `Win+R` → `shell:startup`.

### Alerts

If the note **starts** with a time, NoteClock uses it as an alert. Everything after the time is just your text:

```
14:30 call the bank
check the server logs later
```

When the time is recognized as an alert it turns **green** in the note, as confirmation that the alert is set.
If it stays white (e.g. `25:99`, or the time isn't at the very start), no alert will happen.

At 14:30 the Windows warning sound plays 3 times (2 seconds apart) and a popup shows the first line of the note.
The popup stays until you click OK. If the window was hidden by a double-click, it comes back first.

- `9:05` and `09:05` both work (24-hour format); spaces before the time are ignored.
- Add seconds for an exact time: `14:30:15` rings at 14:30:15 instead of at the start of the minute.
- A time somewhere else in the note (e.g. `call at 14:30`) does not trigger anything.
- Each alert fires once per day. If you leave the note as it is, it rings again the next day at the same time,
  like a daily alarm. Remove or change the time to stop it.
- If the PC is asleep during that minute, the alert is skipped.

### Timers

Start the note with a duration and NoteClock turns it into an alert. When you stop typing for 2 seconds, the
duration is replaced by the time it ends. For example, typed at 12:18:30:

```
2m tea is ready   →   12:20:30 tea is ready
```

From then on it's a normal alert: green, rings at 12:20:30, and it survives closing the app or a reboot.

- Units: `h`, `m`, `s`, also combined in that order: `2h`, `10m`, `45s`, `1h30m`, `90m`.
- The timer counts from when you typed it, not from when it's rewritten.
- The duration must be followed by a space or the end of the note, so `2min` or `10 apples` are left alone.
- Timers of 24 hours or more aren't converted, because an alert time can't express them.

### Math

Start the note with a calculation and type a space (or Enter) right after it. The result is added and the whole
thing turns **blue**, so it looks different from a green alert:

```
1+1 tea money   →   1+1=2 tea money
```

- `+ - * /` and parentheses: `2*(3+4)`, `10/4`, `0.1+0.2`. No spaces inside the calculation.
- Numbers can be written German or English style, with thousands separators: `17.400,00`, `17,400.00`, `1,5`.
- The result is always a plain number: a `.` for decimals, no thousands separators, no padded zeros. So it can
  be copied and pasted anywhere without fixing the format:
  - `17.400,00+100=17500`
  - `17,400.00*2=34800`
  - `1,5+1=2.5`
- A number with a single separator followed by exactly 3 digits is ambiguous: `17.400` is 17.4 on English
  Windows and 17400 on German Windows. NoteClock follows your Windows number setting there; write `17.400,00`
  or `17,400.00` to be clear.
- Results are rounded to 10 decimal places: `1/3=0.3333333333`.
- It only happens at the moment you type the space or Enter. Editing the note later never adds a result again,
  so you can delete `=2` and it stays deleted. Ctrl+Z undoes the result.
- It stays blue only while the result is correct; change `1+1=2` to `1+3=2` and it goes back to white.
- A date like `2026-12-07` at the start is left alone. A short date like `10/12` can't be told apart from a
  division, so it would be calculated.

## Versions

- **1.4**: math at the start of the note (`1+1` + space becomes a blue `1+1=2`), numbers in German or English
  style, results as plain numbers ([blog post](https://0x8.in.th/19253)).
- **1.3**: timers (`10m`, `1h30m`, ...) that turn into an alert at the end time; alerts can include seconds
  (`14:30:15`).
- **1.2**: digital time in a 7-segment style, always drawn on top of the hands with an outline so the hands
  never cover it.
- **1.1**: alert from a time at the start of the note, shown in green when it's set; version shown in the
  tray tooltip; paste always inserts plain text.
- **1.0**: first release.

## Build yourself

No SDK or extra tools needed; it uses the C# compiler that ships with Windows (.NET Framework 4.x):

```
build.bat
```

This produces `NoteClock.exe` from `NoteClock.cs`. The exe isn't kept in the repository; ready-built versions
are attached to the [releases](https://github.com/nullx8/Note-Clock/releases).

## Files

| File             | Purpose                                      |
|------------------|----------------------------------------------|
| `NoteClock.cs`   | The whole application (WinForms, ~400 lines) |
| `build.bat`      | Compiles `NoteClock.exe`                     |
| `NoteClock.json` | Saved position, transparency and note        |
| `docs/`          | Screenshot used in this README               |

## License

MIT [LICENSE](LICENSE).
