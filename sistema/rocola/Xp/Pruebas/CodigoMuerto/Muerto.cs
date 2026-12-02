// MUERTO: busca codigo muerto en rocola-xp con el compilador (Roslyn) y un analisis de alcance desde las raices.
//   dotnet run -- <csc.args> <carpeta del proyecto> <carpeta de salida>
// Raices: Main, [ModuleInitializer], [UnmanagedCallersOnly], lo que nombran los atributos. Alcance: referencias del codigo (por simbolo, no
// por texto), tipos instanciados (RTA) para lo virtual y las interfaces, y lo que llama el entorno (.NET) a los tipos instanciados.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

static class Muerto
{
    static CSharpCompilation comp;
    static readonly SymbolEqualityComparer Eq = SymbolEqualityComparer.Default;
    // dueno -> destinos (lecturas y usos); escrituras puras de campos aparte
    static readonly ConcurrentDictionary<ISymbol, ConcurrentDictionary<ISymbol, byte>> usa = new(SymbolEqualityComparer.Default);
    static readonly ConcurrentDictionary<ISymbol, ConcurrentDictionary<ISymbol, byte>> escribe = new(SymbolEqualityComparer.Default);
    static readonly ConcurrentDictionary<ISymbol, byte> raices = new(SymbolEqualityComparer.Default);
    static readonly ConcurrentDictionary<ISymbol, byte> inicHaceAlgo = new(SymbolEqualityComparer.Default);   // campos cuyo inicializador llama o crea algo

    static bool DeAqui(ISymbol s) { return s != null && s.ContainingAssembly != null && Eq.Equals(s.ContainingAssembly, comp.Assembly); }

    // el simbolo «de verdad» (definicion original, sin reducir, la parte que define); null si no interesa
    static ISymbol Norma(ISymbol s)
    {
        for (int vueltas = 0; vueltas < 8 && s != null; vueltas++)
        {
            switch (s)
            {
                case IAliasSymbol a: s = a.Target; continue;
                case IArrayTypeSymbol ar: s = ar.ElementType; continue;
                case IPointerTypeSymbol p: s = p.PointedAtType; continue;
                case IMethodSymbol m:
                    if (m.ReducedFrom != null) { s = m.ReducedFrom; continue; }
                    if (m.MethodKind == MethodKind.LocalFunction || m.MethodKind == MethodKind.AnonymousFunction) return null;
                    if (m.ConstructedFrom != null && !Eq.Equals(m.ConstructedFrom, m)) { s = m.ConstructedFrom; continue; }
                    if (!Eq.Equals(m.OriginalDefinition, m)) { s = m.OriginalDefinition; continue; }
                    if (m.PartialDefinitionPart != null) { s = m.PartialDefinitionPart; continue; }
                    if (m.AssociatedSymbol != null && (m.MethodKind == MethodKind.PropertyGet || m.MethodKind == MethodKind.PropertySet || m.MethodKind == MethodKind.EventAdd || m.MethodKind == MethodKind.EventRemove || m.MethodKind == MethodKind.EventRaise)) { s = m.AssociatedSymbol; continue; }
                    return DeAqui(m) ? m : null;
                case IPropertySymbol pr:
                    if (!Eq.Equals(pr.OriginalDefinition, pr)) { s = pr.OriginalDefinition; continue; }
                    if (pr.PartialDefinitionPart != null) { s = pr.PartialDefinitionPart; continue; }
                    return DeAqui(pr) ? pr : null;
                case IFieldSymbol f:
                    if (f.CorrespondingTupleField != null && !Eq.Equals(f.CorrespondingTupleField, f)) return null;
                    if (!Eq.Equals(f.OriginalDefinition, f)) { s = f.OriginalDefinition; continue; }
                    if (f.AssociatedSymbol != null) { s = f.AssociatedSymbol; continue; }
                    return DeAqui(f) ? f : null;
                case IEventSymbol e:
                    if (!Eq.Equals(e.OriginalDefinition, e)) { s = e.OriginalDefinition; continue; }
                    return DeAqui(e) ? e : null;
                case INamedTypeSymbol t:
                    if (t.IsTupleType || t.IsAnonymousType) return null;
                    if (!Eq.Equals(t.OriginalDefinition, t)) { s = t.OriginalDefinition; continue; }
                    return DeAqui(t) ? t : null;
                default: return null;
            }
        }
        return null;
    }

    static void Apunta(ConcurrentDictionary<ISymbol, ConcurrentDictionary<ISymbol, byte>> d, ISymbol dueno, ISymbol destino)
    {
        destino = Norma(destino);
        if (destino == null) return;
        if (dueno == null) { raices[destino] = 1; return; }
        d.GetOrAdd(dueno, _ => new ConcurrentDictionary<ISymbol, byte>(SymbolEqualityComparer.Default))[destino] = 1;
        // un tipo generico construido: tambien sus argumentos
    }

    sealed class Paseo : CSharpSyntaxWalker
    {
        readonly SemanticModel m;
        readonly Stack<ISymbol> duenos = new Stack<ISymbol>();
        int enAtributo;
        public Paseo(SemanticModel m) : base(SyntaxWalkerDepth.Node) { this.m = m; }
        ISymbol Dueno { get { return enAtributo > 0 ? null : (duenos.Count > 0 ? duenos.Peek() : null); } }

        void Con(ISymbol s, Action a) { s = s == null ? null : (Norma(s) ?? s); duenos.Push(s); try { a(); } finally { duenos.Pop(); } }
        void Usa(ISymbol s) { if (s != null) Apunta(usa, Dueno, s); }
        void UsaInfo(SymbolInfo i) { if (i.Symbol != null) Usa(i.Symbol); else foreach (ISymbol c in i.CandidateSymbols) Usa(c); }
        void Escribe(ISymbol s) { if (s != null) Apunta(escribe, Dueno, s); }

        public override void VisitClassDeclaration(ClassDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitClassDeclaration(n)); }
        public override void VisitStructDeclaration(StructDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitStructDeclaration(n)); }
        public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitInterfaceDeclaration(n)); }
        public override void VisitRecordDeclaration(RecordDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitRecordDeclaration(n)); }
        public override void VisitEnumDeclaration(EnumDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitEnumDeclaration(n)); }
        public override void VisitDelegateDeclaration(DelegateDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitDelegateDeclaration(n)); }
        public override void VisitMethodDeclaration(MethodDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitMethodDeclaration(n)); }
        public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax n)
        {
            IMethodSymbol c = m.GetDeclaredSymbol(n);
            // el constructor estatico: lo que hace es del tipo (corre al usarse el tipo)
            if (c != null && c.IsStatic) Con(c.ContainingType, () => base.VisitConstructorDeclaration(n));
            else Con(c, () => base.VisitConstructorDeclaration(n));
        }
        public override void VisitDestructorDeclaration(DestructorDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitDestructorDeclaration(n)); }
        public override void VisitOperatorDeclaration(OperatorDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitOperatorDeclaration(n)); }
        public override void VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitConversionOperatorDeclaration(n)); }
        public override void VisitPropertyDeclaration(PropertyDeclarationSyntax n)
        {
            ISymbol p = m.GetDeclaredSymbol(n);
            Con(p, () =>
            {
                foreach (AttributeListSyntax al in n.AttributeLists) Visit(al);
                Visit(n.Type);
                if (n.ExplicitInterfaceSpecifier != null) Visit(n.ExplicitInterfaceSpecifier);
                if (n.AccessorList != null) Visit(n.AccessorList);
                if (n.ExpressionBody != null) Visit(n.ExpressionBody);
            });
            if (n.Initializer != null) Con(p?.ContainingType, () => Visit(n.Initializer));   // el inicializador corre con el tipo
        }
        public override void VisitIndexerDeclaration(IndexerDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitIndexerDeclaration(n)); }
        public override void VisitEventDeclaration(EventDeclarationSyntax n) { Con(m.GetDeclaredSymbol(n), () => base.VisitEventDeclaration(n)); }
        public override void VisitFieldDeclaration(FieldDeclarationSyntax n) { Campos(n.AttributeLists, n.Declaration); }
        public override void VisitEventFieldDeclaration(EventFieldDeclarationSyntax n) { Campos(n.AttributeLists, n.Declaration); }
        void Campos(SyntaxList<AttributeListSyntax> atrs, VariableDeclarationSyntax d)
        {
            foreach (AttributeListSyntax al in atrs) Visit(al);
            foreach (VariableDeclaratorSyntax v in d.Variables)
            {
                ISymbol campo = m.GetDeclaredSymbol(v);
                Con(campo, () => Visit(d.Type));   // el tipo del campo es cosa del campo
                if (v.ArgumentList != null) Con(campo, () => Visit(v.ArgumentList));
                if (v.Initializer != null)
                {
                    // lo que hace el inicializador es del tipo (corre aunque nadie nombre el campo)
                    Con(campo?.ContainingType, () => Visit(v.Initializer));
                    if (campo != null && v.Initializer.Value.DescendantNodesAndSelf().Any(x => x is InvocationExpressionSyntax || x is ObjectCreationExpressionSyntax || x is ImplicitObjectCreationExpressionSyntax))
                        inicHaceAlgo[Norma(campo) ?? campo] = 1;
                }
            }
        }
        public override void VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax n) { base.VisitEnumMemberDeclaration(n); }
        public override void VisitAttribute(AttributeSyntax n) { enAtributo++; try { UsaInfo(m.GetSymbolInfo(n)); base.VisitAttribute(n); } finally { enAtributo--; } }
        public override void VisitGlobalStatement(GlobalStatementSyntax n) { Con(comp.GetEntryPoint(default), () => base.VisitGlobalStatement(n)); }

        // ---- los usos
        static bool SoloEscribe(SimpleNameSyntax n)
        {
            SyntaxNode e = n;
            if (n.Parent is MemberAccessExpressionSyntax ma && ma.Name == n) e = ma;
            SyntaxNode p = e.Parent;
            while (p is ParenthesizedExpressionSyntax) { e = p; p = p.Parent; }
            if (p is AssignmentExpressionSyntax a && a.Left == e && a.IsKind(SyntaxKind.SimpleAssignmentExpression)) return true;
            if (p is ArgumentSyntax arg && arg.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)) return true;
            return false;
        }
        void Nombre(SimpleNameSyntax n)
        {
            SymbolInfo i = m.GetSymbolInfo(n);
            ISymbol s = i.Symbol;
            if (s == null) { foreach (ISymbol c in i.CandidateSymbols) Usa(c); return; }
            if ((s is IFieldSymbol || s is IPropertySymbol) && SoloEscribe(n)) { Escribe(s); return; }
            Usa(s);
            // los argumentos de tipo de un metodo o tipo generico construido van como nombres aparte (se visitan)
        }
        public override void VisitIdentifierName(IdentifierNameSyntax n) { Nombre(n); }
        public override void VisitGenericName(GenericNameSyntax n) { Nombre(n); base.VisitGenericName(n); }
        public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitObjectCreationExpression(n); }
        public override void VisitImplicitObjectCreationExpression(ImplicitObjectCreationExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitImplicitObjectCreationExpression(n); }
        public override void VisitConstructorInitializer(ConstructorInitializerSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitConstructorInitializer(n); }
        public override void VisitPrimaryConstructorBaseType(PrimaryConstructorBaseTypeSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitPrimaryConstructorBaseType(n); }
        public override void VisitElementAccessExpression(ElementAccessExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitElementAccessExpression(n); }
        public override void VisitImplicitElementAccess(ImplicitElementAccessSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitImplicitElementAccess(n); }
        public override void VisitElementBindingExpression(ElementBindingExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitElementBindingExpression(n); }
        public override void VisitBinaryExpression(BinaryExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitBinaryExpression(n); }
        public override void VisitPrefixUnaryExpression(PrefixUnaryExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitPrefixUnaryExpression(n); }
        public override void VisitPostfixUnaryExpression(PostfixUnaryExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitPostfixUnaryExpression(n); }
        public override void VisitAssignmentExpression(AssignmentExpressionSyntax n)
        {
            if (!n.IsKind(SyntaxKind.SimpleAssignmentExpression)) UsaInfo(m.GetSymbolInfo(n));
            else if (n.Left is TupleExpressionSyntax || n.Left is DeclarationExpressionSyntax) { DeconstructionInfo d = m.GetDeconstructionInfo(n); if (d.Method != null) Usa(d.Method); }
            base.VisitAssignmentExpression(n);
        }
        public override void VisitCastExpression(CastExpressionSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitCastExpression(n); }
        public override void VisitForEachStatement(ForEachStatementSyntax n)
        {
            ForEachStatementInfo f = m.GetForEachStatementInfo(n);
            Usa(f.GetEnumeratorMethod); Usa(f.MoveNextMethod); Usa(f.CurrentProperty); Usa(f.DisposeMethod);
            base.VisitForEachStatement(n);
        }
        public override void VisitForEachVariableStatement(ForEachVariableStatementSyntax n)
        {
            ForEachStatementInfo f = m.GetForEachStatementInfo(n);
            Usa(f.GetEnumeratorMethod); Usa(f.MoveNextMethod); Usa(f.CurrentProperty); Usa(f.DisposeMethod);
            DeconstructionInfo d = m.GetDeconstructionInfo(n); if (d.Method != null) Usa(d.Method);
            base.VisitForEachVariableStatement(n);
        }
        public override void VisitAwaitExpression(AwaitExpressionSyntax n)
        {
            AwaitExpressionInfo a = m.GetAwaitExpressionInfo(n);
            Usa(a.GetAwaiterMethod); Usa(a.IsCompletedProperty); Usa(a.GetResultMethod);
            base.VisitAwaitExpression(n);
        }
        void DisposeDe(ITypeSymbol t)
        {
            if (t == null) return;
            foreach (ISymbol d in t.GetMembers("Dispose")) Usa(d);
        }
        public override void VisitUsingStatement(UsingStatementSyntax n)
        {
            if (n.Expression != null) DisposeDe(m.GetTypeInfo(n.Expression).Type);
            if (n.Declaration != null) DisposeDe(m.GetTypeInfo(n.Declaration.Type).Type);
            base.VisitUsingStatement(n);
        }
        public override void VisitLocalDeclarationStatement(LocalDeclarationStatementSyntax n)
        {
            if (!n.UsingKeyword.IsKind(SyntaxKind.None)) foreach (VariableDeclaratorSyntax v in n.Declaration.Variables) { if (m.GetDeclaredSymbol(v) is ILocalSymbol l) DisposeDe(l.Type); }
            base.VisitLocalDeclarationStatement(n);
        }
        public override void VisitInitializerExpression(InitializerExpressionSyntax n)
        {
            if (n.IsKind(SyntaxKind.CollectionInitializerExpression))
                foreach (ExpressionSyntax e in n.Expressions) UsaInfo(m.GetCollectionInitializerSymbolInfo(e));
            base.VisitInitializerExpression(n);
        }
        public override void VisitQueryExpression(QueryExpressionSyntax n) { base.VisitQueryExpression(n); }
        public override void VisitFromClause(FromClauseSyntax n) { QueryClauseInfo q = m.GetQueryClauseInfo(n); UsaInfo(q.CastInfo); UsaInfo(q.OperationInfo); base.VisitFromClause(n); }
        public override void VisitWhereClause(WhereClauseSyntax n) { UsaInfo(m.GetQueryClauseInfo(n).OperationInfo); base.VisitWhereClause(n); }
        public override void VisitSelectClause(SelectClauseSyntax n) { UsaInfo(m.GetSymbolInfo(n)); base.VisitSelectClause(n); }
    }

    // ------------------------------------------------------------------ el alcance
    static readonly HashSet<ISymbol> vivo = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    static readonly HashSet<ISymbol> seEscribe = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    static readonly HashSet<ISymbol> seLee = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    static readonly HashSet<INamedTypeSymbol> instanciado = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
    static readonly HashSet<ISymbol> virtualesVivos = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    static readonly Queue<ISymbol> cola = new Queue<ISymbol>();

    static void Vive(ISymbol s) { s = Norma(s); if (s != null && vivo.Add(s)) cola.Enqueue(s); }

    static ISymbol Anulado(ISymbol s)
    {
        switch (s) { case IMethodSymbol m: return m.OverriddenMethod; case IPropertySymbol p: return p.OverriddenProperty; case IEventSymbol e: return e.OverriddenEvent; default: return null; }
    }
    static bool EsVirtual(ISymbol s)
    {
        if (!(s is IMethodSymbol || s is IPropertySymbol || s is IEventSymbol)) return false;
        return s.IsVirtual || s.IsAbstract || s.IsOverride || (s.ContainingType != null && s.ContainingType.TypeKind == TypeKind.Interface);
    }
    // lo que el entorno puede llamar en un tipo instanciado: anula algo de fuera, o cumple una interfaz de fuera
    static void LoDelEntorno(INamedTypeSymbol t)
    {
        foreach (ISymbol mb in t.GetMembers())
        {
            if (mb is IMethodSymbol dm && dm.MethodKind == MethodKind.Destructor) { Vive(mb); continue; }
            ISymbol raiz = mb; ISymbol sig;
            while ((sig = Anulado(raiz)) != null) raiz = sig;
            if (!Eq.Equals(raiz, mb) && !DeAqui(raiz.OriginalDefinition)) Vive(mb);
        }
        foreach (INamedTypeSymbol i in t.AllInterfaces)
        {
            if (DeAqui(i.OriginalDefinition)) continue;
            foreach (ISymbol im in i.GetMembers())
            {
                ISymbol impl = t.FindImplementationForInterfaceMember(im);
                if (impl != null) Vive(impl);
            }
        }
    }
    static bool DerivaDe(INamedTypeSymbol t, INamedTypeSymbol b)
    {
        for (INamedTypeSymbol x = t; x != null; x = x.BaseType) if (Eq.Equals(x.OriginalDefinition, b)) return true;
        return false;
    }
    static void Implementa(INamedTypeSymbol t, ISymbol vm)
    {
        INamedTypeSymbol ct = vm.ContainingType;
        if (ct == null) return;
        if (ct.TypeKind == TypeKind.Interface)
        {
            foreach (INamedTypeSymbol i in t.AllInterfaces)
            {
                if (!Eq.Equals(i.OriginalDefinition, ct)) continue;
                foreach (ISymbol im in i.GetMembers(vm.Name))
                {
                    if (!Eq.Equals(Norma(im) ?? im.OriginalDefinition, vm)) continue;
                    ISymbol impl = t.FindImplementationForInterfaceMember(im);
                    if (impl != null) Vive(impl);
                }
            }
            return;
        }
        if (!DerivaDe(t, ct)) return;
        for (INamedTypeSymbol x = t; x != null && !Eq.Equals(x.OriginalDefinition, ct); x = x.BaseType)
        {
            bool hallado = false;
            foreach (ISymbol mb in x.GetMembers(vm.Name))
            {
                ISymbol a = mb;
                while ((a = Anulado(a)) != null)
                    if (Eq.Equals(Norma(a) ?? a.OriginalDefinition, vm)) { Vive(mb); hallado = true; break; }
            }
            if (hallado) break;
        }
    }
    static void Instancia(INamedTypeSymbol t)
    {
        t = t?.OriginalDefinition as INamedTypeSymbol;
        if (t == null || !DeAqui(t) || !instanciado.Add(t)) return;
        LoDelEntorno(t);
        foreach (ISymbol vm in virtualesVivos.ToArray()) Implementa(t, vm);
        if (t.BaseType != null) Instancia(t.BaseType);
    }
    static void Procesa(ISymbol s)
    {
        if (s is INamedTypeSymbol t)
        {
            if (t.ContainingType != null) Vive(t.ContainingType);
            if (t.BaseType != null) Vive(t.BaseType);
            foreach (ISymbol mb in t.GetMembers())
                if (mb is IMethodSymbol mm && (mm.MethodKind == MethodKind.UserDefinedOperator || mm.MethodKind == MethodKind.Conversion || mm.MethodKind == MethodKind.StaticConstructor)) Vive(mb);
            if (t.TypeKind == TypeKind.Struct || t.TypeKind == TypeKind.Enum || t.TypeKind == TypeKind.Delegate) Instancia(t);
        }
        else
        {
            if (s.ContainingType != null) Vive(s.ContainingType);
            if (s is IMethodSymbol c && c.MethodKind == MethodKind.Constructor) Instancia(c.ContainingType);
            if (EsVirtual(s) && virtualesVivos.Add(s)) foreach (INamedTypeSymbol it in instanciado.ToArray()) Implementa(it, s);
            // un metodo estatico de un tipo estatico... nada mas
        }
        if (usa.TryGetValue(s, out var d)) foreach (ISymbol x in d.Keys) { ISymbol nx = Norma(x); if (nx != null) seLee.Add(nx); Vive(x); }
        if (escribe.TryGetValue(s, out var e)) foreach (ISymbol x in e.Keys)
        {
            ISymbol nx = Norma(x); if (nx == null) continue;
            seEscribe.Add(nx);
            if (nx is IPropertySymbol) Vive(nx);   // escribir una propiedad corre su «set»
            else if (nx.ContainingType != null) Vive(nx.ContainingType);
        }
    }

    // ------------------------------------------------------------------ el informe
    static string Carpeta(string ruta, string baseDir)
    {
        string rel = Path.GetRelativePath(baseDir, ruta).Replace('\\', '/');
        if (rel.StartsWith("../")) return "Enlazados";
        int i = rel.IndexOf('/'); return i < 0 ? "(raiz)" : rel.Substring(0, i);
    }
    static IEnumerable<INamedTypeSymbol> Tipos(INamespaceOrTypeSymbol n)
    {
        foreach (ISymbol m in n.GetMembers())
        {
            if (m is INamespaceSymbol ns) foreach (INamedTypeSymbol t in Tipos(ns)) yield return t;
            else if (m is INamedTypeSymbol t)
            {
                yield return t;
                foreach (INamedTypeSymbol a in Tipos(t)) yield return a;
            }
        }
    }
    static string Nombre(ISymbol s) { return s.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat); }
    static string NombreMeta(INamedTypeSymbol t)
    {
        string n = t.MetadataName;
        if (t.ContainingType != null) return NombreMeta(t.ContainingType) + "_" + n;
        string ns = t.ContainingNamespace == null || t.ContainingNamespace.IsGlobalNamespace ? "" : t.ContainingNamespace.ToDisplayString();
        return ns.Length > 0 ? ns + "." + n : n;
    }
    static string Limpia(string s)
    {
        StringBuilder sb = new StringBuilder(s.Length);
        foreach (char c in s) sb.Append((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ? c : '_');
        return sb.ToString();
    }
    static bool Lugar(ISymbol s, out string ruta, out int linea, out int lineas)
    {
        ruta = null; linea = 0; lineas = 0;
        bool hay = false;
        foreach (SyntaxReference r in s.DeclaringSyntaxReferences)
        {
            SyntaxNode n = r.GetSyntax();
            if (n is VariableDeclaratorSyntax v && v.Parent is VariableDeclarationSyntax vd && vd.Variables.Count == 1 && vd.Parent != null) n = vd.Parent;
            FileLinePositionSpan sp = n.GetLocation().GetLineSpan();
            if (!hay) { ruta = sp.Path; linea = sp.StartLinePosition.Line + 1; hay = true; }
            lineas += sp.EndLinePosition.Line - sp.StartLinePosition.Line + 1;
        }
        return hay;
    }

    // ------------------------------------------------------------------ que se puede QUITAR y que lineas
    static bool EsVideo(string ruta) { string n = Path.GetFileName(ruta); return n.IndexOf("Video", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Mpv", StringComparison.OrdinalIgnoreCase) >= 0; }
    static bool TodoMayusculas(string n) { bool letra = false; foreach (char c in n) { if (char.IsLower(c)) return false; if (char.IsLetter(c)) letra = true; } return letra && n.Length >= 3; }
    static SyntaxNode NodoDe(SyntaxReference r)
    {
        SyntaxNode n = r.GetSyntax();
        if (n is VariableDeclaratorSyntax v && v.Parent is VariableDeclarationSyntax vd && vd.Parent != null) return vd.Parent;   // la declaracion entera del campo
        return n;
    }
    // las lineas [desde, hasta] (desde 1) de un nodo con sus comentarios de encima; null si no ocupa lineas enteras
    static (int desde, int hasta)? Lineas(SyntaxNode n, out string porque)
    {
        porque = null;
        SourceText t = n.SyntaxTree.GetText();
        int ini = n.SpanStart, fin = n.Span.End;
        TextLine l0 = t.Lines.GetLineFromPosition(ini), l1 = t.Lines.GetLineFromPosition(fin > ini ? fin - 1 : fin);
        if (t.ToString(TextSpan.FromBounds(l0.Start, ini)).Trim().Length > 0) { porque = "comparte linea (delante)"; return null; }
        string resto = t.ToString(TextSpan.FromBounds(fin, l1.End)).Trim();
        if (resto.Length > 0 && !resto.StartsWith("//")) { porque = "comparte linea (detras)"; return null; }
        // directivas dentro: tienen que cerrar dentro
        int abre = 0;
        foreach (SyntaxTrivia tr in n.DescendantTrivia(descendIntoTrivia: true))
        {
            if (tr.SpanStart < ini) continue;   // (las de encima se miran aparte)
            if (tr.IsKind(SyntaxKind.IfDirectiveTrivia) || tr.IsKind(SyntaxKind.RegionDirectiveTrivia)) abre++;
            else if (tr.IsKind(SyntaxKind.EndIfDirectiveTrivia) || tr.IsKind(SyntaxKind.EndRegionDirectiveTrivia)) { abre--; if (abre < 0) { porque = "directivas"; return null; } }
            else if ((tr.IsKind(SyntaxKind.ElseDirectiveTrivia) || tr.IsKind(SyntaxKind.ElifDirectiveTrivia)) && abre == 0) { porque = "directivas"; return null; }
        }
        if (abre != 0) { porque = "directivas"; return null; }
        // los comentarios de justo encima (sin renglon en blanco en medio) se van con el
        int primera = l0.LineNumber;
        for (int k = l0.LineNumber - 1; k >= 0; k--)
        {
            string txt = t.Lines[k].ToString().Trim();
            if (txt.StartsWith("//") && !txt.StartsWith("// ROCOLA OS")) primera = k; else break;
        }
        return (primera + 1, l1.LineNumber + 1);
    }
    static void Quitar(INamedTypeSymbol[] tipos, string baseDir, string salida)
    {
        // 1) los candidatos: cada simbolo muerto con su motivo para dejarlo (o null)
        var cand = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);   // simbolo -> motivo para DEJARLO (null: se quita)
        var claseDe = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
        HashSet<ISymbol> tiposMuertos = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (INamedTypeSymbol t in tipos)
        {
            if (t.IsImplicitlyDeclared || t.Name.StartsWith("<") || t.DeclaringSyntaxReferences.Length == 0) continue;
            if (!vivo.Contains(t))
            {
                tiposMuertos.Add(t);
                if (t.ContainingType != null && tiposMuertos.Contains(t.ContainingType)) continue;
                cand[t] = null; claseDe[t] = "tipo";
                continue;
            }
            bool tablaDeEnlace = t.GetMembers().OfType<IMethodSymbol>().Any(x => x.IsExtern);
            foreach (ISymbol mb in t.GetMembers())
            {
                if (mb.IsImplicitlyDeclared || mb is INamedTypeSymbol || mb.DeclaringSyntaxReferences.Length == 0) continue;
                ISymbol nm = Norma(mb) ?? mb;
                if (vivo.Contains(nm)) continue;
                string dejar = null, clase;
                switch (mb)
                {
                    case IMethodSymbol m:
                        if (m.MethodKind != MethodKind.Ordinary && m.MethodKind != MethodKind.Constructor && m.MethodKind != MethodKind.ExplicitInterfaceImplementation) continue;
                        clase = m.MethodKind == MethodKind.Constructor ? "constructor" : "metodo";
                        if (m.IsExtern) dejar = "enlace con una biblioteca";
                        else if (m.MethodKind == MethodKind.Constructor && m.Parameters.Length == 0 && m.DeclaredAccessibility == Accessibility.Private) dejar = "constructor privado a proposito";
                        break;
                    case IPropertySymbol pr:
                        clase = "propiedad";
                        bool auto = pr.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<PropertyDeclarationSyntax>().Any(x => x.AccessorList != null && x.AccessorList.Accessors.Any(ac => ac.Body == null && ac.ExpressionBody == null));
                        if (auto) { clase = "propiedad automatica"; if (t.TypeKind == TypeKind.Struct) dejar = "dato de un struct"; }
                        break;
                    case IEventSymbol: clase = "evento"; break;
                    case IFieldSymbol f:
                        if (t.TypeKind == TypeKind.Enum || f.AssociatedSymbol != null) continue;
                        clase = f.IsConst ? "constante" : "campo";
                        if (f.IsConst) { if (tablaDeEnlace || TodoMayusculas(f.Name)) dejar = "tabla de una interfaz de fuera"; }
                        else if (seEscribe.Contains(nm)) dejar = "solo se escribe (hay que tocar codigo vivo)";
                        else if (t.TypeKind == TypeKind.Struct && !f.IsStatic) dejar = "dato de un struct";
                        else if (t.GetAttributes().Any(x => x.AttributeClass?.Name == "StructLayoutAttribute")) dejar = "clase con disposicion fija";
                        else if (inicHaceAlgo.ContainsKey(nm)) dejar = "su inicializador hace algo";
                        break;
                    default: continue;
                }
                // lo que una interfaz o una base abstracta OBLIGA a tener
                if (dejar == null && (mb is IMethodSymbol || mb is IPropertySymbol || mb is IEventSymbol))
                {
                    foreach (INamedTypeSymbol i in t.AllInterfaces)
                    {
                        foreach (ISymbol im in i.GetMembers(mb is IMethodSymbol mm && mm.MethodKind == MethodKind.ExplicitInterfaceImplementation ? im_nombre(mm) : mb.Name))
                        {
                            ISymbol impl = t.FindImplementationForInterfaceMember(im);
                            if (impl == null || !Eq.Equals(Norma(impl) ?? impl, nm)) continue;
                            ISymbol nim = Norma(im);
                            if (nim == null || vivo.Contains(nim)) dejar = "lo pide una interfaz";
                            else interfazDe[nm] = nim;   // se puede quitar solo si se quita tambien el de la interfaz
                        }
                    }
                    ISymbol an = Anulado(mb);
                    if (dejar == null && an != null && an.IsAbstract) { ISymbol nan = Norma(an); if (nan == null || vivo.Contains(nan)) dejar = "lo pide una clase abstracta"; else interfazDe[nm] = nan; }
                }
                cand[nm] = dejar; claseDe[nm] = clase;
            }
        }
        // un virtual o abstracto muerto con un «override» que se queda: se queda
        foreach (INamedTypeSymbol t in tipos)
            foreach (ISymbol mb in t.GetMembers())
            {
                ISymbol an = Anulado(mb); if (an == null) continue;
                ISymbol nan = Norma(an), nm = Norma(mb) ?? mb;
                if (nan == null || !cand.ContainsKey(nan)) continue;
                bool seVa = cand.TryGetValue(nm, out string d) ? d == null : (t != null && tiposMuertos.Contains(t));
                if (!seVa && cand[nan] == null) cand[nan] = "tiene un override que se queda";
            }
        // 2) las lineas de cada uno (y por archivo: videos, enlazados, generados)
        var lineasDe = new Dictionary<ISymbol, List<(string ruta, int desde, int hasta)>>(SymbolEqualityComparer.Default);
        var porNodo = new Dictionary<SyntaxNode, List<ISymbol>>();
        foreach (ISymbol sy in cand.Keys.ToArray())
        {
            foreach (SyntaxReference r in sy.DeclaringSyntaxReferences)
            {
                SyntaxNode n = NodoDe(r);
                if (!porNodo.TryGetValue(n, out var ls)) porNodo[n] = ls = new List<ISymbol>();
                ls.Add(sy);
            }
            if (sy is IMethodSymbol pm && pm.PartialImplementationPart != null)
                foreach (SyntaxReference r in pm.PartialImplementationPart.DeclaringSyntaxReferences) { SyntaxNode n = NodoDe(r); if (!porNodo.TryGetValue(n, out var ls)) porNodo[n] = ls = new List<ISymbol>(); ls.Add(sy); }
        }
        foreach (var kv in porNodo)
        {
            SyntaxNode n = kv.Key;
            string ruta = n.SyntaxTree.FilePath, rel = Path.GetRelativePath(baseDir, ruta).Replace('\\', '/');
            string dejar = null;
            if (rel.StartsWith("../")) dejar = "archivo enlazado del programa retirado";
            else if (rel.StartsWith("obj/")) dejar = "generado";
            else if (EsVideo(ruta)) dejar = "videos congelados";
            // una declaracion de varios campos: todos o ninguno
            if (dejar == null && n is BaseFieldDeclarationSyntax fd && fd.Declaration.Variables.Count != kv.Value.Count) dejar = "comparte declaracion con otros que se usan";
            (int, int)? li = null;
            if (dejar == null) { li = Lineas(n, out string pq); if (li == null) dejar = pq; }
            foreach (ISymbol sy in kv.Value)
            {
                if (dejar != null) { if (cand[sy] == null) cand[sy] = dejar; continue; }
                if (!lineasDe.TryGetValue(sy, out var l)) lineasDe[sy] = l = new List<(string, int, int)>();
                l.Add((rel, li.Value.Item1, li.Value.Item2));
            }
        }
        // 3) el cierre: lo que se DEJA (muerto o no) no puede nombrar algo que se quita
        bool cambio = true;
        Func<ISymbol, IEnumerable<ISymbol>> destinos = o =>
        {
            IEnumerable<ISymbol> r = Enumerable.Empty<ISymbol>();
            if (usa.TryGetValue(o, out var d)) r = r.Concat(d.Keys);
            if (escribe.TryGetValue(o, out var e)) r = r.Concat(e.Keys);
            return r;
        };
        Func<ISymbol, bool> seQuita = null;
        seQuita = x =>
        {
            if (x == null) return false;
            if (cand.TryGetValue(x, out string d)) return d == null;
            for (INamedTypeSymbol ct = x as INamedTypeSymbol ?? x.ContainingType; ct != null; ct = ct.ContainingType) if (cand.TryGetValue(ct, out string dt)) return dt == null;
            return false;
        };
        Action<ISymbol, string> deja = (x, porque) =>
        {
            if (cand.ContainsKey(x)) { if (cand[x] == null) { cand[x] = porque; cambio = true; } return; }
            for (INamedTypeSymbol ct = x as INamedTypeSymbol ?? x.ContainingType; ct != null; ct = ct.ContainingType) if (cand.ContainsKey(ct)) { if (cand[ct] == null) { cand[ct] = porque; cambio = true; } return; }
        };
        while (cambio)
        {
            cambio = false;
            foreach (ISymbol o in usa.Keys.Concat(escribe.Keys).Distinct<ISymbol>(SymbolEqualityComparer.Default).ToArray())
            {
                if (seQuita(o)) continue;   // el que nombra tambien se va
                foreach (ISymbol d in destinos(o)) if (seQuita(d)) deja(d, "lo nombra algo que se queda: " + Nombre(o));
            }
            foreach (var kv in interfazDe) if (cand.TryGetValue(kv.Key, out string dk) && dk == null && !seQuita(kv.Value)) { cand[kv.Key] = "lo pide una interfaz o una base que se queda"; cambio = true; }
        }
        // 4) a los archivos
        using (StreamWriter wq = new StreamWriter(Path.Combine(salida, "quitar.tsv")))
        using (StreamWriter wd = new StreamWriter(Path.Combine(salida, "dejar.tsv")))
            foreach (var kv in cand.OrderBy(k => Nombre(k.Key), StringComparer.Ordinal))
            {
                if (kv.Value == null && lineasDe.TryGetValue(kv.Key, out var ls))
                    foreach (var l in ls) wq.WriteLine(l.ruta + "\t" + l.desde + "\t" + l.hasta + "\t" + claseDe[kv.Key] + "\t" + Nombre(kv.Key));
                else
                {
                    Lugar(kv.Key, out string ruta, out int linea, out int lineas);
                    wd.WriteLine((ruta == null ? "" : Path.GetRelativePath(baseDir, ruta)) + "\t" + linea + "\t" + lineas + "\t" + claseDe[kv.Key] + "\t" + Nombre(kv.Key) + "\t" + (kv.Value ?? "sin lineas"));
                }
            }
        int nq = cand.Count(k => k.Value == null);
        Console.WriteLine("para quitar " + nq + ", se dejan " + (cand.Count - nq) + ": " + string.Join("; ", cand.Where(k => k.Value != null).GroupBy(k => k.Value.StartsWith("lo nombra") ? "lo nombra algo que se queda" : k.Value).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count())));
    }
    static readonly Dictionary<ISymbol, ISymbol> interfazDe = new Dictionary<ISymbol, ISymbol>(SymbolEqualityComparer.Default);
    static string im_nombre(IMethodSymbol explicito) { return explicito.ExplicitInterfaceImplementations.Length > 0 ? explicito.ExplicitInterfaceImplementations[0].Name : explicito.Name; }

    static int Main(string[] a)
    {
        string argsFile = a[0], baseDir = Path.GetFullPath(a[1]), salida = a[2];
        Directory.CreateDirectory(salida);
        List<string> args = CommandLineParser.SplitCommandLineIntoArguments(File.ReadAllText(argsFile), false).Skip(1).ToList();
        CSharpCommandLineArguments pa = CSharpCommandLineParser.Default.Parse(args, baseDir, null);
        foreach (Diagnostic d in pa.Errors.Where(x => x.Severity == DiagnosticSeverity.Error)) Console.Error.WriteLine("args: " + d);
        SyntaxTree[] arboles = pa.SourceFiles.AsParallel().AsOrdered().Select(f => { using (FileStream fs = File.OpenRead(f.Path)) return CSharpSyntaxTree.ParseText(SourceText.From(fs), pa.ParseOptions, f.Path); }).ToArray();
        List<MetadataReference> refs = pa.MetadataReferences.Select(r => (MetadataReference)MetadataReference.CreateFromFile(r.Reference, r.Properties)).ToList();
        // los avisos que el proyecto calla (variables y campos sin usar, codigo que no se alcanza): aqui se quieren ver
        CSharpCompilationOptions op = pa.CompilationOptions.WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic>()).WithGeneralDiagnosticOption(ReportDiagnostic.Default).WithConcurrentBuild(true);
        comp = CSharpCompilation.Create(pa.CompilationName ?? "rocola-xp", arboles, refs, op);
        Diagnostic[] diag = comp.GetDiagnostics().ToArray();
        int errores = diag.Count(d => d.Severity == DiagnosticSeverity.Error);
        Console.WriteLine("archivos " + arboles.Length + ", errores de compilacion " + errores);
        if (errores > 0) { foreach (Diagnostic d in diag.Where(d => d.Severity == DiagnosticSeverity.Error).Take(10)) Console.WriteLine("  " + d); return 2; }

        // 1) los avisos del compilador que hablan de codigo muerto
        string[] ids = { "CS0162", "CS0168", "CS0219", "CS0169", "CS0414", "CS0649", "CS8321", "CS0164", "CS0429", "CS0067" };
        using (StreamWriter w = new StreamWriter(Path.Combine(salida, "avisos.tsv")))
            foreach (Diagnostic d in diag.Where(d => ids.Contains(d.Id)).OrderBy(d => d.Location.GetLineSpan().Path).ThenBy(d => d.Location.GetLineSpan().StartLinePosition.Line))
            {
                FileLinePositionSpan sp = d.Location.GetLineSpan();
                w.WriteLine(d.Id + "\t" + Carpeta(sp.Path, baseDir) + "\t" + Path.GetRelativePath(baseDir, sp.Path) + "\t" + (sp.StartLinePosition.Line + 1) + "\t" + d.GetMessage());
            }

        // 2) el texto apagado por #if
        using (StreamWriter w = new StreamWriter(Path.Combine(salida, "apagado.tsv")))
            foreach (SyntaxTree t in arboles)
                foreach (SyntaxTrivia tr in t.GetRoot().DescendantTrivia(descendIntoTrivia: true))
                    if (tr.IsKind(SyntaxKind.DisabledTextTrivia))
                    {
                        FileLinePositionSpan sp = tr.GetLocation().GetLineSpan();
                        w.WriteLine(Carpeta(sp.Path, baseDir) + "\t" + Path.GetRelativePath(baseDir, sp.Path) + "\t" + (sp.StartLinePosition.Line + 1) + "\t" + (sp.EndLinePosition.Line - sp.StartLinePosition.Line));
                    }

        // 3) el grafo
        Parallel.ForEach(arboles, t => new Paseo(comp.GetSemanticModel(t)).Visit(t.GetRoot()));
        // el constructor de la base sin nombrar: cada constructor sin «: this(...)» llama al de la base sin argumentos
        INamedTypeSymbol[] tipos = Tipos(comp.Assembly.GlobalNamespace).ToArray();
        foreach (INamedTypeSymbol t in tipos)
        {
            if (t.TypeKind != TypeKind.Class || t.BaseType == null || !DeAqui(t.BaseType.OriginalDefinition)) continue;
            IMethodSymbol sinArgs = t.BaseType.OriginalDefinition.InstanceConstructors.FirstOrDefault(c => c.Parameters.Length == 0);
            if (sinArgs == null) continue;
            foreach (IMethodSymbol c in t.InstanceConstructors)
            {
                bool nombra = c.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<ConstructorDeclarationSyntax>().Any(x => x.Initializer != null);
                if (!nombra) Apunta(usa, c, sinArgs);
            }
        }
        // raices
        IMethodSymbol entrada = comp.GetEntryPoint(default);
        if (entrada != null) raices[entrada] = 1;
        foreach (INamedTypeSymbol t in tipos)
            foreach (ISymbol mb in t.GetMembers())
                foreach (AttributeData at in mb.GetAttributes())
                {
                    string n = at.AttributeClass?.Name ?? "";
                    if (n == "ModuleInitializerAttribute" || n == "UnmanagedCallersOnlyAttribute" || n == "DynamicDependencyAttribute") raices[mb] = 1;
                }
        foreach (ISymbol r in raices.Keys) Vive(r);
        while (cola.Count > 0) Procesa(cola.Dequeue());

        // 4) lo declarado y no alcanzado
        var filas = new List<(string carpeta, string archivo, int linea, int lineas, string clase, string nombre, string nota)>();
        HashSet<ISymbol> tiposMuertos = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        int declarados = 0;
        foreach (INamedTypeSymbol t in tipos)
        {
            if (t.IsImplicitlyDeclared || t.Name.StartsWith("<")) continue;
            declarados++;
            if (!Lugar(t, out string ruta, out int linea, out int lineas)) continue;
            if (!vivo.Contains(t))
            {
                tiposMuertos.Add(t);
                if (t.ContainingType != null && tiposMuertos.Contains(t.ContainingType)) continue;   // ya va con el de fuera
                filas.Add((Carpeta(ruta, baseDir), Path.GetRelativePath(baseDir, ruta), linea, lineas, "tipo " + t.TypeKind.ToString().ToLowerInvariant(), Nombre(t), ""));
                continue;
            }
            bool interop = t.TypeKind == TypeKind.Struct && t.GetAttributes().Any(x => x.AttributeClass?.Name == "StructLayoutAttribute");
            foreach (ISymbol mb in t.GetMembers())
            {
                if (mb.IsImplicitlyDeclared || mb is INamedTypeSymbol) continue;
                string clase; string nota = "";
                switch (mb)
                {
                    case IMethodSymbol m:
                        if (m.MethodKind != MethodKind.Ordinary && m.MethodKind != MethodKind.Constructor && m.MethodKind != MethodKind.ExplicitInterfaceImplementation) continue;
                        clase = m.MethodKind == MethodKind.Constructor ? "constructor" : "metodo";
                        if (m.IsExtern || m.GetAttributes().Any(x => x.AttributeClass?.Name == "DllImportAttribute" || x.AttributeClass?.Name == "LibraryImportAttribute")) clase = "p/invoke";
                        if (m.IsOverride) nota = "override";
                        else if (m.MethodKind == MethodKind.ExplicitInterfaceImplementation) nota = "interfaz explicita";
                        break;
                    case IPropertySymbol: clase = "propiedad"; if (mb.IsOverride) nota = "override"; break;
                    case IEventSymbol: clase = "evento"; break;
                    case IFieldSymbol f:
                        if (t.TypeKind == TypeKind.Enum) continue;
                        if (f.AssociatedSymbol != null) continue;
                        clase = f.IsConst ? "constante" : "campo";
                        if (interop) nota = "struct de interop";
                        break;
                    default: continue;
                }
                declarados++;
                ISymbol nm = Norma(mb) ?? mb;
                if (!Lugar(mb, out ruta, out linea, out lineas)) continue;
                if (!vivo.Contains(nm))
                {
                    if (mb is IFieldSymbol)
                    {
                        if (seEscribe.Contains(nm)) { clase += " (solo se escribe)"; }
                        if (inicHaceAlgo.ContainsKey(nm)) nota = (nota + " su inicializador hace algo").Trim();
                    }
                    filas.Add((Carpeta(ruta, baseDir), Path.GetRelativePath(baseDir, ruta), linea, lineas, clase, Nombre(mb), nota));
                }
                else if (mb is IPropertySymbol pp && !seLee.Contains(nm) && seEscribe.Contains(nm) && !pp.IsAbstract && !pp.IsOverride && !pp.IsVirtual
                    && pp.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<PropertyDeclarationSyntax>().Any(x => x.AccessorList != null && x.AccessorList.Accessors.All(ac => ac.Body == null && ac.ExpressionBody == null)))
                    filas.Add((Carpeta(ruta, baseDir), Path.GetRelativePath(baseDir, ruta), linea, lineas, "propiedad (solo se escribe)", Nombre(mb), nota));
            }
        }
        using (StreamWriter w = new StreamWriter(Path.Combine(salida, "muerto.tsv")))
            foreach (var f in filas.OrderBy(x => x.carpeta).ThenBy(x => x.archivo).ThenBy(x => x.linea))
                w.WriteLine(f.carpeta + "\t" + f.archivo + "\t" + f.linea + "\t" + f.lineas + "\t" + f.clase + "\t" + f.nombre + "\t" + f.nota);
        Console.WriteLine("declarados " + declarados + ", alcanzados " + vivo.Count + ", sin alcanzar " + filas.Count + " (" + filas.Sum(x => x.lineas) + " lineas)");
        foreach (var g in filas.GroupBy(x => x.carpeta).OrderBy(g => g.Key))
            Console.WriteLine("  " + g.Key + ": " + g.Count() + " (" + g.Sum(x => x.lineas) + " lineas): " + string.Join(", ", g.GroupBy(x => x.clase.Split(' ')[0]).OrderByDescending(k => k.Count()).Select(k => k.Key + " " + k.Count())));
        Quitar(tipos, baseDir, salida);
        // las clases vivas (alguien las nombra) que NUNCA se crean: lo suyo que no es estatico no puede correr
        using (StreamWriter w = new StreamWriter(Path.Combine(salida, "nunca_se_crea.tsv")))
            foreach (INamedTypeSymbol t in tipos)
            {
                if (t.TypeKind != TypeKind.Class || t.IsStatic || t.IsImplicitlyDeclared || !vivo.Contains(t) || instanciado.Contains(t)) continue;
                int deInstancia = t.GetMembers().Count(mb => !mb.IsStatic && !mb.IsImplicitlyDeclared && !(mb is INamedTypeSymbol));
                if (deInstancia == 0) continue;
                if (!Lugar(t, out string ruta, out int linea, out int lineas)) continue;
                w.WriteLine(Carpeta(ruta, baseDir) + "\t" + Path.GetRelativePath(baseDir, ruta) + "\t" + linea + "\t" + lineas + "\t" + Nombre(t) + "\t" + deInstancia + " miembros de instancia" + (t.IsAbstract ? " (abstracta)" : ""));
            }
        // todos los metodos con su nombre como lo escribe NativeAOT (para cruzar con su mapa)
        using (StreamWriter w = new StreamWriter(Path.Combine(salida, "metodos.tsv")))
            foreach (INamedTypeSymbol t in tipos)
            {
                if (t.IsImplicitlyDeclared) continue;
                string tn = "rocola_xp_" + Limpia(NombreMeta(t));
                foreach (ISymbol mb in t.GetMembers())
                {
                    if (!(mb is IMethodSymbol m) || m.IsAbstract || m.IsExtern) continue;
                    if (m.MethodKind == MethodKind.StaticConstructor) continue;
                    if (m.PartialImplementationPart == null && m.IsPartialDefinition) continue;   // una parcial sin cuerpo
                    ISymbol nm = Norma(m) ?? m;
                    bool v = vivo.Contains(nm);
                    Lugar(m.AssociatedSymbol != null && m.DeclaringSyntaxReferences.Length == 0 ? m.AssociatedSymbol : m, out string ruta, out int linea, out int lineas);
                    w.WriteLine(tn + "__" + Limpia(m.MetadataName) + "\t" + (v ? "vivo" : "muerto") + "\t" + (ruta == null ? "" : Path.GetRelativePath(baseDir, ruta)) + "\t" + linea + "\t" + lineas + "\t" + Nombre(m) + "\t" + (m.IsImplicitlyDeclared ? "implicito" : "") + "\t" + (m.IsStatic ? "estatico" : "instancia") + "\t" + (instanciado.Contains(t) || t.IsStatic || t.TypeKind != TypeKind.Class ? "" : "tipo sin crear"));
                }
            }
        // los nombres de todo lo vivo (para cruzar con el mapa de NativeAOT)
        File.WriteAllLines(Path.Combine(salida, "vivo.txt"), vivo.Select(Nombre).OrderBy(x => x, StringComparer.Ordinal));
        return 0;
    }
}
