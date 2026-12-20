# Generates TypeScript type definitions from controller definitions
ts-gen:
    dotnet run -v q --project src/Dollop -- generate-ts src/Dollop.Plugins.Interface.Desktop/Frontend/src/rpc.generated.ts

# Runs "pnpm dev" in the desktop plugin's frontend folder
[working-directory: "src/Dollop.Plugins.Interface.Desktop/Frontend"]
frontend-dev:
    pnpm dev

# Removes unused usings
fix-usings:
    dotnet format style Dollop.slnx --diagnostics IDE0005 --severity warn

# Interactive README screenshots at 1280x800, 2x (needs Sway, a Debug build and `just frontend-dev`)
screenshot *args:
    node scripts/screenshot.mjs {{args}}

[working-directory: "assets"]
gen-icons:
    magick -background none icon.svg -define icon:auto-resize=256,128,64,48,32,16 icon.ico
    magick -background none icon.svg -resize 50x50 PNG32:../packaging/msix/Assets/StoreLogo.png
    magick -background none icon.svg -resize 44x44 PNG32:../packaging/msix/Assets/Square44x44Logo.png
    magick -background none icon.svg -resize 100x100 -gravity center -extent 150x150 PNG32:../packaging/msix/Assets/Square150x150Logo.png
    magick -background none icon.svg -resize 16x16 -alpha set -depth 8 -colorspace sRGB -separate \
        -clone 3,0,1,2 -delete 0-3 \
        -set colorspace sRGB -combine -depth 8 rgba:../src/Dollop.Plugins.Interface.Linux/tray-icon.bin

# Path to a local clone of https://github.com/flatpak/flatpak-builder-tools
flatpak_builder_tools := env("FLATPAK_BUILDER_TOOLS", "../flatpak-builder-tools")

# Regenerates the offline NuGet and pnpm source lists the Flatpak build needs
flatpak-sources:
    python3 {{flatpak_builder_tools}}/dotnet/flatpak-dotnet-generator.py packaging/flatpak/nuget-sources.json Dollop.slnx \
        --dotnet 11 --freedesktop 26.08 --runtime linux-x64 linux-arm64
    pipx run --spec {{flatpak_builder_tools}}/node flatpak-node-generator pnpm \
        src/Dollop.Plugins.Interface.Desktop/Frontend/pnpm-lock.yaml \
        --pnpm-store-version v11 -o packaging/flatpak/node-sources.json

# Builds and installs the Flatpak for the current user from the last commit on main
flatpak-build:
    flatpak run org.flatpak.Builder --user --install --force-clean --install-deps-from=flathub --repo=repo \
        build-flatpak packaging/flatpak/net.pipe01.Dollop.yml

# Runs Flathub's linter on the manifest and the last build
flatpak-lint:
    flatpak run --command=flatpak-builder-lint org.flatpak.Builder manifest packaging/flatpak/net.pipe01.Dollop.yml
    flatpak run --command=flatpak-builder-lint org.flatpak.Builder repo repo
