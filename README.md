# Customize Visual Studio Window Title - Visual Studio Extension
![Screenshot](/CustomizeVSWindowTitleSharedFolder/Screenshot.png?raw=true "Screenshot")

This is the official repository for:  
https://marketplace.visualstudio.com/items?itemName=mayerwin.RenameVisualStudioWindowTitle

Initial release page here:  
http://erwinmayer.com/labs/visual-studio-2010-extension-rename-visual-studio-window-title

**Description**

This lightweight extension allows changing the window title of Visual Studio to include a folder tree with a configurable min depth and max depth distance from the solution/project file, and the use of special tags to help with many other possible scenarios (Git, Mercurial, SVN, TFS...). 

Solution-specific overriding rules are available as well to cover virtually any possible renaming needs.

It can also be configured so that the rules apply only when at least two instances of Visual Studio are running with the same window title.

**Documentation**

Full documentation is available on the [Visual Studio Marketplace page](https://marketplace.visualstudio.com/items?itemName=mayerwin.RenameVisualStudioWindowTitle).

**Script tags**

When none of the built-in tags gives you the value you need, you can compute it yourself with `[script:Name]` (or `[script:Name:Args]`):

1. Open *Tools > Options > Customize VS Window Title > **Scripts***.
2. Press **New**, pick a language, and give the script a name — it is created from a template that already reads the context described below. Paste or edit your code in the box and press **Save**; **Test** runs it against the solution currently open and shows the resulting value, its duration and exit code, so you can iterate without touching your title. **Edit externally** opens the file in Visual Studio Code, or Notepad when Code is not installed, and the box refreshes from disk when you come back to the page.
3. Use its tag (shown next to **Copy** on that page, e.g. `[script:branchInfo]`) in any pattern. The first non-empty line that the script writes to standard output becomes the value of the tag (capped at 260 characters).

Scripts are stored in `%LOCALAPPDATA%\CustomizeVSWindowTitle\Scripts` — deliberately outside the extension's own installation folder, which Visual Studio replaces on every update and deletes on uninstall. The Scripts page links to that folder, and *Global rules > Scripts* holds the two knobs that apply to running them: **Script timeout** and **Script cache duration**.

Supported script types, in the order they are probed when the tag omits the extension:

| Extension | Runs as |
|---|---|
| `.ps1` | `powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File` |
| `.cmd`, `.bat` | `cmd.exe /c` |
| `.exe`, `.com` | started directly |
| `.py` | `py.exe`, else `python.exe`, from the Windows PATH |
| `.sh` | `bash.exe` from the PATH, else Git for Windows' `bash.exe` |

So `[script:branchInfo]` finds `branchInfo.ps1` or `branchInfo.py`, and `[script:branchInfo.sh]` names one explicitly. For any other language, call it from a one-line `.cmd` wrapper, which receives the same context and arguments:

```bat
@echo off
perl "%~dp0branchInfo.pl" %*
```

The script runs in the solution folder (or the active document's folder when no solution is open, else the scripts directory), with the current context available as environment variables: `CVSWT_SCRIPT_ARGS`, `CVSWT_SOLUTION_PATH`, `CVSWT_SOLUTION_NAME`, `CVSWT_SOLUTION_FILE_NAME`, `CVSWT_DOCUMENT_PATH`, `CVSWT_DOCUMENT_NAME`, `CVSWT_WINDOW_NAME`, `CVSWT_IDE_NAME`, `CVSWT_VS_PROCESS_ID` and `CVSWT_VS_MAJOR_VERSION_YEAR`.

Titles are recomputed on every IDE event, so scripts never run on the title update path: the last known output is used and refreshed in the background when it becomes older than *Script cache duration* (5000ms by default), which means a new value shows up on the next title update. A script that runs longer than *Script timeout* (2000ms by default) is killed and the previous value is kept. Enabling *Debug > Enable debug mode* reports missing scripts, non-zero exit codes and timeouts in the Output window.

Only scripts placed directly in the configured scripts directory can be run, and nothing runs until you set that directory. This matters because patterns can also come from a solution-specific override file (`MySolution.sln.rn.xml`), which is often checked into source control: a tag can name one of your scripts, but it can never specify a command of its own.

**Supported editions**

Visual Studio 2015, 2017, 2019, 2022+.

Visual Studio 2017 and 2019 support has been temporarily dropped due to limitations imposed by Microsoft's Visual Studio Marketplace. The last stable release (5.1.0) supporting Visual Studio 2019 can however be downloaded [here](https://github.com/mayerwin/vs-customize-window-title/releases/tag/5.1.0).

Visual Studio 2012 and 2013 support has been dropped due to new requirements imposed by Microsoft to speed up loading time with AsyncPackage. The last stable release supporting Visual Studio 2012 and 2013 can however be downloaded [here](https://github.com/mayerwin/vs-customize-window-title/releases/tag/3.8.1).

Visual Studio 2010 support has been dropped due to limitations imposed by Microsoft's VSIX format to support Visual Studio 2017. The last stable release supporting Visual Studio 2010 can however be downloaded [here](https://github.com/mayerwin/vs-customize-window-title/releases/tag/3.3.6).

You are welcome to contribute to this project!
