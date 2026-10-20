using Geowerkstatt.Interlis.Compiler.AST;
using Geowerkstatt.Interlis.Compiler.AST.Expression;
using Geowerkstatt.Interlis.Compiler.AST.Types;
using static Geowerkstatt.Interlis.Compiler.CompilationTestCase;
using static Geowerkstatt.Interlis.Compiler.TestTools;

namespace Geowerkstatt.Interlis.Compiler;

public class NamespaceTest
{
    // Name uniqueness within a namespace is enforced while building the AST (SetContentDictionary),
    // so duplicate-name cases can be tested with the modelDef rule. Visibility, qualification and
    // import resolution only happen later (full file), so those cases are compiler-comparison only.
    private static IEnumerable<CompilationTestCase> GetCases()
    {
        // Visibility, qualification, shadowing and import resolution span multiple models or topics
        // and only surface during full-file resolution, so these cases are compiler-comparison only.
        yield return FullFile(new(
            "Qualified and UNQUALIFIED import of same model",
            """
            MODEL ModelA AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    MyDomain = TEXT*20;
            END ModelA.
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                IMPORTS ModelA;
                IMPORTS UNQUALIFIED ModelA;
                TOPIC Topic =
                    CLASS ClassName =
                        Attr : MyDomain;
                        Other : ModelA.MyDomain;
                    END ClassName;
                END Topic;
            END ModelB.
            """,
            Description: "Both the unqualified and the qualified reference resolve against the merged import.",
            ExpectedInfo: ["Compile info at 8:24-8:30 Duplicate import of model 'ModelA', it is imported once and UNQUALIFIED if any of its imports is."],
            RefHB: "3.5.1-15",
            AssertOutput: false));

        yield return FullFile(new(
            "Repeated import of a missing model",
            """
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                IMPORTS UNQUALIFIED Missing;
                IMPORTS Missing;
            END ModelB.
            """,
            Description: "Each written name is a reference of its own (navigation, rename), so the missing model is reported at both.",
            ExpectedErrors:
            [
                "Could not resolve 'reference 'Missing' from ModelB' at 3:24-3:31",
                "Could not resolve 'reference 'Missing' from ModelB' at 4:12-4:19",
            ],
            ExpectedInfo: ["Compile info at 4:12-4:19 Duplicate import of model 'Missing', it is imported once and UNQUALIFIED if any of its imports is."],
            RefHB: "3.5.1-15",
            AssertOutput: false));

        yield return Rule(new(
            "Duplicate topic name in model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC TopicA =
                END TopicA;
                TOPIC TopicA =
                END TopicA;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:11 An element with name TopicA already exists in the scope Model."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(5, 4, 5, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "TopicA",
                        new TopicDef
                        {
                            Name = "TopicA",
                            NameLocations = { new RangePosition(1, 10, 1, 16), new RangePosition(2, 8, 2, 14) },
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Duplicate class name in topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassName =
                    END ClassName;
                    CLASS ClassName =
                    END ClassName;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 2:10-2:15 An element with name ClassName already exists in the scope Topic."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(7, 4, 7, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "Topic",
                        new TopicDef
                        {
                            Name = "Topic",
                            NameLocations = { new RangePosition(1, 10, 1, 15), new RangePosition(6, 8, 6, 13) },
                            Content =
                            {
                                {
                                    "ClassName",
                                    new ClassDef
                                    {
                                        Name = "ClassName",
                                        NameLocations = { new RangePosition(2, 14, 2, 23), new RangePosition(3, 12, 3, 21) },
                                    }
                                }
                            },
                        }
                    }
                },
            }));

        yield return FullFile(new(
            "Duplicate class name in topic extending its namesake",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Anpassung =
                    END Anpassung;
                    CLASS Anpassung EXTENDS Anpassung =
                    END Anpassung;
                END Topic;
            END Model.
            """,
            Description: """
                An EXTENDS does not make a second definition of the same name legal: names in a topic are unique
                (RefHB 3.5.4-1), and only an extending topic may extend an inherited class under its own name
                (EXTENDED, RefHB 3.5.3-8).
                """,
            ExpectedErrors: ["Compile error at 3:10-3:15 An element with name Anpassung already exists in the scope Topic."],
            RefHB: "3.5.4-1",
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB 3.5.4-1 requires unique names in a topic: we reject the second 'Anpassung', ili2c accepts it and emits two classes 'Model.Topic.Anpassung' in its IMD"));

        yield return Rule(new(
            "Duplicate attribute name in class",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassName =
                        Attr1 : TEXT*20;
                        Attr1 : TEXT*10;
                    END ClassName;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 3:14-3:23 An element with name Attr1 already exists in the scope ClassName."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(7, 4, 7, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "Topic",
                        new TopicDef
                        {
                            Name = "Topic",
                            NameLocations = { new RangePosition(1, 10, 1, 15), new RangePosition(6, 8, 6, 13) },
                            Content =
                            {
                                {
                                    "ClassName",
                                    new ClassDef
                                    {
                                        Name = "ClassName",
                                        NameLocations = { new RangePosition(2, 14, 2, 23), new RangePosition(5, 12, 5, 21) },
                                        Content =
                                        {
                                            {
                                                "Attr1",
                                                new AttributeDef
                                                {
                                                    Name = "Attr1",
                                                    NameLocations = { new RangePosition(3, 12, 3, 17) },
                                                    TypeDef = new TextType { Length = 20, Cardinality = new Cardinality { Min = 0, Max = 1 }, SourceRange = new RangePosition(3, 20, 3, 27) }
                                                }
                                            }
                                        },
                                    }
                                }
                            },
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Domain and topic with same name in model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Topic = TEXT*20;
                TOPIC Topic =
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:11 An element with name Topic already exists in the scope Model."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(5, 4, 5, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "Topic",
                        new DomainDef
                        {
                            Name = "Topic",
                            NameLocations = { new RangePosition(2, 8, 2, 13) },
                            TypeDef = new TextType { Length = 20, Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound }, SourceRange = new RangePosition(2, 16, 2, 23) }
                        }
                    }
                },
            }));

        yield return FullFile(new(
            "Attribute and multiple constraint with same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS Class =
                        Attr: 0..10;
                        MANDATORY CONSTRAINT Attr: Attr <> 5;
                        MANDATORY CONSTRAINT Attr: Attr <> 7;
                    END Class;
                END Topic;
            END Model.
            """,
            Description: """
                An attribute and any number of constraints may share a name: constraint names are for messages
                only and live in a separate list (ClassDef.Constraints), so they never collide with the namespace
                (ClassDef.Content). Hence no diagnostics and all three "Attr" coexist.
                """,
            RefHB: "3.5.4-1",
            Expected: TestTools.Build(() =>
            {
                // Hoisted so the resolved object paths can point their Target at this exact attribute.
                var attr = new AttributeDef
                {
                    Name = "Attr",
                    TypeDef = new DecimalType
                    {
                        Min = 0,
                        Max = 10,
                        Precision = 0,
                        Cardinality = new Cardinality { Min = 0, Max = 1 },
                    },
                };
                var classDef = new ClassDef
                {
                    Name = "Class",
                    Content = { { "Attr", attr } },
                    Constraints =
                    {
                        new MandatoryConstraint
                        {
                            Name = "Attr",
                            Condition = new ComparisonExpression
                            {
                                Operator = ComparisonExpression.ComparisonOperator.NotEqual,
                                FirstOperand = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("Attr") }, Target = attr }},
                                SecondOperand = new NumericConstant { Value = 5 },
                            },
                        },
                        new MandatoryConstraint
                        {
                            Name = "Attr",
                            Condition = new ComparisonExpression
                            {
                                Operator = ComparisonExpression.ComparisonOperator.NotEqual,
                                FirstOperand = new PathExpression { Reference = new Reference<IInterlisDefinition> { Path = { new("Attr") }, Target = attr }},
                                SecondOperand = new NumericConstant { Value = 7 },
                            },
                        },
                    },
                };

                return new InterlisEnvironment
                {
                    Version = 2.4,
                    Content =
                    {
                        { InternalModel.Interlis.Name, InternalModel.Interlis },
                        {
                            "Model",
                            new ModelDef
                            {
                                Name = "Model",
                                URI = "http://example.com",
                                Version = "1.0.0",
                                Imports =
                                {
                                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Target = InternalModel.Interlis, Path = { new(InternalModel.Interlis.Name) } }) }
                                },
                                Content =
                                {
                                    {
                                        "Topic",
                                        new TopicDef
                                        {
                                            Name = "Topic",
                                            Content =
                                            {
                                                { "Class", classDef },
                                            },
                                        }
                                    },
                                }
                            }
                        },
                    },
                };
            })));

        yield return Rule(new(
            "Duplicate structure name in model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                STRUCTURE StructName =
                END StructName;
                STRUCTURE StructName =
                END StructName;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:11 An element with name StructName already exists in the scope Model."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(5, 4, 5, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "StructName",
                        new ClassDef
                        {
                            Name = "StructName",
                            NameLocations = { new RangePosition(1, 14, 1, 24), new RangePosition(2, 8, 2, 18) },
                            IsStructure = true,
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Duplicate domain name in model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    D1 = TEXT*20;
                    D1 = TEXT*10;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:11 An element with name D1 already exists in the scope Model."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(4, 4, 4, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "D1",
                        new DomainDef
                        {
                            Name = "D1",
                            NameLocations = { new RangePosition(2, 8, 2, 10) },
                            TypeDef = new TextType { Length = 20, Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound }, SourceRange = new RangePosition(2, 13, 2, 20) }
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Duplicate domain name in topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    DOMAIN
                        LocalDom = TEXT*20;
                        LocalDom = TEXT*10;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 2:10-2:15 An element with name LocalDom already exists in the scope Topic."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(6, 4, 6, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "Topic",
                        new TopicDef
                        {
                            Name = "Topic",
                            NameLocations = { new RangePosition(1, 10, 1, 15), new RangePosition(5, 8, 5, 13) },
                            Content =
                            {
                                {
                                    "LocalDom",
                                    new DomainDef
                                    {
                                        Name = "LocalDom",
                                        NameLocations = { new RangePosition(3, 12, 3, 20) },
                                        TypeDef = new TextType { Length = 20, Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound }, SourceRange = new RangePosition(3, 23, 3, 30) }
                                    }
                                }
                            },
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Duplicate association name in topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                    END A;
                    CLASS B =
                    END B;
                    ASSOCIATION Assoc =
                        roleA -- A;
                        roleB -- B;
                    END Assoc;
                    ASSOCIATION Assoc =
                        roleC -- A;
                        roleD -- B;
                    END Assoc;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 2:10-2:15 An element with name Assoc already exists in the scope Topic."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(15, 4, 15, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "Topic",
                        new TopicDef
                        {
                            Name = "Topic",
                            NameLocations = { new RangePosition(1, 10, 1, 15), new RangePosition(14, 8, 14, 13) },
                            Content =
                            {
                                {
                                    "A",
                                    new ClassDef
                                    {
                                        Name = "A",
                                        NameLocations = { new RangePosition(2, 14, 2, 15), new RangePosition(3, 12, 3, 13) },
                                    }
                                },
                                {
                                    "B",
                                    new ClassDef
                                    {
                                        Name = "B",
                                        NameLocations = { new RangePosition(4, 14, 4, 15), new RangePosition(5, 12, 5, 13) },
                                    }
                                },
                                {
                                    "Assoc",
                                    new AssociationDef
                                    {
                                        Name = "Assoc",
                                        NameLocations = { new RangePosition(6, 20, 6, 25), new RangePosition(9, 12, 9, 17) },
                                        Content =
                                        {
                                            {
                                                "roleA",
                                                new AttributeDef
                                                {
                                                    Name = "roleA",
                                                    NameLocations = { new RangePosition(7, 12, 7, 17) },
                                                    TypeDef = new RoleType
                                                    {
                                                        Targets = { new RestrictedRef { Value = new Reference<IInterlisDefinition> { Path = { new("A") } } } },
                                                        Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                                    },
                                                }
                                            },
                                            {
                                                "roleB",
                                                new AttributeDef
                                                {
                                                    Name = "roleB",
                                                    NameLocations = { new RangePosition(8, 12, 8, 17) },
                                                    TypeDef = new RoleType
                                                    {
                                                        Targets = { new RestrictedRef { Value = new Reference<IInterlisDefinition> { Path = { new("B") } } } },
                                                        Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                                    },
                                                }
                                            },
                                        },
                                        Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                    }
                                },
                            },
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Duplicate role name in association",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS A =
                    END A;
                    CLASS B =
                    END B;
                    ASSOCIATION Assoc =
                        role -- A;
                        role -- B;
                    END Assoc;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 7:8-7:19 An element with name role already exists in the scope Assoc."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(11, 4, 11, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "Topic",
                        new TopicDef
                        {
                            Name = "Topic",
                            NameLocations = { new RangePosition(1, 10, 1, 15), new RangePosition(10, 8, 10, 13) },
                            Content =
                            {
                                {
                                    "A",
                                    new ClassDef
                                    {
                                        Name = "A",
                                        NameLocations = { new RangePosition(2, 14, 2, 15), new RangePosition(3, 12, 3, 13) },
                                    }
                                },
                                {
                                    "B",
                                    new ClassDef
                                    {
                                        Name = "B",
                                        NameLocations = { new RangePosition(4, 14, 4, 15), new RangePosition(5, 12, 5, 13) },
                                    }
                                },
                                {
                                    "Assoc",
                                    new AssociationDef
                                    {
                                        Name = "Assoc",
                                        NameLocations = { new RangePosition(6, 20, 6, 25), new RangePosition(9, 12, 9, 17) },
                                        Content =
                                        {
                                            {
                                                "role",
                                                new AttributeDef
                                                {
                                                    Name = "role",
                                                    NameLocations = { new RangePosition(7, 12, 7, 16) },
                                                    TypeDef = new RoleType
                                                    {
                                                        Targets = { new RestrictedRef { Value = new Reference<IInterlisDefinition> { Path = { new("A") } } } },
                                                        Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                                    },
                                                }
                                            },
                                        },
                                        Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                    }
                                },
                            },
                        }
                    }
                },
            }));

        yield return Rule(new(
            "Unit and domain with same name in model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                UNIT
                    m1 [m1];
                DOMAIN
                    m1 = TEXT*20;
            END Model.
            """,
            ExpectedErrors: ["Compile error at 1:6-1:11 An element with name m1 already exists in the scope Model."],
            RefHB: "3.5.4-1",
            RefHB23: "2.5.4-1",
            Versions: InterlisLanguage.All,
            Expected: new ModelDef
            {
                Name = "Model",
                NameLocations = { new RangePosition(0, 6, 0, 11), new RangePosition(5, 4, 5, 9) },
                URI = "http://example.com",
                Version = "1.0.0",
                Imports = { { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Path = { new(InternalModel.Interlis.Name) } }) } },
                Content =
                {
                    {
                        "m1",
                        new UnitDef
                        {
                            Term = "m1",
                            Name = "m1",
                            NameLocations = { new RangePosition(2, 12, 2, 14) },
                        }
                    }
                },
            }));

        yield return FullFile(new(
            "Local name shadows unqualified import",
            """
            MODEL ModelA AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    MyDomain = TEXT*20;
            END ModelA.
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                IMPORTS UNQUALIFIED ModelA;
                DOMAIN
                    MyDomain = TEXT*10;
                TOPIC Topic =
                    CLASS ClassName =
                        Attr : MyDomain;
                    END ClassName;
                END Topic;
            END ModelB.
            """,
            Description: """
                RefHB 3.5.4 defines no precedence between a local name and the same name from an UNQUALIFIED import,
                so the reference stays ambiguous. 'IMPORTS UNQUALIFIED INTERLIS' is an ordinary import too (RefHB
                3.5.1-16): swissTLM3D and swissBOUNDARIES3D define their own UUIDOID beside INTERLIS.UUIDOID.
                """,
            ExpectedErrors: ["Ambiguous 'reference 'MyDomain' from ModelB.Topic.ClassName' at 12:19-12:27 could be resolved to multiple targets: ModelB.MyDomain, ModelA.MyDomain"],
            RefHB: "3.5.4-11",
            RefHB23: "2.5.4-14",
            Versions: InterlisLanguage.All,
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB-silent (3.5.4 defines no local-vs-UNQUALIFIED-import precedence): we report it ambiguous, ili2c silently accepts (local wins)"));

        yield return FullFile(new(
            "Reference to model-level domain from within topic",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    ModelDomain = TEXT*20;
                TOPIC Topic =
                    CLASS ClassName =
                        Attr : ModelDomain;
                    END ClassName;
                END Topic;
            END Model.
            """,
            RefHB: "3.5.4-11",
            RefHB23: "2.5.4-14",
            Versions: InterlisLanguage.All,
            AssertOutput: false));

        yield return FullFile(new(
            "Topic-level name shadows model-level name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    ModelDomain = TEXT*20;
                TOPIC Topic =
                    DOMAIN
                        ModelDomain = TEXT*10;
                    CLASS ClassName =
                        Attr : ModelDomain;
                    END ClassName;
                END Topic;
            END Model.
            """,
            ExpectedErrors: ["Ambiguous 'reference 'ModelDomain' from Model.Topic.ClassName' at 9:19-9:30 could be resolved to multiple targets: Model.Topic.ModelDomain, Model.ModelDomain"],
            RefHB: "3.5.4-11",
            RefHB23: "2.5.4-14",
            Versions: InterlisLanguage.All,
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB 3.5.4-11 mandates this error (a local name must not collide with a name taken over from the superordinate element): we reject it, ili2c is lenient"));

        yield return FullFile(new(
            "Topic class extending model-level class of the same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                CLASS Anpassung (ABSTRACT) =
                END Anpassung;
                TOPIC Topic =
                    CLASS Anpassung EXTENDS Model.Anpassung =
                    END Anpassung;
                    CLASS Flaeche =
                    END Flaeche;
                    ASSOCIATION Flaeche_Anpassung =
                        Anpassung -- {0..1} Anpassung;
                        Flaeche -- {0..*} Flaeche;
                    END Flaeche_Anpassung;
                END Topic;
            END Model.
            """,
            Description: """
                A topic takes over the type names of its model, and a local name may coincide with a taken-over one
                only as an explicit extension of it (RefHB 3.5.4-11). The topic class 'Anpassung' extends the
                model-level class of that name, so the unqualified role target resolves to the topic class — the
                extension stands for the name within the topic (cf. RefHB 3.5.3-8: with C (EXTENDED) there is only
                one class C) — and is not ambiguous with its own base.
                """,
            RefHB: "3.5.4-11",
            Verify: ReferenceTargets("Model.Topic.Flaeche_Anpassung", "Anpassung -> Model.Topic.Anpassung", "Flaeche -> Model.Topic.Flaeche")));

        yield return FullFile(new(
            "Attribute path constant through topic class extending model-level namesake",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    CoordD = COORD 0.000 .. 9.000, 0.000 .. 9.000;
                CLASS Anpassung (ABSTRACT) =
                    Geometrie : SURFACE WITH (STRAIGHTS) VERTEX CoordD WITHOUT OVERLAPS > 0.005;
                END Anpassung;
                TOPIC Topic =
                    CLASS Anpassung EXTENDS Model.Anpassung =
                        SET CONSTRAINT INTERLIS.areAreas(ALL, UNDEFINED, >> Anpassung -> Geometrie);
                    END Anpassung;
                END Topic;
            END Model.
            """,
            Description: """
                The shadowing is decided by the name a path starts with — RefHB 3.5.4-11 is about the local name —
                not by what the path ends in: '>> Anpassung -> Geometrie' names the topic class and descends to the
                attribute it inherits, and the same descent from the model-level 'Anpassung' reaches that very
                attribute. The topic class extends its namesake, so the viewable is the topic class and the
                constant is not ambiguous.
                """,
            RefHB: "3.5.4-11",
            Verify: ReferenceTargets("Model.Topic.Anpassung", "INTERLIS -> INTERLIS, areAreas -> INTERLIS.areAreas", "Anpassung -> Model.Topic.Anpassung, Geometrie -> Model.Anpassung -> Geometrie")));

        yield return FullFile(new(
            "Topic domain extending model-level domain of the same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Farbe = (rot, gruen);
                TOPIC Topic =
                    DOMAIN
                        Farbe EXTENDS Model.Farbe = (blau);
                    CLASS Flaeche =
                        Lokal : Farbe;
                        Global : Model.Farbe;
                    END Flaeche;
                END Topic;
            END Model.
            """,
            Description: """
                Same rule as for classes (RefHB 3.5.4-11): the topic domain 'Farbe' explicitly extends the
                model-level domain of that name, so the unqualified 'Farbe' resolves to the topic domain, while the
                qualified 'Model.Farbe' still reaches the model-level one (RefHB 3.5.4-12).
                """,
            RefHB: "3.5.4-11",
            Verify: ReferenceTargets("Model.Topic.Flaeche", "Farbe -> Model.Topic.Farbe", "Model -> Model, Farbe -> Model.Farbe")));

        yield return FullFile(new(
            "Topic unit extending model-level unit of the same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                UNIT
                    Laenge (ABSTRACT);
                TOPIC Topic =
                    UNIT
                        Laenge [Laenge] EXTENDS Model.Laenge;
                    CLASS Flaeche =
                        Wert : 0.0 .. 100.0 [Laenge];
                    END Flaeche;
                END Topic;
            END Model.
            """,
            Description: """
                Unit short names are type names like class and domain names (RefHB 3.5.4-8) and a unit may extend
                another (RefHB 3.9.3-5), so the same rule applies (RefHB 3.5.4-11): the topic unit 'Laenge' explicitly
                extends the model-level unit of that name, and the unqualified '[Laenge]' resolves to the topic unit.
                """,
            RefHB: "3.5.4-11",
            Verify: ReferenceTargets("Model.Topic.Flaeche", "Laenge -> Model.Topic.Laenge")));

        yield return FullFile(new(
            "Extended topic class with model-level base of the same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                CLASS Anpassung (ABSTRACT) =
                END Anpassung;
                TOPIC Base =
                    CLASS Anpassung EXTENDS Model.Anpassung =
                    END Anpassung;
                END Base;
                TOPIC Topic EXTENDS Base =
                    CLASS Anpassung (EXTENDED) =
                    END Anpassung;
                    CLASS Flaeche =
                        Ref : REFERENCE TO Anpassung;
                    END Flaeche;
                END Topic;
            END Model.
            """,
            Description: """
                The extension chain is followed transitively: 'Topic.Anpassung' (EXTENDED) extends 'Base.Anpassung',
                which extends the model-level 'Anpassung', so the unqualified name inside 'Topic' is the EXTENDED
                class and not ambiguous with the model-level base (RefHB 3.5.4-11, 3.5.3-8).
                """,
            RefHB: "3.5.4-11",
            Verify: ReferenceTargets("Model.Topic.Flaeche", "Anpassung -> Model.Topic.Anpassung")));

        yield return FullFile(new(
            "Extended topic class declared after a reference to it",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                CLASS Anpassung (ABSTRACT) =
                END Anpassung;
                TOPIC Base =
                    CLASS Anpassung EXTENDS Model.Anpassung =
                    END Anpassung;
                END Base;
                TOPIC Topic EXTENDS Base =
                    CLASS Flaeche =
                        Ref : REFERENCE TO Anpassung;
                    END Flaeche;
                    CLASS Anpassung (EXTENDED) =
                    END Anpassung;
                END Topic;
            END Model.
            """,
            Description: """
                As above, but 'Flaeche' comes first: its reference is resolved before the EXTENDED class is visited,
                so the base the EXTENDED class implies has to be looked up on demand.
                """,
            RefHB: "3.5.4-11",
            Verify: ReferenceTargets("Model.Topic.Flaeche", "Anpassung -> Model.Topic.Anpassung")));

        yield return FullFile(new(
            "Topic class extending its own unqualified name beside a model-level namesake",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                CLASS Anpassung (ABSTRACT) =
                END Anpassung;
                TOPIC Topic =
                    CLASS Anpassung EXTENDS Anpassung =
                    END Anpassung;
                END Topic;
            END Model.
            """,
            Description: """
                Inside the topic, 'Anpassung' names both the class being declared and the model-level class the topic
                takes over. The local class shadows the model-level one only as its extension (RefHB 3.5.4-11), and
                that extension is what this very EXTENDS would have to state, so the unqualified base stays
                ambiguous; it has to be written 'Model.Anpassung'.
                """,
            ExpectedErrors: ["Ambiguous 'reference 'Anpassung' from Model.Topic' at 6:32-6:41 could be resolved to multiple targets: Model.Topic.Anpassung, Model.Anpassung"],
            RefHB: "3.5.4-11",
            AssertOutput: false,
            Ili2cDivergenceReason: "we report the unqualified base ambiguous between the class itself and its model-level namesake; ili2c resolves names in a single pass, before the class is declared, and takes the model-level class"));

        yield return FullFile(new(
            "Topic class colliding with model-level domain of the same name",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Serie = (a, b);
                TOPIC Topic =
                    CLASS Serie =
                        Bezeichnung : MANDATORY Model.Serie;
                    END Serie;
                    CLASS Stufe =
                    END Stufe;
                    ASSOCIATION Serie_Stufe =
                        Serie -- {1} Serie;
                        Stufe -- {0..*} Stufe;
                    END Serie_Stufe;
                END Topic;
            END Model.
            """,
            Description: """
                Without an extension the collision stays illegal: domains and classes share the type-name category
                (RefHB 3.5.4-8), the topic takes over the model's 'Serie' and defines its own, which RefHB 3.5.4-11
                forbids ("darf nicht mit einem übernommenen Namen kollidieren"). The unqualified role target is
                therefore still reported ambiguous although a domain can never be a role target.
                """,
            ExpectedErrors: ["Ambiguous 'reference 'Serie' from Model.Topic.Serie_Stufe' at 12:25-12:30 could be resolved to multiple targets: Model.Topic.Serie, Model.Serie"],
            RefHB: "3.5.4-11",
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB 3.5.4-11 mandates this error (a local name must not collide with a name taken over from the superordinate element unless it extends it): we reject it, ili2c is lenient"));

        yield return FullFile(new(
            "Topic domain extending one of two unqualified import namesakes",
            """
            MODEL ModelA AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Shared = (a, b);
            END ModelA.
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    Shared = (c, d);
            END ModelB.
            MODEL ModelC AT "http://example.com" VERSION "1.0.0" =
                IMPORTS UNQUALIFIED ModelA;
                IMPORTS UNQUALIFIED ModelB;
                TOPIC Topic =
                    DOMAIN
                        Shared EXTENDS ModelA.Shared = (e);
                    CLASS ClassName =
                        Attr : Shared;
                    END ClassName;
                END Topic;
            END ModelC.
            """,
            Description: """
                The extension rule of RefHB 3.5.4-11 is about names taken over from the superordinate modelling
                element; names from UNQUALIFIED imports are not taken over that way (RefHB 3.5.4-12), so the
                topic domain extending 'ModelA.Shared' does not settle the name: it stays ambiguous between the
                local domain and the two imported ones.
                """,
            ExpectedErrors: ["Ambiguous 'reference 'Shared' from ModelC.Topic.ClassName' at 17:19-17:25 could be resolved to multiple targets: ModelC.Topic.Shared, ModelA.Shared, ModelB.Shared"],
            RefHB: "3.5.4-12",
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB-silent (3.5.4 defines no resolution for the same unqualified name from several UNQUALIFIED imports): we report it ambiguous, ili2c silently accepts"));

        yield return FullFile(new(
            "Reference to model without IMPORTS",
            """
            MODEL ModelA AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    MyDomain = TEXT*20;
            END ModelA.
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                TOPIC Topic =
                    CLASS ClassName =
                        Attr : ModelA.MyDomain;
                    END ClassName;
                END Topic;
            END ModelB.
            """,
            ExpectedErrors: ["Could not resolve 'reference 'ModelA.MyDomain' from ModelB.Topic.ClassName' at 9:19-9:34"],
            RefHB: "3.5.4-12",
            RefHB23: "2.5.4-15",
            Versions: InterlisLanguage.All,
            AssertOutput: false));

        yield return FullFile(new(
            "Unqualified reference without UNQUALIFIED import",
            """
            MODEL ModelA AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    MyDomain = TEXT*20;
            END ModelA.
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                IMPORTS ModelA;
                TOPIC Topic =
                    CLASS ClassName =
                        Attr : MyDomain;
                    END ClassName;
                END Topic;
            END ModelB.
            """,
            ExpectedErrors: ["Could not resolve 'reference 'MyDomain' from ModelB.Topic.ClassName' at 10:19-10:27"],
            RefHB: "3.5.4-12",
            RefHB23: "2.5.4-15",
            Versions: InterlisLanguage.All,
            AssertOutput: false));

        yield return FullFile(new(
            "Ambiguous unqualified reference from import",
            """
            MODEL OtherName AT "foo:test" VERSION "123" =
                DOMAIN Name = TEXT;
            END OtherName.

            MODEL Name AT "foo:test" VERSION "123" =
                IMPORTS UNQUALIFIED OtherName;
                TOPIC Name =
                    CLASS Name =
                        Name : Name;
                    END Name;
                END Name;
            END Name.
            """,
            ExpectedErrors: ["Ambiguous 'reference 'Name' from Name.Name.Name' at 10:19-10:23 could be resolved to multiple targets: Name.Name.Name, OtherName.Name"],
            RefHB: "3.5.4-12",
            RefHB23: "2.5.4-15",
            Versions: InterlisLanguage.All,
            AssertOutput: false));

        yield return FullFile(new(
            "Ambiguous unqualified reference from multiple imports",
            """
            MODEL ModelA AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    SharedName = TEXT*20;
            END ModelA.
            MODEL ModelB AT "http://example.com" VERSION "1.0.0" =
                DOMAIN
                    SharedName = TEXT*10;
            END ModelB.
            MODEL ModelC AT "http://example.com" VERSION "1.0.0" =
                IMPORTS UNQUALIFIED ModelA;
                IMPORTS UNQUALIFIED ModelB;
                TOPIC Topic =
                    CLASS ClassName =
                        Attr : SharedName;
                    END ClassName;
                END Topic;
            END ModelC.
            """,
            ExpectedErrors: ["Ambiguous 'reference 'SharedName' from ModelC.Topic.ClassName' at 15:19-15:29 could be resolved to multiple targets: ModelA.SharedName, ModelB.SharedName"],
            RefHB: "3.5.4-12",
            RefHB23: "2.5.4-15",
            Versions: InterlisLanguage.All,
            AssertOutput: false,
            Ili2cDivergenceReason: "RefHB-silent (3.5.4 defines no resolution for the same unqualified name from several UNQUALIFIED imports): we report it ambiguous, ili2c silently accepts"));

        yield return FullFile(new(
            "Reference to element in different topic without qualification",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC TopicA =
                    DOMAIN
                        LocalDomain = TEXT*20;
                END TopicA;
                TOPIC TopicB =
                    CLASS ClassName =
                        Attr : LocalDomain;
                    END ClassName;
                END TopicB;
            END Model.
            """,
            ExpectedErrors: ["Could not resolve 'reference 'LocalDomain' from Model.TopicB.ClassName' at 9:19-9:30"],
            RefHB: "3.5.4-12",
            RefHB23: "2.5.4-15",
            Versions: InterlisLanguage.All,
            AssertOutput: false));

        yield return FullFile(new(
            "Reference to element in different topic qualified without model",
            """
            MODEL Model AT "http://example.com" VERSION "1.0.0" =
                TOPIC TopicA =
                    DOMAIN
                        LocalDomain = TEXT*20;
                END TopicA;
                TOPIC TopicB =
                    CLASS ClassName =
                        Attr : TopicA.LocalDomain;
                    END ClassName;
                END TopicB;
            END Model.
            """,
            Description: """
                A qualified name is prefixed with the model name and then the topic name (RefHB 3.5.4-12, DomainRef =
                [Model-Name '.' [Topic-Name '.']] Domain-Name), so 'TopicA.LocalDomain' must be written
                'Model.TopicA.LocalDomain'.
                """,
            ExpectedErrors: ["'reference 'TopicA.LocalDomain' from Model.TopicB.ClassName' at 9:19-9:37 must be fully qualified with its model name."],
            RefHB: "3.5.4-12",
            AssertOutput: false));

        yield return FullFile(new(
            "Reference resolution where Model, Topic and Class have same name",
            """
            MODEL Name AT "foo:test" VERSION "123" =
                TOPIC Name =
                    CLASS Name =
                    END Name;

                    ASSOCIATION AssociationName =
                        Name -- Name;
                        Name2 -- Name;
                    END AssociationName;
                END Name;
            END Name.
            """,
            RefHB: "3.5.4-12",
            Expected: TestTools.Build(() =>
            {
                var nameClass = new ClassDef { Name = "Name" };
                var association = new AssociationDef
                {
                    Name = "AssociationName",
                    Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                    Content =
                    {
                        {
                            "Name",
                            new AttributeDef
                            {
                                Name = "Name",
                                TypeDef = new RoleType
                                {
                                    Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                    Targets = { new RestrictedRef { Value = new Reference<IInterlisDefinition> { Target = nameClass, Path = { new("Name") } } } },
                                }
                            }
                        },
                        {
                            "Name2",
                            new AttributeDef
                            {
                                Name = "Name2",
                                TypeDef = new RoleType
                                {
                                    Cardinality = new Cardinality { Min = 0, Max = Cardinality.Unbound },
                                    Targets = { new RestrictedRef { Value = new Reference<IInterlisDefinition> { Target = nameClass, Path = { new("Name") } } } },
                                }
                            }
                        },
                    }
                };

                nameClass.AssociationAccess.Add("AssociationName", association);

                return new InterlisEnvironment
                {
                    Version = 2.4,
                    Content =
                    {
                        { InternalModel.Interlis.Name, InternalModel.Interlis },
                        {
                            "Name",
                            new ModelDef
                            {
                                Name = "Name",
                                URI = "foo:test",
                                Version = "123",
                                Content =
                                {
                                    {
                                        "Name",
                                        new TopicDef
                                        {
                                            Name = "Name",
                                            Content =
                                            {
                                                { "Name", nameClass },
                                                { "AssociationName", association },
                                            }
                                        }
                                    },
                                },
                                Imports =
                                {
                                    { InternalModel.Interlis.Name, (false, new Reference<ModelDef> { Target = InternalModel.Interlis, Path = { new(InternalModel.Interlis.Name) } }) }
                                },
                            }
                        },
                    },
                };
            })));

        yield return FullFile(new(
            "Projection view base name collides with attribute name",
            """
            MODEL Model AT "foo:test" VERSION "123" =
                TOPIC Topic =
                    CLASS Class =
                        attr: TEXT;
                    END Class;

                    VIEW V PROJECTION OF base~Class; =
                    ATTRIBUTE
                        base := base->attr;
                    END V;
                END Topic;
            END Model.
            """,
            Description: """
                Base names ("Basissichten") are Bestandteilnamen — the same name category as attributes and roles — so a
                base name and an attribute of the same view share one namespace and must be unique. Here the projection
                base alias 'base' collides with the derived attribute 'base'. (Verified: ili2c rejects this as "can not
                declare several attributes bearing the same name".)
                """,
            // The base view 'base' is registered in the view's namespace and collides with the derived attribute
            // 'base', so it surfaces as the same duplicate-name diagnostic (reported at the view name) as any other
            // Bestandteilname clash.
            // Scope is "V" (not the full path) because the view is not yet attached to its topic while its own
            // members are being registered during construction.
            ExpectedErrors: ["Compile error at 8:13-8:14 An element with name base already exists in the scope V."],
            RefHB: "3.5.4",
            RefHB23: "2.5.4",
            Versions: InterlisLanguage.All,
            AssertOutput: false));
    }

    private static string Wrap(string fragment) => $"""
        {fragment}
        """;

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetTestCases()
        => RuleRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullFileTestCases()
        => FullFileRows(GetCases());

    public static IEnumerable<TestDataRow<CompilationTestCase>> GetFullTestCases()
        => ComparisonRows(nameof(NamespaceTest), GetCases(), Wrap);

    [Test]
    [MethodDataSource(nameof(GetFullFileTestCases))]
    public async Task ReadFullFile(CompilationTestCase data)
    {
        await TestTools.AssertReadFile(data);
    }

    [Test]
    [MethodDataSource(nameof(GetTestCases))]
    public async Task ReadModelDef(CompilationTestCase data)
    {
        await TestTools.AssertReadRule(data, (p, v) => v.VisitModelDef(p.modelDef()));
    }
}
