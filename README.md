# FlvInteractiveRebase

A command-line tool for editing FLV files at the tag level.

## What's "Interactive Rebase"

Flv Interactive Rebase is named after `git rebase -i`, whose design served as the main inspiration.

## Usage

```bash
.\FlvInteractiveRebase.exe parse input.flv tags.xml

.\FlvInteractiveRebase.exe build tags.xml output.flv
```

## Build

```bash
dotnet publish -c release -r win-x64
dotnet publish -c release -r osx-x64
dotnet publish -c release -r linux-x64
dotnet publish -c release -r linux-arm
```
