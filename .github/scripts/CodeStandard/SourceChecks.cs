// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Zetori.CodeStandard
{
    internal static class SourceChecks
    {
        private static void Main()
        {
            while (Console.ReadLine() is string path)
            {
                var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetCompilationUnitRoot();
                foreach (var problem in Problems(root, path))
                    Console.WriteLine($"{path}: {problem}");
            }
        }

        private static IEnumerable<string> Problems(CompilationUnitSyntax root, string path)
        {
            string expected = ExpectedNamespace(path);
            if (root.Members.Count != 1 || root.Members[0] is not NamespaceDeclarationSyntax space || space.Name.ToString() != expected)
                yield return $"expected one block-scoped namespace {expected}";
            else if (space.Members.Count != 1 || TypeName(space.Members[0]) != ExpectedType(path, space.Members[0]))
                yield return $"expected one top-level type named {Path.GetFileNameWithoutExtension(path)}";

            foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                string name = method.Identifier.ValueText;
                if (name is not ("Awake" or "OnDestroy") || !method.Modifiers.Any(SyntaxKind.OverrideKeyword)) continue;
                bool callsBase = method.DescendantNodes().OfType<InvocationExpressionSyntax>()
                    .Any(call => call.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } member &&
                        member.Name.Identifier.ValueText == name);
                if (!callsBase) yield return $"line {Line(method.GetLocation())}: missing base.{name}()";
            }

            foreach (var assignment in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                if (assignment.IsKind(SyntaxKind.AddAssignmentExpression) &&
                    assignment.Left is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "SettingChanged" } access &&
                    access.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax owner } &&
                    owner.Identifier.ValueText == "CasterConfig")
                    yield return $"line {Line(assignment.GetLocation())}: use WatchSetting for component settings";

            foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
                if (invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "HorizontalArea" } &&
                    invocation.ArgumentList.Arguments.Any(argument => argument.Expression is AnonymousFunctionExpressionSyntax))
                    yield return $"line {Line(invocation.GetLocation())}: use a scoped surface row for inline controls";

            foreach (var clause in root.DescendantNodes().OfType<CatchClauseSyntax>())
                if (clause.Block.Statements.All(statement => statement is EmptyStatementSyntax))
                    yield return $"line {Line(clause.GetLocation())}: empty catch block";

            foreach (var trivia in root.DescendantTrivia())
            {
                if (trivia.Kind() is not (SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia or
                    SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia))
                    continue;

                int line = Line(trivia.GetLocation());
                if (line > 3)
                    yield return $"line {line}: comment outside the license header";
            }
        }

        private static int Line(Location location) => location.GetLineSpan().StartLinePosition.Line + 1;

        private static string? TypeName(MemberDeclarationSyntax member) => member switch
        {
            BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
            DelegateDeclarationSyntax declaration => declaration.Identifier.ValueText,
            _ => null
        };

        private static string ExpectedType(string path, MemberDeclarationSyntax member)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (member is TypeDeclarationSyntax type && type.Modifiers.Any(SyntaxKind.PartialKeyword) &&
                name.Split('.') is [var root, var feature] && SyntaxFacts.IsValidIdentifier(feature))
                return root;
            return name;
        }

        private static string ExpectedNamespace(string path) => path switch
        {
            "Tests/Zetori.Tests/Base/Config/Time.cs" or "Tests/Zetori.Tests/Base/MonoBehaviour.cs" => "UnityEngine",
            "Tests/Zetori.Tests/Base/Config/Toast.cs" => "Zetori.UI.Toasts",
            "Tests/Zetori.Tests/Base/Log.cs" => "Zetori.Base",
            _ => string.Join('.', new[] { "Zetori" }.Concat(path.Replace("Tests/Zetori.Tests/", "Tests/")
                .Replace(".github/scripts/", "").Split('/').SkipLast(1)))
        };
    }
}
