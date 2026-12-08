# How to report a problem

Something does not work, or looks wrong? Please report it. 

## 1. Check first

- Update to the latest version. The problem may already be fixed.
- Look through the [existing issues](https://github.com/HardcoreMagazine/MusicWaffle/issues). 
  If someone already reported the same problem, add your details there instead of opening a new one.

## 2. Save the logs

The app keeps a log file for each day and version. 
It records the app version, your system name and version, and what went wrong. 
This is what's needed to find the cause.

1. Open the dock menu and click the logs item. The folder with the log files opens.
2. Select the log files from the day the problem happened. If you are not sure, select all of them.
3. Put them into a zip file:
   - Windows: right-click, then **Send to** → **Compressed (zipped) folder**.
   - Linux: right-click, then **Compress**.

Do this soon after the problem. Logs older than 14 days are deleted automatically when the app starts.

Logs stay on your computer, nothing is sent anywhere by itself. 
They can contain names of your files and folders, for example when a file fails to open. 
You decide whether to share them.

## 3. Send the report

[Open a new issue](https://github.com/HardcoreMagazine/MusicWaffle/issues/new) (a free GitHub account is needed) and tell us:

- **What you did**, step by step.
- **What you expected**, and **what happened instead**.
- **How often**: every time, or only sometimes.
- **A screenshot**, if you can see the problem on screen.
- **The file**, if it is about one file: its format (MP3, FLAC, ...) helps.
- **Plugins**: if you use any, their names, and whether the problem goes away when they are off.

Attach the zip file with the logs. You do not need to write the app version or your system: they are in the logs.

### Example

> **Title:** Playback stops after about 10 seconds
>
> **What I did:** Opened a FLAC file from the Music folder and pressed play.
> **Expected:** The track plays to the end.
> **Happened:** Sound stops after about 10 seconds, the progress bar keeps moving.
> **How often:** Every time with this file. Other files are fine.
>
> Logs attached.
