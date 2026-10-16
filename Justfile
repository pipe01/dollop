ts-gen:
    tauri-ts-generator generate

[working-directory: "generated/jellyfin_api"]
openapi-gen:
    openapi-to-rust generate
    ./add_derive.sh -i PartialOrd,Ord src/types.rs
