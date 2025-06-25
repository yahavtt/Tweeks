# Tweeks

## Building on Linux

This project ships with a helper script named `msbuild` that tries to use any
available MSBuild implementation. **Always invoke this script as `./msbuild`**
(note the `./`) so the wrapper can locate `dotnet`, `msbuild` or `xbuild` on your
system. If running `./msbuild` prints "MSBuild not found" you simply need to
install either Mono's build tools or the .NET SDK.

To install Mono on Ubuntu run:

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

After installation you can verify it worked by running:

```bash
dotnet --version
```
