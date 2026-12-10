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
