# Generates TypeScript type definitions from controller definitions
ts-gen:
    dotnet run -v q --project src/Dollop -- generate-ts src/Dollop.Plugins.Interface.Desktop/Frontend/src/rpc.generated.ts
