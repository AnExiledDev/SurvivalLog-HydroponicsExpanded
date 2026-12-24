using System.Text.Json;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using HydroponicsExpanded.Core;
using Xunit;

namespace HydroponicsExpanded.Tests;

public class TranslationTests
{
    [Fact]
    public void Every_line_is_translated_in_every_language_the_mod_comes_in()
    {
        var problems = TranslationCheck.Problems(typeof(TranslationTests).Assembly, "HydroponicsExpanded", typeof(Texts));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // Exiled's Toolkit writes these descriptions, so a new wording there has to be translated here again.
    [Fact]
    public void The_upgrade_cost_settings_are_translated_in_every_language()
    {
        var assembly = typeof(TranslationTests).Assembly;
        var files = assembly.GetManifestResourceNames().Where(name => name.Contains(".translations.")).ToArray();

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            using var json = JsonDocument.Parse(assembly.GetManifestResourceStream(file)!);
            var entries = json.RootElement.GetProperty("entries");

            foreach (var step in Rack.Steps)
            {
                AssertTranslated($"{step.Setting}Materials", UpgradeCostNotes.Materials(step.Name));
                AssertTranslated($"{step.Setting}Level", UpgradeCostNotes.Level(step.Name, RackSettingWords.Level));
            }

            void AssertTranslated(string key, string description)
            {
                var entry = entries.GetProperty($"HydroponicsExpanded.config.{Rack.UpgradeSection}.{key}");

                Assert.Equal(description, entry.GetProperty("en").GetString() + "\n" + entry.GetProperty("zh").GetString());
                Assert.False(string.IsNullOrWhiteSpace(entry.GetProperty("text").GetString()), $"{file}: {key}");
            }
        }
    }
}
