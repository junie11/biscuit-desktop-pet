# Biscuit, a little desktop pet

Biscuit is a small glowing pet that sits in the corner of your screen, on top of whatever you're working on, and cheers you up while you read.

![Cat, fox and axolotl pets in five colors](docs/pets.png)

It breathes, blinks, watches your mouse, naps, and says something kind every 10 to 20 minutes.

## Set it up

You need Windows 10 or 11. You don't need admin rights or any other software. (So far it has only been tested on Windows 11.)

1. On this page, click **Code**, then **Download ZIP**.
2. Find the ZIP in your Downloads folder. Right-click it, choose **Properties**, tick **Unblock** at the bottom, and click **OK**. If there's no Unblock box, skip this.
3. Right-click the ZIP and choose **Extract All**.
4. Open the extracted folder until you see `Install.ps1`. Right-click it and choose **Run with PowerShell**.
5. If setup asks to allow scripts for your account, read the message and type `y` if you're happy with it.
6. Setup then asks if you want a desktop icon. Type `y` or `n`.

Biscuit appears in the bottom-right corner. You can delete the ZIP and the extracted folder.

**To open it another time**, click **Start**, type `Biscuit` and press Enter. If you added the desktop icon, you can double-click that instead. To have it open by itself, right-click your pet and turn on **Start with Windows**.

## Play with it

| Do this | To |
| --- | --- |
| Click | Pet it |
| Drag | Move it anywhere |
| Right-click | Open the menu |

In the menu:

- **Creature:** Cat, Fox or Axolotl
- **Spirit:** Moon, Ember, Moss, Tide or Blossom
- **Size** and **Corner**
- **Santa hat:** on or off (December only)
- **Quiet:** no messages
- **Start with Windows:** opens Biscuit each time you sign in
- **Hide for 30 minutes:** handy when sharing your screen
- **Goodbye:** close it

## If something goes wrong

- **Setup says the files are marked as downloaded.** Do step 2, then extract the ZIP again.
- **Nothing appears when you open Biscuit.** It may already be open, perhaps hidden for 30 minutes. If not, open PowerShell and run the line below, which will show any error:
  ```powershell
  powershell -NoProfile -File "$env:LOCALAPPDATA\Biscuit\Biscuit.ps1"
  ```
- **It covers something you need.** Drag it out of the way, or make it smaller from the menu.

## Update or remove it

- **Update:** download the new ZIP and follow the setup steps again. Your pet's settings are kept.
- **Add or remove the desktop icon:** run setup again and answer differently, or just delete the icon. Biscuit stays in the Start menu.
- **Remove:** right-click your pet and choose **Goodbye**, then run `Uninstall.ps1` the same way you ran `Install.ps1`. If setup changed your script setting and you want to undo it, run `Set-ExecutionPolicy -Scope CurrentUser Undefined` in PowerShell.

## What it does on your computer

Biscuit doesn't use the internet or collect anything. It checks where your mouse is so its eyes can follow it. It saves only your menu choices and its position, in `%LOCALAPPDATA%\Biscuit\settings.txt`.

## Change what it says

The messages are in lists near the top of `Biscuit.cs`. Edit them in Notepad, run `Install.ps1` again, then close and reopen Biscuit.

| File | What it is |
| --- | --- |
| `Biscuit.cs` | How the pet behaves, and its messages |
| `cat.xaml` | The drawings of all three creatures |
| `Biscuit.ps1` | Starts the pet |
| `Install.ps1`, `Uninstall.ps1` | Add or remove it |
