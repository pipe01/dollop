ts-gen:
    tauri-ts-generator generate
    node scripts/stub_commands.ts > src/generated/commands_stub.ts

[working-directory: "generated/jellyfin_api"]
openapi-gen:
    openapi-to-rust generate
