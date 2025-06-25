# Tweeks

## Building on Linux

This project uses a simple `msbuild` wrapper script that relies on
Mono's `xbuild` tool. If you encounter errors running `./msbuild`,
install the `mono-xbuild` package:

```bash
sudo apt-get update
sudo apt-get install -y mono-xbuild
```

Then you can build the solution with:

```bash
./msbuild Tweeks.sln
```

If you prefer using the .NET SDK instead of Mono you can also run:

```bash
dotnet build Tweeks.sln -c Release
```

Make sure the `dotnet` command is available in your PATH. On Ubuntu you can
install it with:

```bash
sudo apt-get install -y dotnet-sdk-8.0
```
