# SteamIntegrityChecker - SICK
## How to use
Just download the correct binary in the release tab and run it.
The program will ask you which Steam Game you want to check for file errors, just enter it's index and press enter. By default this will only look at the manifest files Steam provides and check every file is present.
### Output:
- Missing: These files are declared in a manifest file, but were not found in the files on disk
- Extra: These files are present on your disk, but not in any manifest file. These are usually remnants of modding, settings, save data, caches the game built, files the game downloads itselfe like news, or streamed data.

### Available Options
- ```--verifyHashes```: Calculates SHA1 hashes of all files found on disk which are also declared by the manifest files. Then compares it with the expected hash from the manifest. If there is a missmatch it will be shown in Console. Large Games take a long time, depending on disk read speeds.
- ```--multithreading```: Works with the above option to speed things up. Uses all cores available on your CPU to speed things up significantly (the only advantage this tool has over steams verify files option)

### Usage examples:
- Quickly check for remnants of modding: ```sick.exe``` (no options needed)
- Check no files are corrupted: ```sick.exe --verifyHashes --multithreading``` (you can also remove the multithreading option if not wanted)
