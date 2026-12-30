    namespace Ara3D.Parakeet.Grammars
{
    public class PlatoGrammar : PlatoTokenGrammar
    {
        public new static readonly PlatoGrammar Instance = new PlatoGrammar();
        public override Rule StartRule => File;

        // Recovery on error 

        public Rule AdvanceOnFail => OnFail(Token.RepeatUntilPast(EOS | "}"));

        // Basic 
        public override Rule WS => Named((SpaceChars | Comment).ZeroOrMore());

        public Rule Comment => Named(CppStyleComment);
        public Rule CastExpression => Node(Parenthesized(TypeExpr) + Expression);
        public Rule PrefixOperator => Node(Symbols("++", "--", "!", "-", "+", "~"));
        public Rule Indexer => Node(Bracketed(Expression));

        public Rule PostfixOperator => Node(
            Symbols("++", "--")
            | MemberAccess
            | ConditionalMemberAccess
            | FunctionArgs
            | Indexer
            | TernaryOperation
            | BinaryOperation
            | IsOperation
            | AsOperation
        );

        // Expressions 
        public new Rule Identifier => Node(IdentifierFirstChar + IdentifierChar.ZeroOrMore());

        public Rule BinaryOperation => Node(Not("=>") + BinaryOperator + AdvanceOnFail + Expression);
        public Rule TernaryOperation => Node(Sym("?") + AdvanceOnFail + Expression + Sym(":") + Expression);
        public Rule ParenthesizedExpression => Node(ParenthesizedList(Expression));
        public Rule ArrayExpression => Node(BracketedList(Expression));

        public Rule ThrowExpression => Node(Keyword("throw") + AdvanceOnFail + Expression);
        public Rule LambdaParameter => Node(Identifier);
        public Rule LambdaParameters => Node(LambdaParameter | ParenthesizedList(LambdaParameter));
        public Rule LambdaBody => Node(CompoundStatement | Expression);
        public Rule LambdaExpr => Node(LambdaParameters + Sym("=>") + AdvanceOnFail + LambdaBody);
        public Rule MemberAccess => Node(Sym(".") + Identifier);
        public Rule ConditionalMemberAccess => Node(Sym("?.") + Identifier);
        public Rule TypeOf => Node(Keyword("typeof") + AdvanceOnFail + Parenthesized(TypeExpr));
        public Rule NameOf => Node(Keyword("nameof") + AdvanceOnFail + Parenthesized(Expression));
        public Rule Default => Node(Keyword("default") + AdvanceOnFail + Parenthesized(TypeExpr).Optional());
        public Rule InitializerClause => Node(Identifier + Sym("=") + AdvanceOnFail + Expression | Expression);
        public Rule Initializer => Node(BracedList(InitializerClause));
        public Rule ArraySizeSpecifier => Node(Bracketed(Expression));

        public Rule NewOperation => Node(Keyword("new") + AdvanceOnFail + TypeExpr.Optional() + FunctionArgs.Optional() +
                                         ArraySizeSpecifier.Optional() + Initializer.Optional());

        // A constructor call that writes its type's arguments: "List<Number>()", "Buffer<Number>(3)".
        // "Name<" could also start a comparison, so the whole "Name<Types>(" is looked for first and
        // the name must begin with a capital: "F(a < b, c > (d))" stays two comparisons.
        // Must precede Identifier in LeafExpression.
        public Rule GenericConstruction => Node(
            (UpperCaseLetter + IdentifierChar.ZeroOrMore() + WS + TypeArgList + "(").At()
            + AdvanceOnFail + TypeExpr + FunctionArgs);

        public Rule IsOperation => Node(Keyword("is") + AdvanceOnFail + TypeExpr + Identifier.Optional());
        public Rule AsOperation => Node(Keyword("as") + AdvanceOnFail + TypeExpr + Identifier.Optional());
        public Rule StringInterpolationContent => Node(Braced(Expression) | StringLiteralChar);
        public Rule StringInterpolation => Node("$" + AdvanceOnFail + "\"" + StringInterpolationContent.ZeroOrMore() + "\"");
        public Rule FunctionArgKeyword => Node(Keywords("ref", "out", "in", "params"));
        // `half: 0.5`. A name must be followed directly by its colon, so the ':' of `f(b ? x : y)` stays the conditional's.
        public Rule ArgumentName => Node(Identifier + Sym(":"));
        public Rule FunctionArg => Node(ArgumentName.Optional() + FunctionArgKeyword.ZeroOrMore() + Expression);
        public Rule FunctionArgs => Node(ParenthesizedList(FunctionArg));

        // Sum-type pattern matching (an EXPRESSION form, usable anywhere an expression is).
        // "match (scrutinee) { Case(a, b) => expr; Bare => expr; }". Binders are positional
        // identifiers bound to the case's fields in declaration order; a no-payload case arm omits
        // the parentheses. Must precede Identifier in LeafExpression so "match (x) { ... }" is not
        // parsed as an invocation of a function named "match".
        public Rule MatchArmBinders => Node(ParenthesizedList(Identifier));
        public Rule MatchArm => Node(Identifier + MatchArmBinders.Optional() + Sym("=>") + AdvanceOnFail + Expression + EOS);
        public Rule MatchExpression => Node(Keyword("match") + AdvanceOnFail + ParenthesizedExpression +
                                            Braced(MatchArm.ZeroOrMore(), AdvanceOnFail));

        public Rule LeafExpression => Node(
            LambdaExpr
            | CastExpression
            | ParenthesizedExpression
            | ArrayExpression
            | ThrowExpression
            | Literal
            | TypeOf
            | NameOf
            | Default
            | NewOperation
            | GenericConstruction
            | StringInterpolation
            | MatchExpression
            | Identifier
        );

        public Rule InnerExpression => Node(
            PrefixOperator.ZeroOrMore()
            + LeafExpression
            + PostfixOperator.ZeroOrMore());

        public Rule Expression => Node(
            Recursive(nameof(InnerExpression)));

        // Statements 
        public Rule EOS => Named(Sym(";"));
        public Rule ExpressionStatement => Node(Expression + AdvanceOnFail + EOS);
        public Rule ElseClause => Node(Keyword("else") + AdvanceOnFail + Statement);

        public Rule IfStatement =>
            Node(Keyword("if") + AdvanceOnFail + ParenthesizedExpression + Statement + ElseClause.Optional());

        public Rule WhileStatement => Node(Keyword("while") + AdvanceOnFail + ParenthesizedExpression + Statement);

        public Rule DoWhileStatement =>
            Node(Keyword("do") + AdvanceOnFail + Statement + Keyword("while") + ParenthesizedExpression + EOS);

        public Rule ReturnStatement => Node(Keyword("return") + AdvanceOnFail + Expression.Optional() + EOS);
        public Rule BreakStatement => Node(Keyword("break") + AdvanceOnFail + EOS);

        public Rule YieldStatement => Node(Keyword("yield") + AdvanceOnFail + (YieldReturn | YieldBreak));
        public Rule YieldReturn => Node(Keyword("return") + AdvanceOnFail + Expression + EOS);
        public Rule YieldBreak => Node(Keyword("break") + AdvanceOnFail + EOS);
        public Rule ContinueStatement => Node(Keyword("continue") + AdvanceOnFail + EOS);

        public Rule CompoundStatement => Node(Braced(Statement.ZeroOrMore(), AdvanceOnFail));
        public Rule CatchClause => Node(Keyword("catch") + AdvanceOnFail + Parenthesized(VarDecl) + CompoundStatement);
        public Rule FinallyClause => Node(Keyword("finally") + CompoundStatement);
        public Rule CaseClause => Node((Keyword("default") | Keyword("case") + AdvanceOnFail + Expression).Then(Statement));
        public Rule SwitchStatement => Node(Keyword("switch") + AdvanceOnFail + Braced(CaseClause.ZeroOrMore(), AdvanceOnFail));

        public Rule TryStatement => Node(Keyword("try") + AdvanceOnFail + CompoundStatement + CatchClause.Optional() +
                                         FinallyClause.Optional());

        public Rule ForEachStatement => Node(Keyword("foreach") + AdvanceOnFail + Sym("(") + TypeExpr + Identifier +
                                             Keyword("in") + Expression + Sym(")") + Statement);

        public Rule FunctionDeclStatement => Node(MethodDeclaration);
        public Rule ForLoopInit => Node(VarDecl.Optional());
        public Rule ForLoopInvariant => Node(Expression.Optional());
        public Rule ForLoopVariant => Node(List(Expression));

        public Rule ForStatement => Node(Keyword("for") + AdvanceOnFail + Sym("(") + ForLoopInit + EOS +
                                         ForLoopInvariant + EOS + ForLoopVariant + Sym(")") + Statement);

        public Rule ArrayInitializationValue => Node(BracedList(Expression));
        public Rule InitializationValue => Node(ArrayInitializationValue | Expression);
        public Rule Initialization => Node((Sym("=") + AdvanceOnFail + InitializationValue).Optional());
        public Rule VarWithInitialization => Node(Identifier + Initialization);
        public Rule VarDecl => Node(TypeExpr + ListOfAtLeastOne(VarWithInitialization));
        public Rule VarDeclStatement => Node(VarDecl + EOS);

        public Rule InnerStatement => Node(
            EOS
            | CompoundStatement
            | IfStatement
            | WhileStatement
            | DoWhileStatement
            | ReturnStatement
            | BreakStatement
            | ContinueStatement
            | ForStatement
            | ForEachStatement
            | FunctionDeclStatement
            | VarDeclStatement
            | TryStatement
            | YieldStatement
            | SwitchStatement
            | ExpressionStatement);

        public Rule Statement => Node(Recursive(nameof(InnerStatement)));
        public Rule QualifiedIdentifier => Node(List(Identifier, Sym(".")));
        public Rule TypeParameter => Node(Identifier);
        public Rule TypeParameterList => Node(AngleBracketedList(TypeParameter).Optional());

        public Rule ImplementsList => Node(Optional(Keyword("implements") + AdvanceOnFail + List(TypeExpr)));
        // The only functions whose bodies may construct the type (TKT-444): "sealed by CheckMesh, Merge".
        // Plato has no visibility, so this is how a proof type says which functions can build it.
        public Rule SealedList => Node(Optional(Keyword("sealed") + AdvanceOnFail + Keyword("by") + List(Identifier)));
        public Rule InheritsList => Node(Optional(Keyword("inherits") + AdvanceOnFail + List(TypeExpr)));
        // A bound names the variable it constrains exactly as the DECLARATION SPELLS IT: a type or
        // concept parameter is bare ("where T: Additive"), a library function's own signature
        // variable keeps its "$" ("where $T: Interpolatable"), because that is how the signature
        // itself writes it. One rule serves both so the clause reads identically wherever it sits.
        public Rule Constraint => Node((TypeVar | Identifier) + TypeAnnotation);
        public Rule ConstraintList => Node(Optional(Keyword("where") + AdvanceOnFail + List(Constraint)));

        // Optional affine-type modifier (roadmap Phase 6): "unique type List<T> { }".
        public Rule UniqueKeyword => Node(Keyword("unique"));

        // Sum-type (tagged-union) body: an "=" form used as an alternative to the braced field body.
        //   type FillRule = NonZero | EvenOdd;
        //   type PathSegment2D implements Value = Move(EndPoint: Point2D) | ... | Close;
        // A case is an Identifier optionally followed by a parenthesized "name: Type" list (same shape
        // as FunctionParameter). A no-payload case has no parentheses. At least one case is required
        // (an empty list "type X = ;" is rejected); cases are separated by "|" and terminated by ";".
        public Rule CaseDeclaration => Node(Identifier + FunctionParameterList.Optional());
        public Rule SumTypeBody => Node(Sym("=") + AdvanceOnFail + CaseDeclaration + (Sym("|") + CaseDeclaration).ZeroOrMore() + EOS);

        // Primitive-type declaration keyword (plato-367): "primitive Number implements Real { }".
        // A primitive is a type the compiler assumes to exist by name — its representation comes from
        // the runtime, not from this declaration. Syntactically identical to "type" in every other
        // respect; the keyword only records the fact, so the language is honest about which types
        // cannot be defined in Plato itself.
        public Rule PrimitiveKeyword => Node(Keyword("primitive"));

        // The "where" clause sits between the type parameters and "implements", the same position it
        // occupies on Concept (TypeParameterList + ConstraintList + InheritsList), so that both kinds of
        // declaration read identically: "<params> where <bounds> <base-list> { ... }".
        public Rule Type => Node(UniqueKeyword.Optional() + (PrimitiveKeyword | Keyword("type")) + AdvanceOnFail + Identifier + TypeParameterList + ConstraintList + ImplementsList + SealedList +
                                 (SumTypeBody | Braced(FieldDeclaration.ZeroOrMore(), AdvanceOnFail)));

        // Both "concept" (the original keyword) and "interface" are accepted.
        public Rule Concept => Node((Keyword("concept") | Keyword("interface")) + AdvanceOnFail + Identifier + TypeParameterList + ConstraintList + InheritsList +
                                    Braced(MethodDeclaration.ZeroOrMore(), AdvanceOnFail));

        public Rule Library =>
            Node(Keyword("library") + AdvanceOnFail + Identifier + Braced(MethodDeclaration.ZeroOrMore(), AdvanceOnFail));

        public Rule TopLevelDeclaration => Node(Library | Concept | Type);

        public Rule FunctionParameter => Node(Identifier + TypeAnnotation);
        public Rule FunctionParameterList => Node(ParenthesizedList(FunctionParameter));
        public Rule ExpressionBody => Node(Sym("=>") + AdvanceOnFail + Expression + EOS);
        public Rule FunctionBody => Node(ExpressionBody | CompoundStatement | EOS);
        public Rule TypeAnnotation => Node(Sym(":") + AdvanceOnFail + TypeExpr);

        // The "where" clause sits after the return type and before the body — the last thing in the
        // signature, exactly as it is the last thing before the body on Type and Concept
        // ("<params> where <bounds> <base-list> { ... }"). Everything after a function's return type
        // IS its body, so this is the only slot that keeps the reading "signature, then bounds on
        // that signature, then body":
        //     DeCasteljau(xs: Array<$T>, t: Number): $T where $T: Interpolatable => ...;
        public Rule MethodDeclaration =>
            Node(Identifier + FunctionParameterList + AdvanceOnFail + TypeAnnotation + ConstraintList + FunctionBody);

        public Rule FieldDeclaration => Node(Identifier + Sym(":") + TypeExpr + EOS);

        public Rule ArrayRankSpecifier => Node(Bracketed(Comma.ZeroOrMore()));
        public Rule ArrayRankSpecifiers => Node(ArrayRankSpecifier.ZeroOrMore());
        public Rule TypeArgList => Node(AngleBracketedList(TypeExpr));
        public Rule TypeVar => Node('$' + Identifier);
        public Rule SimpleTypeExpr => Node(Identifier);
        public Rule CompoundTypeExpr => Node(ParenthesizedList(TypeExpr));
        public Rule CompoundOrSimpleTypeExpr => Node(CompoundTypeExpr | SimpleTypeExpr | TypeVar);
        public Rule InnerTypeExpr => Node(CompoundOrSimpleTypeExpr + TypeArgList.Optional() + ArrayRankSpecifiers);
        public Rule TypeExpr => Node(Recursive(nameof(InnerTypeExpr)));

        public Rule File => Node(WS + TopLevelDeclaration.ZeroOrMore() + AdvanceOnFail + EndOfInput);
    }
}