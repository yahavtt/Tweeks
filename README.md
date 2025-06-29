# Tweeks

## Building on Linux

This project ships with a helper script named `msbuild` that tries to use any
available MSBuild implementation. **Always invoke this script as `./msbuild`**
(note the `./`) so the wrapper can locate `dotnet`, `msbuild` or `xbuild` on your
system. If running `./msbuild` prints
"MSBuild not found. Install the 'dotnet-sdk-8.0' or 'mono-devel' package." then
you simply need to install either Mono's build tools or the .NET SDK.
A quick fix on Ubuntu is:

```bash
sudo apt-get update
sudo apt-get install -y dotnet-sdk-8.0 mono-devel
```

To install Mono on Ubuntu run:

```bash
sudo apt-get update
sudo apt-get install -y mono-complete
```

Then you can build the solution with:

```bash
./msbuild Tweeks.sln
```
If `dotnet` isn't installed, running `dotnet build` will fail with a *command not found* error. In that case simply use the `./msbuild` wrapper above which automatically locates any available MSBuild implementation.

If you prefer using the .NET SDK instead of Mono you can also run:

```bash
dotnet build Tweeks.sln -c Release
```

Make sure the `dotnet` command is available in your PATH. On Ubuntu you can
install it with:

```bash
sudo apt-get install -y dotnet-sdk-8.0
```

Because this project targets the classic .NET Framework, the reference
assemblies provided by `mono-devel` are also required when building with the
`dotnet` CLI. Install them with:

```bash
sudo apt-get install -y mono-devel
```

After installation you can verify it worked by running:

```bash
dotnet --version
```

You can then build the project using either tool:

```bash
dotnet build Tweeks/Tweeks.csproj -nologo
./msbuild Tweeks/Tweeks.csproj /nologo
```

### Troubleshooting
If `./msbuild` prints "MSBuild not found" or compilation fails with `Metadata file /mscorlib.dll could not be found`, install the build tools:
```bash
sudo apt-get update
sudo apt-get install -y dotnet-sdk-8.0 mono-devel
```
## Network monitor notes

The `NetworkOptimizer` component includes a live monitor for latency
measurements. It now performs multiple asynchronous pings to the detected
game server and discards the highest and lowest results to reduce spikes.
Packet loss is calculated over more samples and overall bandwidth usage is
displayed to mimic the network debug overlay shown in‑game. This results in
ping, loss and jitter values that much more closely mirror the statistics
reported by the game itself.
