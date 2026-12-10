using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Resources;
using Beutl.Engine;
using Beutl.Extensibility;
using Beutl.Extensions.SlideShapes.Geometries;
using Beutl.Extensions.SlideShapes.Properties;
using Beutl.Extensions.SlideShapes.Shapes;
using Beutl.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Beutl.Extensions.SlideShapes.Tests;

[NonParallelizable]
public class LocalizationTests
{
    private static readonly Type[] s_enumTypes =
    [
        typeof(BasicShapeKind), typeof(CornerStyle), typeof(ArcKind), typeof(BlockArrowKind), typeof(ArrowHeadStyle),
        typeof(CalloutKind), typeof(EquationKind), typeof(FlowchartKind), typeof(BracketKind),
    ];

    [TestCase("ja")]
    [TestCase("zh-CN")]
    [TestCase("ko-KR")]
    [TestCase("es")]
    public void EveryTranslationIsComplete(string language)
    {
        ResourceSet neutral = Strings.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
        ResourceSet? translated = Strings.ResourceManager.GetResourceSet(CultureInfo.GetCultureInfo(language), true, false);

        Assert.That(translated, Is.Not.Null, "The satellite assembly must be deployed with the extension.");
        DictionaryEntry[] entries = translated!.Cast<DictionaryEntry>().ToArray();
        Assert.That(entries.Select(entry => entry.Key), Is.EquivalentTo(neutral.Cast<DictionaryEntry>().Select(entry => entry.Key)));
        foreach (DictionaryEntry entry in entries)
            Assert.That(entry.Value, Is.TypeOf<string>().And.Not.Empty, $"{language}: {entry.Key}");
    }

    [TestCase("en-US", "Slide Shapes", "Tail tip")]
    [TestCase("ja-JP", "スライド図形", "先端の位置")]
    [TestCase("zh-CN", "幻灯片形状", "尾部尖端")]
    [TestCase("ko-KR", "슬라이드 도형", "꼬리 끝")]
    [TestCase("es-ES", "Formas de diapositiva", "Punta de la cola")]
    [TestCase("fr-FR", "Slide Shapes", "Tail tip")]
    [TestCase("", "Slide Shapes", "Tail tip")]
    public void TheEditorUsesTheSelectedLanguage(string language, string name, string tailTip)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            var extension = new SlideShapesExtension();
            Assert.That(extension.DisplayName, Is.EqualTo(name));
            Assert.That(extension.Name, Is.EqualTo("SlideShapes"));

            Type[] types = [.. EditingTests.ShapeTypes, .. EditingTests.GeometryTypes, .. s_enumTypes];
            foreach (Type type in types)
            {
                MemberInfo[] members =
                [
                    type,
                    .. type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                    .. type.GetFields(BindingFlags.Public | BindingFlags.Static),
                ];
                foreach (MemberInfo member in members)
                {
                    if (member.GetCustomAttribute<DisplayAttribute>() is { } display)
                    {
                        Assert.That(display.ResourceType, Is.EqualTo(typeof(Strings)), $"{type.Name}.{member.Name}");
                        Assert.That(display.GetName(), Is.EqualTo(Strings.ResourceManager.GetString(display.Name!)), $"{type.Name}.{member.Name}");
                        if (display.Description != null)
                            Assert.That(display.GetDescription(), Is.EqualTo(Strings.ResourceManager.GetString(display.Description)), $"{type.Name}.{member.Name}");
                    }
                    else if (member is FieldInfo { IsLiteral: true })
                    {
                        Assert.Fail($"{type.Name}.{member.Name} has no display name.");
                    }

                    if (member.GetCustomAttribute<CombinedEditorAttribute>() is { } combined)
                    {
                        Assert.That(combined.ResourceType, Is.EqualTo(typeof(Strings)), member.Name);
                        Assert.That(combined.GetName(), Is.EqualTo(Strings.Size));
                    }
                }
            }

            using var library = new LibraryService();
            using ServiceProvider services = new ServiceCollection().AddSingleton(library).BuildServiceProvider();
            extension.Load(new ExtensionContext(services));
            GroupLibraryItem group = library.Items.OfType<GroupLibraryItem>().Single(item => item.DisplayName == name);
            LibraryItem[] items = group.Items.ToArray();
            Assert.That(items.Select(item => item.DisplayName),
                Is.EqualTo(EditingTests.ShapeTypes.Select(type => type.GetCustomAttribute<DisplayAttribute>()!.GetName())));
            Assert.That(items.Select(item => item.Description), Is.EqualTo(new[]
            {
                Strings.BasicShape_LibraryDescription, Strings.CornerRectShape_LibraryDescription,
                Strings.PolygonShape_LibraryDescription, Strings.StarShape_LibraryDescription,
                Strings.ArcShape_LibraryDescription, Strings.BlockArrowShape_LibraryDescription,
                Strings.LineArrowShape_LibraryDescription, Strings.CalloutShape_LibraryDescription,
                Strings.EquationShape_LibraryDescription, Strings.FlowchartShape_LibraryDescription,
                Strings.BracketShape_LibraryDescription,
            }));

            Assert.That(new CalloutShape().GetEditingHandles(new EditingHandleQuery(MediaTime.Zero)).Single().Label,
                Is.EqualTo(tailTip));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
