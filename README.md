## How to Start

0. Install [Git](https://git-scm.com/) and [Unity Hub](https://unity.com/download).
1. Clone the repository:
   ```bash
   git clone https://github.com/nikolina-aleksic/Undertow.git
   ```
2. Open Unity Hub → **Add** → **Add project from disk** and select the `Undertow` folder.
3. Install and open the project with Unity version **6000.0.35f1**
4. On first open, Unity generates `Library/` automatically, so it may take a while.
5. Open the scene `lvl1` from `Assets/Scenes/` and press **Play** for Game mode.

## Controls

| Action | Input |
|---|---|
| Move | `W` `A` `S` `D` |
| Look around / move camera | Mouse |
| Jump | `Space` |

## Git Basics (for beginners)

Run these commands in the project folder (`Undertow`), using PowerShell, Git Bash or the terminal.

### Daily workflow

1. **Get the latest changes** before you start working:
   ```bash
   git pull
   ```
2. **Work in Unity**, then save the scene (**Ctrl+S**).
3. **See what you changed:**
   ```bash
   git status
   ```
4. **Stage all changes** (prepare them for saving):
   ```bash
   git add .
   ```
5. **Commit** (save a snapshot with a short description):
   ```bash
   git commit -m "Describe what you did"
   ```
6. **Push** (send your commits to GitHub):
   ```bash
   git push
   ```

### Working on your own branch

Don't work directly on `main`. Create your own branch:

```bash
git checkout -b your-branch-name
git push -u origin your-branch-name
```

After the first push, just use `git push`. To switch between branches:

```bash
git checkout main
git checkout your-branch-name
```

When your work is done, open a **Pull Request** on GitHub to merge your branch into `main`.

### Command cheat sheet

| Command | What it does |
|---|---|
| `git clone <url>` | Downloads the project from GitHub (only once) |
| `git pull` | Downloads the latest changes from GitHub |
| `git status` | Shows which files you changed |
| `git add .` | Stages all changed files |
| `git commit -m "message"` | Saves a snapshot of your changes locally |
| `git push` | Uploads your commits to GitHub |
| `git checkout -b name` | Creates a new branch and switches to it |
| `git checkout name` | Switches to an existing branch |
| `git log --oneline` | Shows the commit history |

### Tips

- Always **save the scene (Ctrl+S)** before committing, otherwise your changes won't be included.
- Always run **`git pull`** before you start working.
- Don't edit the **same scene or prefab** at the same time as someone else, since these files are hard to merge.
- Commit often, with small changes and clear messages.
- Never delete the `.meta` files, Unity needs them.
