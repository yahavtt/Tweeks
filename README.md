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
