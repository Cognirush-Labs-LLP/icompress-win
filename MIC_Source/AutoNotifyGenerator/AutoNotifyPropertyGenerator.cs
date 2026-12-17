using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AutoNotifyGenerator
{
    /// <summary>
    /// Implements each <c>[AutoNotify] public partial T Name { get; set; }</c> over the private field named <c>name</c> in the same class,
    /// raising PropertyChanged on the UI thread when the value changes. The field keeps its default value, and code in the class that
    /// writes the field directly still skips the notification.
    /// The property is declared in user code rather than generated, so other source generators (JSON, WinRT binding) can see it.
    /// </summary>
    [Generator]
    public class AutoNotifyPropertyGenerator : ISourceGenerator
    {
        public void Initialize(GeneratorInitializationContext context)
        {
            // Uncomment to debug the generator.
            // System.Diagnostics.Debugger.Launch();

            context.RegisterForSyntaxNotifications(() => new PropertySyntaxReceiver());
        }

        public void Execute(GeneratorExecutionContext context)
        {
            if (!(context.SyntaxReceiver is PropertySyntaxReceiver receiver))
                return;

            INamedTypeSymbol? autoNotifyAttributeSymbol = context.Compilation
                .GetTypeByMetadataName("miCompressor.core.AutoNotifyAttribute");
            if (autoNotifyAttributeSymbol == null)
                return;

            var propertiesByClass = new Dictionary<INamedTypeSymbol, List<(PropertyDeclarationSyntax Syntax, IPropertySymbol Property, IFieldSymbol Field)>>(SymbolEqualityComparer.Default);

            foreach (var propertyDecl in receiver.CandidateProperties)
            {
                var semanticModel = context.Compilation.GetSemanticModel(propertyDecl.SyntaxTree);
                if (!(semanticModel.GetDeclaredSymbol(propertyDecl) is IPropertySymbol property) ||
                    !property.GetAttributes().Any(ad => SymbolEqualityComparer.Default.Equals(ad.AttributeClass, autoNotifyAttributeSymbol)))
                    continue;

                Location location = propertyDecl.Identifier.GetLocation();

                if (!property.IsPartialDefinition || property.IsStatic)
                {
                    Report(context, "GEN001", "Not a partial property",
                        $"[AutoNotify] property '{property.Name}' must be a non-static partial property without bodies, such as 'public partial bool {property.Name} {{ get; set; }}'.", location);
                    continue;
                }

                string fieldName = char.ToLowerInvariant(property.Name[0]) + property.Name.Substring(1);
                IFieldSymbol? field = property.ContainingType.GetMembers(fieldName).OfType<IFieldSymbol>().FirstOrDefault();
                if (field == null || field.IsStatic || field.IsConst || field.IsReadOnly || field.DeclaredAccessibility != Accessibility.Private)
                {
                    // Private, so code outside the class can't write the field and skip the notification.
                    Report(context, "GEN002", "Missing backing field",
                        $"[AutoNotify] property '{property.Name}' needs a private, mutable instance field named '{fieldName}' in '{property.ContainingType.Name}'.", location);
                    continue;
                }
                if (!SymbolEqualityComparer.Default.Equals(field.Type, property.Type))
                {
                    Report(context, "GEN003", "Backing field type differs",
                        $"[AutoNotify] property '{property.Name}' is '{property.Type.ToDisplayString()}' but field '{fieldName}' is '{field.Type.ToDisplayString()}'.", location);
                    continue;
                }

                if (!propertiesByClass.TryGetValue(property.ContainingType, out var list))
                {
                    list = new List<(PropertyDeclarationSyntax, IPropertySymbol, IFieldSymbol)>();
                    propertiesByClass.Add(property.ContainingType, list);
                }
                list.Add((propertyDecl, property, field));
            }

            foreach (var kvp in propertiesByClass)
            {
                if (kvp.Key.GetAttributes().Any(a => a.AttributeClass?.Name == "GeneratedBindableCustomPropertyAttribute") &&
                    !kvp.Key.AllInterfaces.Any(i => i.Name == "INotifyPropertyChanged"))
                    Report(context, "GEN004", "Bindings would never update",
                        $"'{kvp.Key.Name}' is used with {{Binding}}, so declare it as 'partial class {kvp.Key.Name} : INotifyPropertyChanged'. The WinRT generator can't see the interface when only this generator adds it, and bindings then never update.", kvp.Key.Locations[0]);

                string source = GeneratePartialClass(kvp.Key, kvp.Value);
                context.AddSource($"{kvp.Key.Name}_AutoNotify.g.cs", SourceText.From(source, Encoding.UTF8));
            }
        }

        private static void Report(GeneratorExecutionContext context, string id, string title, string message, Location location) =>
            context.ReportDiagnostic(Diagnostic.Create(
                new DiagnosticDescriptor(id, title, message, "SourceGenerator", DiagnosticSeverity.Error, isEnabledByDefault: true),
                location));

        /// <summary>
        /// Generates the partial class that implements INotifyPropertyChanged and the property bodies.
        /// </summary>
        private static string GeneratePartialClass(INamedTypeSymbol classSymbol, List<(PropertyDeclarationSyntax Syntax, IPropertySymbol Property, IFieldSymbol Field)> properties)
        {
            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated />");
            sb.AppendLine("#nullable enable");
            sb.AppendLine("using System;");
            sb.AppendLine("using System.ComponentModel;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using miCompressor.core;");
            sb.AppendLine();

            bool hasNamespace = !classSymbol.ContainingNamespace.IsGlobalNamespace;
            if (hasNamespace)
            {
                sb.AppendLine($"namespace {classSymbol.ContainingNamespace.ToDisplayString()}");
                sb.AppendLine("{");
            }

            sb.AppendLine($"partial class {classSymbol.Name} : INotifyPropertyChanged");
            sb.AppendLine("{");
            sb.AppendLine("    public event PropertyChangedEventHandler? PropertyChanged;");
            sb.AppendLine();
            sb.AppendLine("    protected void OnPropertyChanged(string propertyName) =>");
            sb.AppendLine("        UIThreadHelper.RunOnUIThread(() =>");
            sb.AppendLine("        {");
            sb.AppendLine("            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));");
            sb.AppendLine("        });");
            sb.AppendLine();

            foreach (var (syntax, property, field) in properties)
            {
                // The implementing part must repeat the declaration's modifiers and accessors exactly.
                string type = property.Type.ToDisplayString();
                sb.AppendLine($"    {syntax.Modifiers} {type} {property.Name}");
                sb.AppendLine("    {");
                foreach (var accessor in syntax.AccessorList!.Accessors)
                {
                    string modifiers = accessor.Modifiers.Count > 0 ? accessor.Modifiers + " " : "";
                    if (accessor.Keyword.Text == "get")
                    {
                        sb.AppendLine($"        {modifiers}get => {field.Name};");
                        continue;
                    }
                    sb.AppendLine($"        {modifiers}{accessor.Keyword.Text}");
                    sb.AppendLine("        {");
                    sb.AppendLine($"            if (!EqualityComparer<{type}>.Default.Equals({field.Name}, value))");
                    sb.AppendLine("            {");
                    sb.AppendLine($"                {field.Name} = value;");
                    sb.AppendLine($"                OnPropertyChanged(nameof({property.Name}));");
                    sb.AppendLine("            }");
                    sb.AppendLine("        }");
                }
                sb.AppendLine("    }");
                sb.AppendLine();
            }
            sb.AppendLine("}");
            if (hasNamespace)
                sb.AppendLine("}");
            return sb.ToString();
        }

        /// <summary>
        /// Collects property declarations that have at least one attribute.
        /// </summary>
        private class PropertySyntaxReceiver : ISyntaxReceiver
        {
            public List<PropertyDeclarationSyntax> CandidateProperties { get; } = new();

            public void OnVisitSyntaxNode(SyntaxNode syntaxNode)
            {
                if (syntaxNode is PropertyDeclarationSyntax propertyDeclaration &&
                    propertyDeclaration.AttributeLists.Count > 0)
                {
                    CandidateProperties.Add(propertyDeclaration);
                }
            }
        }
    }
}
