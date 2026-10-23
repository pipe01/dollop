import * as ts from "typescript";
import fs from "node:fs";
import path from "node:path";

const commandsFilePath = path.join(import.meta.dirname, "/../src/generated/commands.ts");

const sourceFile = ts.createSourceFile(commandsFilePath, fs.readFileSync(commandsFilePath).toString(), ts.ScriptTarget.Latest);

const printer = ts.createPrinter({ newLine: ts.NewLineKind.LineFeed });

type Command = { name: string; functionType: ts.FunctionTypeNode; };
const commands: Command[] = [];

sourceFile.forEachChild(node => {
    if (ts.isFunctionDeclaration(node)) {
        commands.push({
            name: node.name!.text,
            functionType: ts.factory.createFunctionTypeNode(undefined, node.parameters, node.type!),
        });
    }
});

const stubsType = ts.factory.createTypeAliasDeclaration(
    [ts.factory.createModifier(ts.SyntaxKind.ExportKeyword)],
    "Stubs",
    [],
    ts.factory.createTypeLiteralNode(
        commands.map(cmd => ts.factory.createPropertySignature(
            [],
            cmd.name,
            ts.factory.createToken(ts.SyntaxKind.QuestionToken),
            cmd.functionType
        ))
    )
);

const windowAsAny = () => ts.factory.createParenthesizedExpression(
    ts.factory.createAsExpression(
        ts.factory.createIdentifier("window"),
        ts.factory.createToken(ts.SyntaxKind.AnyKeyword)
    )
);

const transformer: ts.TransformerFactory<ts.SourceFile> = (context) => {
    const visit: ts.Visitor = (node) => {
        if (ts.isFunctionDeclaration(node) && node.body) {
            const propertyName = "stub_" + node.name!.text;

            return ts.factory.updateFunctionDeclaration(
                node,
                [ts.factory.createModifier(ts.SyntaxKind.ExportKeyword)],
                node.asteriskToken,
                node.name,
                node.typeParameters,
                node.parameters,
                node.type,
                ts.factory.createBlock([
                    ts.factory.createIfStatement(
                        ts.factory.createPropertyAccessExpression(
                            windowAsAny(),
                            propertyName
                        ),
                        ts.factory.createBlock([
                            ts.factory.createReturnStatement(
                                ts.factory.createCallExpression(
                                    ts.factory.createPropertyAccessExpression(
                                        windowAsAny(),
                                        propertyName
                                    ),
                                    undefined,
                                    node.parameters.map(p => p.name as ts.Identifier)
                                )
                            ),
                        ]),
                        ts.factory.createThrowStatement(ts.factory.createStringLiteral(`Called missing stub ${node.name!.text}`)),
                    )
                ])
            )
        }

        return ts.visitEachChild(node, visit, context);
    };

    return (sf) => ts.visitNode(sf, visit) as ts.SourceFile;
};

const result = ts.transform(sourceFile, [transformer]);
const transScript = result.transformed[0];

// Slice the statements to remove the unused tauri import
const scriptWithStubs = ts.factory.updateSourceFile(transScript, [...transScript.statements.slice(1), stubsType])

console.log(printer.printFile(scriptWithStubs));

result.dispose();
