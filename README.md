# Biscuit, a little desktop pet

Biscuit is a small glowing pet that sits in the corner of your screen, on top of whatever you're working on, and cheers you up while you read.

![Cat, fox and axolotl pets in five colors](docs/pets.png)

It keeps you company, naps when it feels like it, and now and then has something kind to say. It never makes a sound.

The rest is for you to find out. (Hint: be nice to it.)

## Set it up

You need Windows 10 or 11. You don't need admin rights or any other software. (So far it has only been tested on Windows 11.)

1. On this page, click **Code**, then **Download ZIP**.
2. Find the ZIP in your Downloads folder. Right-click it, choose **Properties**, tick **Unblock** at the bottom, and click **OK**. If there's no Unblock box, skip this.
3. Right-click the ZIP and choose **Extract All**.
4. Open the extracted folder until you see `Install.ps1`. Right-click it and choose **Run with PowerShell**.
5. If setup asks to allow scripts for your account, read the message and type `y` if you're happy with it. The setting stays on until you change it back.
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

- **Creature** and **Color:** pick your pet
- **Size** and **Corner:** fit it to your screen
- **Quiet:** no messages
- **Hide for 30 minutes:** handy when sharing your screen (open Biscuit again to bring your pet back sooner)
- **Start with Windows:** opens Biscuit each time you sign in
- **Goodbye:** close it

There are a few more things in there to try.

## If something goes wrong

- **Setup says the files are marked as downloaded.** Do step 2, then extract the ZIP again.
- **Nothing appears when you open Biscuit.** Give it a few seconds, then try once more. If it can't start, it shows a small box that says why.
- **It covers something you need.** Drag it out of the way, or make it smaller from the menu.

## Update or remove it

- **Update:** download the new ZIP and follow the setup steps again. Your pet's settings are kept.
- **Add or remove the desktop icon:** run setup again and answer differently, or just delete the icon. Biscuit stays in the Start menu.
- **Remove:** right-click your pet and choose **Goodbye**, then click **Start**, type `Uninstall Biscuit` and press Enter. If setup changed your script setting and you want to undo it, run `Set-ExecutionPolicy -Scope CurrentUser Undefined` in PowerShell.

## What it does on your computer

Biscuit doesn't use the internet or collect anything. It checks where your mouse is so its eyes can follow it. It saves only your menu choices, its position, a simple count of how much you've played with it, and the date you last did, in `%LOCALAPPDATA%\Biscuit\settings.txt`.

## How it runs

Biscuit isn't a ready-made app. Each time you open it, Windows PowerShell, which is already part of Windows, builds it from the code on this page and runs it. That's the small minimized window called **Biscuit** in your taskbar. You can leave it there; closing it closes your pet. In Task Manager it may show up as Windows PowerShell. If your computer blocks it, please don't try to get around that.

You can read everything it does: `Biscuit.cs` is the pet, `cat.xaml` is the drawing, `Biscuit.ps1` starts it, and `Install.ps1` and `Uninstall.ps1` add and remove it.

This is version 1.2. To see which one you have, right-click your pet and look at the bottom of the menu.

## Change what it says

The messages are in lists near the top of `Biscuit.cs` (spoilers!). Edit them in Notepad, run `Install.ps1` again, then close and reopen Biscuit.
